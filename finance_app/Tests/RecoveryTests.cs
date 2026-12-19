using Household.Storage;
using System.Security.Cryptography;
using Xunit;

public class RecoveryTests
{
    [Fact]
    public void DatabaseFullRollsBackEntireBatchAndReopens()
    {
        var dir=Directory.CreateTempSubdirectory("household-quota");
        string path=Path.Combine(dir.FullName,"quota.db");
        var key=RandomNumberGenerator.GetBytes(32);
        using(var store=new Vault(path,key,maximumPages:40))
        {
            store.Save("review","confirmed");
            var full=Assert.Throws<Microsoft.Data.Sqlite.SqliteException>(()=>store.SaveBatch(
                [new("review","changed"),new("large",new string('x',2_000_000))]));
            Assert.Equal(13,full.SqliteErrorCode);
        }
        using(var reopened=new Vault(path,key,true))
        {
            Assert.Equal("confirmed",reopened.Load("review"));
            Assert.Null(reopened.Load("large"));
            Assert.Equal(1,reopened.Revision());
            reopened.Save("resume","ok");
            Assert.Equal(2,reopened.Revision());
        }
        File.Delete(path);
        dir.Delete();
    }

    [Fact]
    public void FailedBatchPreservesReviewedHistoryAndBackupUsesSeparateKey()
    {
        var dir=Directory.CreateTempSubdirectory("household-test");
        string original=Path.Combine(dir.FullName,"practice.db");
        string backup=Path.Combine(dir.FullName,"copy.db");
        var key=RandomNumberGenerator.GetBytes(32);
        var second=RandomNumberGenerator.GetBytes(32);
        static IEnumerable<KeyValuePair<string,string>> FailingBatch()
        {
            yield return new("sample","changed");
            throw new IOException("Synthetic interruption");
        }
        using(var vault=new Vault(original,key))
        {
            vault.Save("sample","אישי");
            vault.Save("sample","משותף");
            vault.Save("sample","משותף");
            Assert.Throws<IOException>(()=>vault.SaveBatch(FailingBatch()));
            Assert.Equal(2,vault.Revision());
            Assert.Equal("משותף",vault.Load("sample"));
            vault.Snapshot(backup,second);
            Assert.Throws<IOException>(()=>vault.Snapshot(backup,second));
        }
        File.Delete(original);
        Assert.Throws<Microsoft.Data.Sqlite.SqliteException>(()=>new Vault(backup,key,true));
        using(var restored=new Vault(backup,second,true))
        {
            Assert.Equal("משותף",restored.Load("sample"));
            Assert.Equal(2,restored.Revision());
        }
        File.Delete(backup);
        dir.Delete();
    }
}
