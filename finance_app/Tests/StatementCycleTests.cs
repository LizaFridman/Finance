using Household.Desktop;
using Household.Imports;
using Household.Storage;
using Xunit;

public sealed class StatementCycleTests
{
    // Two genuine identical purchases plus a credit and a later purchase.
    static readonly (string Date, string Name, int Amount, int Balance, ReviewChoice Choice)[] Facts =
    [
        ("02/01/2026", "קפה", -10, 90, ReviewChoice.Shared),
        ("02/01/2026", "קפה", -10, 80, ReviewChoice.Personal),
        ("31/01/2026", "Credit", 5, 85, ReviewChoice.Excluded),
        ("01/02/2026", "Shop", -15, 70, ReviewChoice.Shared)
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MonthlyPartialAndAnnualAgreeAfterReimportAndRecovery(bool annualFirst)
    {
        var root = Directory.CreateTempSubdirectory("statement-cycle-");
        try
        {
            var source = new ReviewSource(true, 1);
            DateOnly start = new(2026, 1, 1);
            var files = new[] { (First:0, Count:3, Start:start, End:start.AddDays(30)),
                (First:2, Count:2, Start:start.AddDays(30), End:start.AddDays(31)),
                (First:0, Count:4, Start:start, End:start.AddYears(1).AddDays(-1)) };
            string folder = Path.Combine(root.FullName, "Review");
            string pass = Guid.NewGuid().ToString("N");
            var identities = new Dictionary<int, Guid>();
            string backup;
            using (var store = LedgerStore.Create(Path.Combine(root.FullName, "Live"), pass))
            {
                foreach (var file in annualFirst ? files.Reverse() : files)
                {
                    string path = Path.Combine(root.FullName, $"{file.Count}.xls");
                    var html = InboxTests.Valid.Split("<tr><td>")[0];
                    foreach (var f in Facts.Skip(file.First).Take(file.Count))
                        html += $"<tr><td>{f.Date}</td><td>{f.Date}</td><td>{f.Name}</td><td></td>" +
                            $"<td>{Math.Max(-f.Amount,0)}</td><td>{Math.Max(f.Amount,0)}</td><td>{f.Balance}</td><td></td><td></td></tr>";
                    File.WriteAllText(path, html + "</table>");
                    var batch = PreviewBatch.Read([path]);
                    var digest = batch.Preview.Digest(1);
                    var rows = batch.Preview.Rows;
                    Assert.Equal(file.Count, rows.Count);
                    var journal = new ReviewJournal(folder);
                    journal.Register(digest, source, file.Start, file.End,
                        rows.Select(row => (row.Entry.Sheet, row.Entry.Row, row.Fingerprint())));
                    for (int index = 0; index < rows.Count; index++)
                    {
                        int fact = file.First + index;
                        var key = new ReviewKey(digest, 1, rows[index].Entry.Row);
                        Assert.Equal(ReviewChoice.Pending, journal.Choice(key));
                        if (identities.TryGetValue(fact, out var id))
                        {
                            Assert.True(journal.Possible(key));
                            journal.Link(key, id);
                        }
                        else
                        {
                            journal.Decide([key], Facts[fact].Choice);
                            identities.Add(fact, journal.Find(digest)!.Items.Single(x => x.Key == key).Movement);
                        }
                        Assert.Equal(Facts[fact].Choice, journal.Choice(key));
                    }
                    string inbox = Path.Combine(root.FullName, "Inbox");
                    Assert.Equal(new PostResult(false,false), LedgerPosting.Save(store,journal,batch,1,inbox));
                    string renamed = path + ".copy.xls";
                    File.Copy(path, renamed);
                    Assert.Equal(new PostResult(false,false), LedgerPosting.Save(store,new(folder),PreviewBatch.Read([renamed]),1,inbox));
                    Assert.True(File.Exists(path));
                }
                backup = store.Backup(root.FullName);
                var missingArchive = Directory.GetFiles(Path.Combine(root.FullName, "Live", "archives"))[0];
                using (File.Open(missingArchive, FileMode.Open, FileAccess.Read, FileShare.None))
                    Assert.ThrowsAny<IOException>(() => store.Backup(root.FullName));
                Assert.Single(root.GetDirectories("ledger-backup-*"));
                Assert.Empty(root.GetDirectories("*.partial"));
            }
            Assert.Equal(new BackupSummary(3,4,9,4,start.AddDays(1),start.AddDays(31)), LedgerStore.VerifyBackup(backup,pass));
            string target = Path.Combine(root.FullName,"Recovered");
            LedgerStore.Restore(backup,target,pass);
            using var restored = LedgerStore.Open(target,pass);
            var review = restored.RestorePostedReview(Path.Combine(root.FullName,"Fresh"));
            Assert.Empty(review.Gaps(source,new(start,start.AddYears(1).AddDays(-1))));
            var lines = restored.Lines();
            var all = LedgerReport.Filter(lines);
            Assert.Equal(35m, all.Outflows);
            Assert.Equal(5m, all.Inflows);
            Assert.Equal(9L, all.EvidenceRows);
            Assert.Equal(4, all.Rows.Length);
            var january = LedgerReport.Filter(lines,source,ReviewChoice.Shared,start,true);
            Assert.Equal(identities[0],Assert.Single(january.Rows).Movement);
            Assert.Equal(10m,january.Outflows);
            Assert.Equal(2L,january.EvidenceRows);
            Assert.Empty(LedgerReport.Filter(lines,new(true,2)).Rows);
            Assert.Empty(LedgerReport.Filter(lines,month:start.AddYears(1)).Rows);
            foreach (var pair in identities)
            {
                var detail = restored.Details(pair.Value);
                Assert.Equal(Facts[pair.Key].Choice, Assert.Single(detail.Decisions).Choice);
                Assert.All(detail.Evidence, e => Assert.Equal(Facts[pair.Key].Choice, review.Choice(e.Key)));
            }
        }
        finally { root.Delete(true); }
    }
}
