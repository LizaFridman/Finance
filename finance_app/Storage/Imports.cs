using Microsoft.Data.Sqlite;

namespace Household.Storage;

// Only opaque internal source IDs, file digests and normalised financial facts
// cross the evidence boundary. No filenames, account numbers or merchant text.
public sealed record EvidenceRow(int Sheet, int Row, DateOnly Date, long SignedAgorot,
    Guid? LinkTo=null, bool ConfirmDistinct=false);

public sealed partial class Vault
{
    void CreateImportTables()
    {
        using var tx=db.BeginTransaction();
        using var command=db.CreateCommand();
        command.Transaction=tx;
        command.CommandText="""
            CREATE TABLE movements(
                id TEXT PRIMARY KEY,
                source TEXT NOT NULL,
                activity_day INTEGER NOT NULL,
                agorot INTEGER NOT NULL
            );
            CREATE INDEX candidate ON movements(source,activity_day,agorot);
            CREATE TABLE evidence(
                source TEXT NOT NULL,
                digest BLOB NOT NULL,
                sheet INTEGER NOT NULL,
                row_number INTEGER NOT NULL,
                movement TEXT NOT NULL REFERENCES movements(id),
                PRIMARY KEY(source,digest,sheet,row_number),
                UNIQUE(source,digest,movement)
            );
            PRAGMA user_version=2;
            """;
        command.ExecuteNonQuery();
        tx.Commit();
    }

    public IReadOnlyList<Guid> Candidates(Guid source, EvidenceRow row) =>
        Candidates(source,row,null);

    List<Guid> Candidates(Guid source, EvidenceRow row, SqliteTransaction? tx)
    {
        using var query=db.CreateCommand();
        query.Transaction=tx;
        query.CommandText="""
            SELECT id FROM movements
            WHERE source=$source AND activity_day=$day AND agorot=$amount ORDER BY id
            """;
        query.Parameters.AddWithValue("$source",source.ToString("N"));
        query.Parameters.AddWithValue("$day",row.Date.DayNumber);
        query.Parameters.AddWithValue("$amount",row.SignedAgorot);
        using var reader=query.ExecuteReader();
        List<Guid> matches=[];
        while(reader.Read()) matches.Add(Guid.Parse(reader.GetString(0)));
        return matches;
    }

    // Caller supplies the SHA-256 of the actual bytes read. All overlap choices
    // apply to one immutable preview. An interrupted batch leaves no evidence.
    public IReadOnlyList<Guid> ConfirmImport(Guid source,byte[] digest,IReadOnlyList<EvidenceRow> rows)
    {
        if(source==Guid.Empty || digest.Length!=32 || rows.Count==0 ||
            rows.Any(r=>r.Sheet<1 || r.Row<1 || (r.ConfirmDistinct && r.LinkTo!=null)) ||
            rows.Select(r=>(r.Sheet,r.Row)).Distinct().Count()!=rows.Count)
            throw new ArgumentException("Invalid evidence batch.");
        using var tx=db.BeginTransaction();
        using var query=db.CreateCommand();
        query.Transaction=tx;
        query.CommandText="""
            SELECT sheet,row_number,movement,activity_day,agorot FROM evidence e
            JOIN movements m ON e.movement=m.id WHERE e.source=$source AND digest=$digest
            """;
        query.Parameters.AddWithValue("$source",source.ToString("N"));
        query.Parameters.AddWithValue("$digest",digest);
        Dictionary<(int,int),(Guid Id,int Day,long Amount)> existing=[];
        using(var reader=query.ExecuteReader())
            while(reader.Read())
                existing.Add((reader.GetInt32(0),reader.GetInt32(1)),
                    (Guid.Parse(reader.GetString(2)),reader.GetInt32(3),reader.GetInt64(4)));

        if(existing.Count>0)
        {
            if(existing.Count!=rows.Count || rows.Any(r=>!existing.TryGetValue((r.Sheet,r.Row),out var prior)
                || prior.Day!=r.Date.DayNumber || prior.Amount!=r.SignedAgorot))
                throw new InvalidOperationException("The same source was parsed differently. Review before continuing.");
            return rows.Select(r=>existing[(r.Sheet,r.Row)].Id).ToArray();
        }

        // Look up only previously committed purchases. Repeated rows in this
        // statement may be legitimate identical purchases.
        var choices=rows.Select(r=>Candidates(source,r,tx)).ToArray();
        List<Guid> ids=[];
        for(int i=0;i<rows.Count;i++)
        {
            var r=rows[i];
            if(r.LinkTo is Guid link && !choices[i].Contains(link))
                throw new InvalidOperationException("Selected match is outside this source or has changed.");
            if(r.LinkTo==null && choices[i].Count!=0 && !r.ConfirmDistinct)
                throw new InvalidOperationException("Review possible overlap before saving.");
            Guid id=r.LinkTo??Guid.NewGuid();
            using var save=db.CreateCommand();
            save.Transaction=tx;
            if(r.LinkTo==null)
            {
                save.CommandText="INSERT INTO movements VALUES($id,$source,$day,$amount);";
                save.Parameters.AddWithValue("$day",r.Date.DayNumber);
                save.Parameters.AddWithValue("$amount",r.SignedAgorot);
            }
            save.CommandText+="INSERT INTO evidence VALUES($source,$digest,$sheet,$row,$id)";
            save.Parameters.AddWithValue("$source",source.ToString("N"));
            save.Parameters.AddWithValue("$digest",digest);
            save.Parameters.AddWithValue("$id",id.ToString("N"));
            save.Parameters.AddWithValue("$sheet",r.Sheet);
            save.Parameters.AddWithValue("$row",r.Row);
            save.ExecuteNonQuery();
            ids.Add(id);
        }
        tx.Commit();
        return ids;
    }
}
