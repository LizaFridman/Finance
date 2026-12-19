using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace Household.Storage;

public sealed partial class Vault : IDisposable
{
    readonly SqliteConnection db;
    public Vault(string file, byte[] key, bool existingOnly=false, int? maximumPages=null)
    {
        if (key.Length != 32) throw new ArgumentException("Invalid key size.");
        db = new(new SqliteConnectionStringBuilder
        {
            DataSource=file, Password=Convert.ToBase64String(key), Pooling=false,
            Mode=existingOnly ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadWriteCreate
        }.ToString());
        try
        {
            db.Open();
            using var check=db.CreateCommand();
            check.CommandText="PRAGMA cipher_version;";
            if (check.ExecuteScalar() is not string { Length: >0 })
                throw new InvalidOperationException("Encrypted storage unavailable.");
            check.CommandText="PRAGMA temp_store=MEMORY; PRAGMA foreign_keys=ON;";
            check.ExecuteNonQuery();
            if(maximumPages is int limit)
            {
                if(limit<1) throw new ArgumentOutOfRangeException(nameof(maximumPages));
                check.CommandText=$"PRAGMA max_page_count={limit}";
                if(Convert.ToInt64(check.ExecuteScalar())!=limit)
                    throw new IOException("Database exceeds the configured size limit.");
            }
            check.CommandText="PRAGMA user_version";
            var version=Convert.ToInt32(check.ExecuteScalar());
            if(version>2 || (existingOnly && version==0))
                throw new InvalidDataException("Unsupported database revision.");
            if(version==0)
            {
                using var migration=db.BeginTransaction();
                check.Transaction=migration;
                check.CommandText="""
                    CREATE TABLE IF NOT EXISTS progress (
                        name TEXT PRIMARY KEY, value TEXT NOT NULL
                    );
                    CREATE TABLE changes (
                        id INTEGER PRIMARY KEY, name TEXT NOT NULL, previous TEXT,
                        current TEXT NOT NULL, changed_utc TEXT NOT NULL
                    );
                    CREATE TRIGGER add_decision AFTER INSERT ON progress BEGIN
                        INSERT INTO changes(name,current,changed_utc)
                        VALUES(NEW.name,NEW.value,datetime('now'));
                    END;
                    CREATE TRIGGER revise_decision AFTER UPDATE ON progress
                    WHEN OLD.value<>NEW.value BEGIN
                        INSERT INTO changes(name,previous,current,changed_utc)
                        VALUES(NEW.name,OLD.value,NEW.value,datetime('now'));
                    END;
                    PRAGMA user_version=1;
                    """;
                check.ExecuteNonQuery();
                migration.Commit();
            }
            if(version<2) CreateImportTables();
        }
        catch { db.Dispose(); throw; }
    }

    // User-scoped protection only for the isolated rehearsal, never the live archive.
    public static Vault Rehearsal(string directory)
    {
        Directory.CreateDirectory(directory);
        var file=Path.Combine(directory,"practice.db");
        var secret=Path.Combine(directory,"practice.key");
        if(!File.Exists(secret) && !File.Exists(file))
        {
            using var output=new FileStream(secret,FileMode.CreateNew);
            output.Write(ProtectedData.Protect(RandomNumberGenerator.GetBytes(32),null,DataProtectionScope.CurrentUser));
        }
        byte[] key=ProtectedData.Unprotect(File.ReadAllBytes(secret),null,DataProtectionScope.CurrentUser);
        try { return new Vault(file,key); }
        finally { CryptographicOperations.ZeroMemory(key); }
    }

    public string? Load(string name)
    {
        using var command=db.CreateCommand();
        command.CommandText="SELECT value FROM progress WHERE name=$name";
        command.Parameters.AddWithValue("$name",name);
        return command.ExecuteScalar() as string;
    }

    public void Save(string name,string value)
    {
        SaveBatch([new(name,value)]);
    }

    public void SaveBatch(IEnumerable<KeyValuePair<string,string>> updates)
    {
        using var tx=db.BeginTransaction();
        using var command=db.CreateCommand();
        command.Transaction=tx;
        command.CommandText="""
            INSERT INTO progress(name,value) VALUES($name,$value)
            ON CONFLICT(name) DO UPDATE SET value=excluded.value
            """;
        var name=command.Parameters.Add("$name",SqliteType.Text);
        var value=command.Parameters.Add("$value",SqliteType.Text);
        foreach(var update in updates)
        {
            name.Value=update.Key;
            value.Value=update.Value;
            command.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public long Revision()
    {
        using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT COUNT(*) FROM changes";
        return (long)cmd.ExecuteScalar()!;
    }

    // Write only a new destination. The caller owns recovery secret management.
    public void Snapshot(string destination,byte[] recoveryKey)
    {
        string temp=destination+"."+Guid.NewGuid().ToString("N")+".partial";
        try
        {
            using(var copy=new Vault(temp,recoveryKey)) db.BackupDatabase(copy.db);
            using(var reopened=new Vault(temp,recoveryKey,true))
            {
                using var verify=reopened.db.CreateCommand();
                verify.CommandText="PRAGMA integrity_check";
                if(!Equals(verify.ExecuteScalar(),"ok") || reopened.Revision()!=Revision())
                    throw new InvalidDataException("Backup verification failed.");
            }
            File.Move(temp,destination,false);
        }
        finally { if(File.Exists(temp)) File.Delete(temp); }
    }

    public void Dispose()=>db.Dispose();
}
