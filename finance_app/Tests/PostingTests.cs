using Household.Desktop;
using Household.Imports;
using Household.Storage;
using Xunit;

public sealed class PostingTests
{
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
            var file=Assert.Single(Directory.GetFiles(Path.Combine(backup,"archives")));
            File.AppendAllText(file,"bad");
            string invalid=Path.Combine(root.FullName,"Invalid");
            Assert.ThrowsAny<Exception>(()=>LedgerStore.Restore(backup,invalid,pass));
            Assert.False(Directory.Exists(invalid));
        }
        finally { root.Delete(true); }
    }
}
