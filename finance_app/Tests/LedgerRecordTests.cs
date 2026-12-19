using Household.Storage;
using Microsoft.Data.Sqlite;
using Xunit;

public sealed class LedgerRecordTests : IDisposable
{
    readonly DirectoryInfo directory=Directory.CreateTempSubdirectory("finance-ledger-");
    readonly byte[] key=new byte[32];
    string Database=>Path.Combine(directory.FullName,"ledger.db");
    ReviewJournal Review()=>new(directory.FullName);
    static readonly string First=new('A',64), Second=new('B',64), Third=new('C',64);
    static readonly ReviewSource Bank=new(true,1), Card=new(false,1);
    static readonly DateOnly Start=new(2026,11,1), End=new(2026,11,30);
    static readonly LedgerInput Row=new(1,1,Start.AddDays(4),End,-4400,new string('D',64));
    static ReviewKey Key(string digest,int row=1)=>new(digest,1,row);

    static void Register(ReviewJournal journal,string digest,ReviewSource source,params LedgerInput[] rows)
        =>journal.Register(digest,source,Start,End,rows.Select(r=>(r.Sheet,r.Row,r.Fingerprint)));

    [Fact]
    public void LinkedReversedImportsDeduplicateButDistinctRowsAndSourcesRemain()
    {
        using var vault=new Vault(Database,key);
        var review=Review();
        var identical=Row with {Row=2};
        Register(review,First,Bank,Row,identical);
        review.Decide([Key(First),Key(First,2)],ReviewChoice.Shared);
        Register(review,Second,Bank,Row);
        var linked=review.Matches(Key(Second)).Single(match=>match.Key==Key(First)).Movement;
        review.Link(Key(Second),linked);
        Register(review,Third,Card,Row);
        review.Decide([Key(Third)],ReviewChoice.Excluded);

        vault.PostReviewed(review,Second,[Row]);
        Assert.Equal(linked,Assert.Single(vault.LedgerLines()).Movement);
        vault.PostReviewed(review,First,[identical,Row]);
        vault.PostReviewed(review,First,[Row,identical]);
        vault.PostReviewed(review,Third,[Row]);
        vault.CheckIntegrity();

        using var reopened=new Vault(Database,key,true);
        var lines=reopened.LedgerLines();
        Assert.Equal(3,lines.Count);
        Assert.Contains(lines,line=>line.Movement==linked && line.EvidenceCount==2 && line.DebitDate==End);
        Assert.Single(lines,line=>line.Source==Card && line.Choice==ReviewChoice.Excluded);
        Assert.Equal(new[]{First,Second,Third},reopened.ArchivedDigests());
    }

