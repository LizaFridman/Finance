using Household.Desktop;
using Household.Imports;
using Household.Storage;
using Xunit;

public sealed class RehearsalTests
{
    [Fact]
    public void KitBackupAloneRecoversAllThreeDecisionsAndTheOriginal()
    {
        var root=Directory.CreateTempSubdirectory();
        try
        {
            var a=root.CreateSubdirectory("A");
            string original=Path.Combine(a.FullName,"Demo.xls");
            File.Copy(Path.Combine(AppContext.BaseDirectory,"statement.html"),original);
            var batch=PreviewBatch.Read([original]);
            var rows=batch.Preview.Rows.OrderBy(x=>x.Entry.Date).ToArray();
            Assert.Equal(new long[]{-1000,-725,300},rows.Select(x=>x.Entry.SignedAgorot));
            string digest=batch.Preview.Digest(1);
            var journal=new ReviewJournal(Path.Combine(a.FullName,"Review"));
            var first=new DateOnly(2026,11,1);
            journal.Register(digest,new(true,1),first,first.AddDays(29),
                rows.Select(x=>(x.Entry.Sheet,x.Entry.Row,x.Fingerprint())));
            var keys=rows.Select(x=>new ReviewKey(digest,x.Entry.Sheet,x.Entry.Row)).ToArray();
            ReviewChoice[] choices=[ReviewChoice.Shared,ReviewChoice.Personal,ReviewChoice.Excluded];
            for(int i=0;i<keys.Length;i++) journal.Decide([keys[i]],choices[i]);
            string pass=Guid.NewGuid().ToString("N");
            string backup;
            using(var source=LedgerStore.Create(Path.Combine(a.FullName,"Ledger"),pass))
            {
                Assert.Equal(new PostResult(false,false),LedgerPosting.Save(source,journal,batch,1,Path.Combine(a.FullName,"Inbox")));
                backup=source.Backup(root.CreateSubdirectory("Transfer").FullName);
            }
            a.Delete(true);
            var b=root.CreateSubdirectory("B");
            string target=Path.Combine(b.FullName,"Ledger");
            LedgerStore.Restore(backup,target,pass);
            using var recovered=LedgerStore.Open(target,pass);
            var review=recovered.RestorePostedReview(Path.Combine(b.FullName,"Review"));
            var file=Assert.Single(review.Files);
            Assert.Equal(first,file.Start);
            Assert.Equal(first.AddDays(29),file.End);
            Assert.Equal(choices,keys.Select(review.Choice));
            Assert.False(review.CanChangeSource(digest));
            var lines=recovered.Lines().OrderBy(x=>x.Date).ToArray();
            Assert.Equal(choices,lines.Select(x=>x.Choice));
            Assert.All(lines,x=>Assert.Equal(1,x.EvidenceCount));
            var archive=LedgerPosting.Preview(recovered,digest);
            Assert.Equal(digest,archive.Preview.Digest(1));
            Assert.Equal(new[]{"מכולת Demo","Book ספר","החזר Demo"},
                archive.Preview.Rows.OrderBy(x=>x.Entry.Date).Select(x=>x.Entry.Description));
        }
        finally { root.Delete(true); }
    }
}
