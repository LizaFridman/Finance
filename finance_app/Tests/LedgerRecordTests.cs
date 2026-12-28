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
    public void PostingSummaryShowsUnlinkedMatchesAndSharedCorrectionsBeforeCommit()
    {
        using var vault = new Vault(Database,key);
        var journal = Review();
        Register(journal,First,Bank,Row);
        Assert.Throws<InvalidOperationException>(()=>PostingSummary.Compare(journal,First,[]));
        journal.Decide([Key(First)],ReviewChoice.Shared);
        vault.RestorePostedReview(directory.FullName);
        journal.RefreshLedgerProtection();
        Assert.Equal(new PostingSummary(Bank,Start,End,1,0,0,0,1,0,0),
            PostingSummary.Compare(journal,First,vault.LedgerLines()));
        vault.PostReviewed(journal,First,[Row]);
        Register(journal,Second,Bank,Row,Row with { Row=2 });
        journal.Link(Key(Second),Assert.Single(journal.Matches(Key(Second))).Movement);
        journal.Decide([Key(Second)],ReviewChoice.Personal);
        journal.Decide([Key(Second,2)],ReviewChoice.Excluded);
        Assert.Equal(new PostingSummary(Bank,Start,End,1,1,1,1,0,1,1),
            PostingSummary.Compare(journal,Second,vault.LedgerLines()));
        Assert.Equal(ReviewChoice.Shared,Assert.Single(vault.LedgerLines()).Choice);
        vault.PostReviewed(journal,Second,[Row,Row with { Row=2 }]);
        Assert.Equal(new PostingSummary(Bank,Start,End,0,2,0,0,0,1,1),
            PostingSummary.Compare(journal,Second,vault.LedgerLines()));
    }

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
        var details = reopened.Details(linked);
        Assert.Equal(new[] { Key(First), Key(Second) }, details.Evidence.Select(item => item.Key));
        Assert.Equal(ReviewChoice.Shared, Assert.Single(details.Decisions).Choice);
        Assert.Throws<InvalidDataException>(() => reopened.Details(Guid.Empty));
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
        var id = vault.LedgerLines().Single(line => line.Choice == ReviewChoice.Shared).Movement;
        Assert.Equal(ReviewChoice.Shared, Assert.Single(vault.Details(id).Decisions).Choice);
        Assert.Throws<IOException>(()=>vault.PostReviewed(stale,First,[Row,next]));
        vault.PostReviewed(review,First,[Row,next]);
        vault.PostReviewed(review,First,[Row,next]);
        Assert.Single(vault.LedgerLines(),line=>line.Choice==ReviewChoice.Excluded);
        var history = vault.Details(id).Decisions;
        Assert.Equal(2, history.Count);
        Assert.Null(history[0].Prior);
        Assert.Equal(ReviewChoice.Shared, history[0].Choice);
        Assert.Equal(ReviewChoice.Shared, history[1].Prior);
        Assert.Equal(ReviewChoice.Excluded, history[1].Choice);
        Assert.All(history, item => Assert.Equal(TimeSpan.Zero, item.When.Offset));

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
        Assert.False(Review().CanChangeSource(First));
        Assert.Throws<InvalidOperationException>(()=>Register(review,First,new(true,2),Row));
        var correctedStart=Start.AddDays(-1);
        review.Register(First,Bank,correctedStart,End,[(Row.Sheet,Row.Row,Row.Fingerprint)]);
        vault.PostReviewed(review,First,[Row]);
        Assert.Equal(correctedStart,Review().Find(First)!.Start);
        Assert.Equal(correctedStart, Assert.Single(vault.Details(Assert.Single(vault.LedgerLines()).Movement).Evidence).Start);
        Assert.Equal(Bank,Assert.Single(vault.LedgerLines()).Source);
        vault.CheckIntegrity();
    }

    [Fact]
    public void PostedEvidenceCannotBeUnlinkedOrReassigned()
    {
        using var vault=new Vault(Database,key);
        var review=Review();
        Register(review,First,Bank,Row);
        review.Decide([Key(First)],ReviewChoice.Shared);
        Register(review,Second,Bank,Row);
        review.Link(Key(Second),Assert.Single(review.Matches(Key(Second))).Movement);
        var beforePost=Review();
        vault.PostReviewed(review,Second,[Row]);
        Assert.Throws<IOException>(()=>beforePost.Link(Key(Second),null));
        var reopened=Review();
        Assert.False(reopened.CanUnlink(Key(Second)));
        Assert.Throws<InvalidOperationException>(()=>reopened.Link(Key(Second),null));

        Register(reopened,Third,Bank,Row);
        reopened.Decide([Key(Third)],ReviewChoice.Personal);
        vault.PostReviewed(reopened,Third,[Row]);
        reopened.Decide([Key(Third)],ReviewChoice.Pending);
        Assert.False(reopened.Possible(Key(Third)));
        var earlier=Assert.Single(reopened.Matches(Key(Third))).Movement;
        Assert.Throws<InvalidOperationException>(()=>reopened.Link(Key(Third),earlier));
        reopened.Decide([Key(Third)],ReviewChoice.Excluded);
        vault.PostReviewed(reopened,Third,[Row]);
        Assert.Contains(vault.LedgerLines(),line=>line.Movement==earlier && line.Choice==ReviewChoice.Shared);
        Assert.Contains(vault.LedgerLines(),line=>line.Movement!=earlier && line.Choice==ReviewChoice.Excluded);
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
        Assert.False(restored.CanUnlink(Key(Second)));
        Assert.Equal(first,Assert.Single(restored.Find(Second)!.Items).Movement);
        Assert.Equal(ReviewChoice.Shared,restored.Choice(Key(Second)));
        restored.Decide([Key(Second)],ReviewChoice.Excluded);
        vault.PostReviewed(restored,Second,[Row]);
        Assert.Equal(ReviewChoice.Excluded,Assert.Single(vault.LedgerLines()).Choice);
        Assert.Throws<InvalidOperationException>(()=>vault.PostReviewed(review,First,[Row]));
    }

    [Fact]
    public void RecoveryUsesPostedIdentitiesOverDifferentNewerCheckpointAndKeepsDrafts()
    {
        using var vault=new Vault(Database,key);
        var posted=Review();
        Register(posted,First,Bank,Row);
        posted.Decide([Key(First)],ReviewChoice.Shared);
        vault.PostReviewed(posted,First,[Row]);
        var movement=Assert.Single(vault.LedgerLines()).Movement;

        var otherDirectory=directory.CreateSubdirectory("other");
        var other=new ReviewJournal(otherDirectory.FullName);
        Register(other,First,Card,Row);
        other.Decide([Key(First)],ReviewChoice.Excluded);
        Register(other,Second,Card,Row);
        other.Link(Key(Second),Assert.Single(other.Matches(Key(Second))).Movement);
        Register(other,Third,Bank,Row);
        other.Decide([Key(Third)],ReviewChoice.Personal);
        Assert.True(other.Revision>posted.Revision);
        Assert.Throws<InvalidOperationException>(()=>vault.PostReviewed(other,Third,[Row]));
        var earlier=File.ReadAllBytes(Path.Combine(otherDirectory.FullName,"review.v1"));

        var reconciled=vault.RestorePostedReview(otherDirectory.FullName);
        Assert.True(reconciled.ReconciledDifferentCheckpoint);
        Assert.Equal(earlier,File.ReadAllBytes(Assert.Single(otherDirectory.GetFiles("*.displaced")).FullName));
        Assert.Throws<IOException>(()=>other.Decide([Key(Third)],ReviewChoice.Excluded));
        Assert.Equal(Bank,reconciled.Find(First)!.Source);
        Assert.Equal(movement,Assert.Single(reconciled.Find(First)!.Items).Movement);
        Assert.Equal(ReviewChoice.Shared,reconciled.Choice(Key(First)));
        Assert.False(reconciled.CanChangeSource(First));
        Assert.Equal(Card,reconciled.Find(Second)!.Source);
        Assert.Equal(ReviewChoice.Pending,reconciled.Choice(Key(Second)));
        Assert.Equal(ReviewChoice.Personal,reconciled.Choice(Key(Third)));
        Assert.False(vault.RestorePostedReview(otherDirectory.FullName).ReconciledDifferentCheckpoint);
        vault.PostReviewed(reconciled,Third,[Row]);
        Assert.Equal(2,vault.LedgerLines().Count);

        reconciled.Decide([Key(First)],ReviewChoice.Personal);
        var withLocalEdits=vault.RestorePostedReview(otherDirectory.FullName);
        Assert.Equal(ReviewChoice.Personal,withLocalEdits.Choice(Key(First)));
        vault.PostReviewed(withLocalEdits,First,[Row]);
        Assert.Equal(ReviewChoice.Personal,Assert.Single(vault.LedgerLines(),line=>line.Movement==movement).Choice);
    }

    [Fact]
    public void PreviousCheckpointMustBeCheckedEvenWhenTheLedgerIsEmpty()
    {
        using var vault=new Vault(Database,key);
        var review=vault.RestorePostedReview(directory.FullName);
        Assert.True(review.HasLedgerProtection);
        Register(review,First,Bank,Row);
        File.Delete(Path.Combine(directory.FullName,"review.v1"));
        ReviewJournal.RecoverPrevious(directory.FullName);
        Assert.False(Review().HasLedgerProtection);
        Assert.True(vault.RestorePostedReview(directory.FullName).HasLedgerProtection);
    }

    [Fact]
    public void RestoringAnOlderLedgerUsesItsDecisionsEvenWhenTheLocalReviewDescendsFromIt()
    {
        using var live=new Vault(Database,key);
        var local=Review();
        Register(local,First,Bank,Row);
        local.Decide([Key(First)],ReviewChoice.Shared);
        live.PostReviewed(local,First,[Row]);

        string backup=Path.Combine(directory.FullName,"backup.db");
        live.Snapshot(backup,key);
        local.Decide([Key(First)],ReviewChoice.Personal);
        live.PostReviewed(local,First,[Row]);
        ReviewJournal.RequireLedgerCheck(directory.FullName);

        using var restored=new Vault(backup,key,true);
        var reconciled=restored.RestorePostedReview(directory.FullName);
        Assert.True(reconciled.ReconciledDifferentCheckpoint);
        Assert.True(reconciled.HasLedgerProtection);
        Assert.Equal(ReviewChoice.Shared,reconciled.Choice(Key(First)));
        Assert.Equal(ReviewChoice.Personal,Assert.Single(live.LedgerLines()).Choice);
        Assert.Single(directory.GetFiles("*.displaced"));
    }

    public void Dispose()
    {
        directory.Delete(recursive:true);
    }
}
