using Household.Desktop;
using Household.Imports;
using Household.Storage;
using Microsoft.Data.Sqlite;
using Xunit;

public sealed class PostingTests
{
    [Fact]
    public void FailedCommitAfterCheckpointWriteCanBeReconciledAndRetried()
    {
        var root=Directory.CreateTempSubdirectory();
        try
        {
            string database=Path.Combine(root.FullName,"test.db");
            byte[] key=System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
            var review=new ReviewJournal(root.FullName);
            string digest=new('A',64);
            LedgerInput row=new(1,1,new(2026,11,1),null,-100,new('B',64));
            review.Register(digest,new(true,1),row.Date,row.Date,[(1,1,row.Fingerprint)]);
            review.Decide([new(digest,1,1)],ReviewChoice.Shared);
            using(var vault=new Vault(database,key))
            {
                using var db=new SqliteConnection(new SqliteConnectionStringBuilder
                {
                    DataSource=database,Password=Convert.ToBase64String(key),Pooling=false
                }.ToString());
                db.Open();
                using var cmd=db.CreateCommand();
                // A deferred violation fails COMMIT after all writes have succeeded.
                cmd.CommandText="""
                    CREATE TABLE fault (id TEXT REFERENCES ledger_movements(id) DEFERRABLE INITIALLY DEFERRED);
                    CREATE TRIGGER interrupt AFTER INSERT ON ledger_evidence BEGIN
                        INSERT INTO fault VALUES ('missing');
                    END;
                    """;
                cmd.ExecuteNonQuery();
                Assert.Equal(19,Assert.Throws<SqliteException>(()=>vault.PostReviewed(review,digest,[row])).SqliteErrorCode);
                Assert.True(new ReviewJournal(root.FullName).IsPosted(digest));
                cmd.CommandText="DROP TRIGGER interrupt; DROP TABLE fault;";
                cmd.ExecuteNonQuery();
            }
            using var reopened=new Vault(database,key,true);
            Assert.Empty(reopened.ArchivedDigests());
            Assert.Empty(reopened.LedgerLines());
            var recovered=reopened.RestorePostedReview(root.FullName);
            Assert.True(recovered.CanChangeSource(digest));
            reopened.PostReviewed(recovered,digest,[row]);
            Assert.Equal(ReviewChoice.Shared,Assert.Single(reopened.LedgerLines()).Choice);
            reopened.CheckIntegrity();
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public void RestartWithSealedOrphanThenRetryBusyInboxWithoutDuplicatingEvidence()
    {
        var root=Directory.CreateTempSubdirectory();
        try
        {
            const string pass="synthetic restart phrase";
            string inbox=root.CreateSubdirectory("Inbox").FullName;
            string path=Path.Combine(inbox,"statement.xls");
            File.WriteAllText(path,InboxTests.Valid);
            var batch=PreviewBatch.Read([path]);
            var row=Assert.Single(batch.Preview.Rows);
            string digest=batch.Preview.Digest(1);
            string reviews=Path.Combine(root.FullName,"Review");
            var review=new ReviewJournal(reviews);
            review.Register(digest,new(true,1),new(2026,11,1),new(2026,11,30),
                [(row.Entry.Sheet,row.Entry.Row,row.Fingerprint())]);
            review.Decide([new(digest,row.Entry.Sheet,row.Entry.Row)],ReviewChoice.Shared);

            // Recreate the on-disk boundary after sealing but before SQL commit
            // using an empty snapshot and a genuine archive under the same key.
            string seed=Path.Combine(root.FullName,"Seed");
            string ledger=Path.Combine(root.FullName,"Ledger");
            string empty;
            using(var store=LedgerStore.Create(seed,pass))
            {
                empty=store.Backup(root.CreateSubdirectory("Snapshots").FullName);
                store.Post(review,digest,File.ReadAllBytes(path),
                    [new(row.Entry.Sheet,row.Entry.Row,row.Entry.Date,row.Entry.DebitDate,
                        row.Entry.SignedAgorot,row.Fingerprint())]);
            }
            LedgerStore.Restore(empty,ledger,pass);
            var archive=Assert.Single(Directory.GetFiles(Path.Combine(seed,"archives")));
            string orphan=Path.Combine(ledger,"archives",Path.GetFileName(archive));
            File.Copy(archive,orphan);
            LedgerLine posted;
            using(var store=LedgerStore.Open(ledger,pass))
            using(var busy=File.OpenRead(path))
            {
                Assert.Empty(store.Digests());
                Assert.Equal(new PostResult(false,true),LedgerPosting.Save(store,new(reviews),batch,1,inbox));
                Assert.Equal(File.ReadAllBytes(archive),File.ReadAllBytes(orphan));
                posted=Assert.Single(store.Lines());
                Assert.Equal(1,posted.EvidenceCount);
                Assert.True(File.Exists(path));
            }
            using var reopened=LedgerStore.Open(ledger,pass);
            File.AppendAllText(path," ");
            Assert.Throws<InvalidDataException>(()=>LedgerPosting.Save(reopened,new(reviews),batch,1,inbox));
            Assert.Equal(InboxTests.Valid+" ",File.ReadAllText(path));
            File.WriteAllText(path,InboxTests.Valid);
            Assert.Equal(new PostResult(true,false),LedgerPosting.Save(reopened,new(reviews),PreviewBatch.Read([path]),1,inbox));
            Assert.False(File.Exists(path));
            Assert.Equal(posted,Assert.Single(reopened.Lines()));
            Assert.Equal(digest,Assert.Single(reopened.Digests()));
        }
        finally { root.Delete(true); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VerifiedBackupRestoresHebrewEvidenceAndDecisions(bool inInbox)
    {
        var root=Directory.CreateTempSubdirectory();
        try
        {
            string inbox=root.CreateSubdirectory("Inbox").FullName;
            string path=Path.Combine(inInbox?inbox:root.FullName,"תנועות.xls");
            File.WriteAllText(path,InboxTests.Valid);
            var batch=PreviewBatch.Read([path]);
            var row=Assert.Single(batch.Preview.Rows);
            string digest=batch.Preview.Digest(1);
            ReviewKey key=new(digest,row.Entry.Sheet,row.Entry.Row);
            var review=new ReviewJournal(Path.Combine(root.FullName,"Review"));
            review.Register(digest,new(true,1),new(2026,11,1),new(2026,11,30),
                [(key.Sheet,key.Row,row.Fingerprint())]);
            const string pass="synthetic test phrase";
            using var store=LedgerStore.Create(Path.Combine(root.FullName,"Ledger"),pass);
            PostResult Save()=>LedgerPosting.Save(store,review,batch,1,inbox);
            Assert.Throws<InvalidOperationException>(()=>Save());
            review.Decide([key],ReviewChoice.Shared);
            File.AppendAllText(path," ");
            Assert.Throws<InvalidDataException>(()=>Save());
            Assert.Empty(store.Digests());
            File.WriteAllText(path,InboxTests.Valid);
            if(inInbox)
            {
                string blocked=Path.Combine(root.FullName,"LedgerBackups");
                File.WriteAllText(blocked,"block automatic backup");
                Assert.Equal(new PostResult(false,true,true),Save());
                Assert.True(File.Exists(path));
                Assert.Single(store.Lines());
                File.Delete(blocked);
            }
            Assert.Equal(new PostResult(inInbox,false),Save());
            Assert.Equal(!inInbox,File.Exists(path));
            var line=Assert.Single(store.Lines());
            Assert.Equal(-1000,line.SignedAgorot);
            var backup=Assert.Single(Directory.GetDirectories(Path.Combine(root.FullName,"LedgerBackups")));
            string target=Path.Combine(root.FullName,"Recovered");
            LedgerStore.Restore(backup,target,pass);
            using var restored=LedgerStore.Open(target,pass);
            var journal=restored.RestorePostedReview(Path.Combine(root.FullName,"Fresh"));
            Assert.Equal(ReviewChoice.Shared,journal.Choice(key));
            var archived=LedgerPosting.Preview(restored,digest);
            Assert.Equal("מכולת",Assert.Single(archived.Preview.Rows).Entry.Description);
            Assert.Equal(line,Assert.Single(restored.Lines()));
            journal.Decide([key],ReviewChoice.Personal);
            Assert.Equal(new PostResult(false,false),LedgerPosting.Save(restored,journal,archived,1,inbox));
            Assert.Equal(line with {Choice=ReviewChoice.Personal},Assert.Single(restored.Lines()));
            var revised = restored.Backup(root.FullName);
            var previous = LedgerStore.VerifyBackup(backup, pass);
            Assert.Equal(new BackupSummary(1, 1, 1, 1, line.Date, line.Date), previous);
            Assert.Equal(previous with { Decisions = 2 }, LedgerStore.VerifyBackup(revised, pass));
            var file=Assert.Single(Directory.GetFiles(Path.Combine(backup,"archives")));
            File.AppendAllText(file,"bad");
            string invalid=Path.Combine(root.FullName,"Invalid");
            Assert.ThrowsAny<Exception>(()=>LedgerStore.Restore(backup,invalid,pass));
            Assert.False(Directory.Exists(invalid));
        }
        finally { root.Delete(true); }
    }
}
