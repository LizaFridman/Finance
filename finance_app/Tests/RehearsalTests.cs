using Household.Desktop;
using Household.Imports;
using Household.Storage;
using Xunit;

public sealed class RehearsalTests
{
    [Fact]
    public void KitLaunchAndRestartStaySeparateFromOtherKitsAndProfiles()
    {
        string local = Path.GetTempPath();
        string id = Guid.NewGuid().ToString("N");
        var kit = DesktopProfile.Local(local, false, id);
        Assert.True(kit.IsRehearsal);
        Assert.Contains(id, kit.Title("Ledger"));
        Assert.Equal(kit, DesktopProfile.Local(local, true, id));
        Assert.Equal(Path.Combine(local, "HouseholdFinanceKits", id), kit.Root);
        Assert.NotEqual(kit.Root, DesktopProfile.Local(local, true, Guid.NewGuid().ToString("N")).Root);
        Assert.NotEqual(kit.Root, DesktopProfile.Local(local, false).Root);
        Assert.NotEqual(kit.Root, DesktopProfile.Local(local, true).Root);
        foreach (var invalid in new[] { "", "../HouseholdFinance", Guid.Empty.ToString("N"), id + " " })
            Assert.Throws<InvalidOperationException>(() => DesktopProfile.Local(local, false, invalid));
    }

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
            var expected = new BackupSummary(1, 3, 3, 3, first, first.AddDays(4));
            Assert.Equal(expected, LedgerStore.VerifyBackup(backup, pass));
            Assert.False(LedgerStore.Exists(target));
            Assert.True(LedgerStore.RestoreIfConfirmed(backup, target, pass, summary =>
            {
                Assert.Equal(expected, summary);
                // The transfer drive can disappear once the entire snapshot is checked.
                Directory.Move(backup, backup + "-offline");
                return true;
            }));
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
            for (int i = 0; i < lines.Length; i++)
            {
                var details = recovered.Details(lines[i].Movement);
                Assert.Equal(new PostedEvidence(keys[i], first, first.AddDays(29)), Assert.Single(details.Evidence));
                Assert.Equal(i + 2, keys[i].Row);
                Assert.Equal(choices[i], Assert.Single(details.Decisions).Choice);
            }
            var archive=LedgerPosting.Preview(recovered,digest);
            Assert.Equal(digest,archive.Preview.Digest(1));
            Assert.Equal(new[]{"מכולת Demo","Book ספר","החזר Demo"},
                archive.Preview.Rows.OrderBy(x=>x.Entry.Date).Select(x=>x.Entry.Description));

            var damaged = backup + "-offline";
            var originalFile = Assert.Single(Directory.GetFiles(Path.Combine(damaged, "archives")));
            File.WriteAllBytes(originalFile, [0]);
            Assert.Throws<InvalidDataException>(() => LedgerStore.VerifyBackup(damaged, pass));
            var unused = Path.Combine(b.FullName, "unused");
            Assert.Throws<InvalidDataException>(() => LedgerStore.RestoreIfConfirmed(damaged, unused, pass,
                _ => throw new InvalidOperationException("Damaged backup reached confirmation.")));
            Assert.False(Directory.Exists(unused));
            Assert.Empty(b.GetDirectories("*.partial"));
            Assert.Equal(3, recovered.Lines().Count);
        }
        finally { root.Delete(true); }
    }
}