    [Fact]
    public void PendingRowsRollBackAndReclassificationAppendsAnAuditOnlyOnce()
    {
        using var vault=new Vault(Database,key);
        var review=Review();
        var next=Row with {Row=2};
        Register(review,First,Bank,Row,next);
        review.Decide([Key(First)],ReviewChoice.Shared);
        Assert.Throws<InvalidOperationException>(()=>vault.PostReviewed(review,First,[Row,next]));
        Assert.Empty(vault.LedgerLines());
        Assert.Empty(vault.ArchivedDigests());
        review.Decide([Key(First,2)],ReviewChoice.Personal);
        vault.PostReviewed(review,First,[Row,next]);

        var stale=Review();
        review.Decide([Key(First)],ReviewChoice.Excluded);
        Assert.Throws<IOException>(()=>vault.PostReviewed(stale,First,[Row,next]));
        vault.PostReviewed(review,First,[Row,next]);
        vault.PostReviewed(review,First,[Row,next]);
        Assert.Single(vault.LedgerLines(),line=>line.Choice==ReviewChoice.Excluded);

        using var db=new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource=Database,Password=Convert.ToBase64String(key),Pooling=false
        }.ToString());
        db.Open();
        using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT COUNT(*) FROM ledger_decisions";
        Assert.Equal(3L,cmd.ExecuteScalar());
        cmd.CommandText="SELECT COUNT(*) FROM ledger_decisions WHERE prior=1 AND choice=3";
        Assert.Equal(1L,cmd.ExecuteScalar());
    }

    [Fact]
    public void MissingCoverageAndArchivedDriftAreRejected()
    {
        using var vault=new Vault(Database,key);
        var review=Review();
        Assert.Throws<InvalidOperationException>(()=>vault.PostReviewed(review,First,[Row]));
        review.Register(First,Bank,null,null,[(Row.Sheet,Row.Row,Row.Fingerprint)]);
        review.Decide([Key(First)],ReviewChoice.Shared);
        Assert.Throws<InvalidOperationException>(()=>vault.PostReviewed(review,First,[Row]));
        Register(review,First,Bank,Row);
        Assert.Throws<InvalidOperationException>(()=>vault.PostReviewed(review,First,[Row with {Row=2}]));
        vault.PostReviewed(review,First,[Row]);
        Assert.Throws<InvalidOperationException>(()=>vault.PostReviewed(review,First,[Row with {DebitDate=null}]));
        Register(review,First,new(true,2),Row);
        Assert.Throws<InvalidOperationException>(()=>vault.PostReviewed(review,First,[Row]));
        Assert.Equal(Bank,Assert.Single(vault.LedgerLines()).Source);
        vault.CheckIntegrity();
    }

    [Fact]
    public void PostedEvidenceCannotBeReassignedAfterAnUnlink()
    {
        using var vault=new Vault(Database,key);
        var review=Review();
        Register(review,First,Bank,Row);
        review.Decide([Key(First)],ReviewChoice.Shared);
        Register(review,Second,Bank,Row);
        review.Link(Key(Second),Assert.Single(review.Matches(Key(Second))).Movement);
        vault.PostReviewed(review,Second,[Row]);

        review.Link(Key(Second),null);
        review.Decide([Key(Second)],ReviewChoice.Personal);
        Assert.Throws<InvalidOperationException>(()=>vault.PostReviewed(review,Second,[Row]));
        Assert.Equal(ReviewChoice.Shared,Assert.Single(vault.LedgerLines()).Choice);
        Assert.Equal(Second,Assert.Single(vault.ArchivedDigests()));
    }

    [Fact]
    public void ExistingRevisionTwoKeepsReviewAndPracticeEvidenceDuringMigration()
    {
        var source=Guid.NewGuid();
        var digest=Convert.FromHexString(First);
        var practice=new EvidenceRow(1,1,Start,-100);
        Guid previous;
        using(var existing=new Vault(Database,key))
        {
            existing.Save("example","saved");
            previous=Assert.Single(existing.ConfirmImport(source,digest,[practice]));
        }
        using(var db=new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource=Database,Password=Convert.ToBase64String(key),Pooling=false
        }.ToString()))
        {
            db.Open();
            using var command=db.CreateCommand();
            // Retain exactly the pre-ledger tables and data.
            command.CommandText="""
                DROP TABLE ledger_coverage;
                DROP TABLE ledger_decisions;
                DROP TABLE ledger_evidence;
                DROP TABLE ledger_movements;
                DROP TABLE ledger_statements;
                DROP TABLE ledger_review;
                PRAGMA user_version=2;
                """;
            command.ExecuteNonQuery();
        }

        using var upgraded=new Vault(Database,key,true);
        Assert.Equal("saved",upgraded.Load("example"));
        Assert.Equal(previous,Assert.Single(upgraded.ConfirmImport(source,digest,[practice])));
        Assert.Empty(upgraded.LedgerLines());
        var journal=Review();
        Register(journal,First,Bank,Row);
        journal.Decide([Key(First)],ReviewChoice.Shared);
        upgraded.PostReviewed(journal,First,[Row]);
        var copyPath=Path.Combine(directory.FullName,"snapshot.db");
        byte[] copyKey=Enumerable.Repeat((byte)1,32).ToArray();
        upgraded.Snapshot(copyPath,copyKey);
        using var snapshot=new Vault(copyPath,copyKey,true);
        Assert.Equal(Assert.Single(upgraded.LedgerLines()),Assert.Single(snapshot.LedgerLines()));
        Assert.Equal(First,Assert.Single(snapshot.ArchivedDigests()));
    }

    [Fact]
    public void RecoveryRebuildsPostedReviewAndRetainsExistingCheckpoint()
    {
        using var vault=new Vault(Database,key);
        var review=Review();
        Register(review,First,Bank,Row);
        review.Decide([Key(First)],ReviewChoice.Shared);
        Register(review,Second,Bank,Row);
        var first=Assert.Single(review.Matches(Key(Second))).Movement;
        review.Link(Key(Second),first);
        Register(review,Third,Card,Row);
        vault.PostReviewed(review,Second,[Row]);
        vault.PostReviewed(review,First,[Row]);

        var revision=review.Revision;
        Assert.Equal(3,vault.RestorePostedReview(directory.FullName).Files.Count);
        var restoredDirectory=Path.Combine(directory.FullName,"restored");
        var restored=vault.RestorePostedReview(restoredDirectory);
        Assert.Equal(revision+1,restored.Revision);
        Assert.Equal(new[]{First,Second},restored.Files.Select(file=>file.Digest));
        Assert.Equal(End,restored.Find(First)!.End);
        Assert.True(restored.CanUnlink(Key(Second)));
        Assert.Equal(first,Assert.Single(restored.Find(Second)!.Items).Movement);
        Assert.Equal(ReviewChoice.Shared,restored.Choice(Key(Second)));
        restored.Decide([Key(Second)],ReviewChoice.Excluded);
        vault.PostReviewed(restored,Second,[Row]);
        Assert.Equal(ReviewChoice.Excluded,Assert.Single(vault.LedgerLines()).Choice);
        Assert.Throws<InvalidOperationException>(()=>vault.PostReviewed(review,First,[Row]));
    }

    public void Dispose()
    {
        directory.Delete(recursive:true);
    }
}
