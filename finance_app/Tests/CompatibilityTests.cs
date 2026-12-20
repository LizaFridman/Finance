using System.Security.Cryptography;
using Household.Desktop;
using Household.Imports;
using Household.Storage;
using Microsoft.Data.Sqlite;
using Xunit;

public sealed class CompatibilityTests
{
    private const string PhaseVariable = "FINANCE_SQLCIPHER_PHASE";
    private const string FixtureVariable = "FINANCE_SQLCIPHER_FIXTURE";
    private const string LegacyVersion = "4.5.2 community";
    private const string Passphrase = "synthetic cross-version fixture";
    private const string PracticeEntry = "synthetic review";
    private const string OriginalPractice = "משותף";
    private const string RevisedPractice = "אישי";
    private static readonly DateOnly Start = new(2026, 11, 1);
    private static readonly ReviewChoice[] OriginalChoices = [ReviewChoice.Shared, ReviewChoice.Personal, ReviewChoice.Excluded];
    private static readonly ReviewChoice[] RevisedChoices = [ReviewChoice.Personal, ReviewChoice.Personal, ReviewChoice.Excluded];
    private static string Statement => Path.Combine(AppContext.BaseDirectory, "statement.html");

    // These phases intentionally run in separate processes loading different native binaries.
    public sealed class CompatibilityPhaseAttribute : FactAttribute
    {
        public CompatibilityPhaseAttribute(string phase)
        {
            if (Environment.GetEnvironmentVariable(PhaseVariable) != phase)
                Skip = $"Selected only by {PhaseVariable}={phase}.";
        }
    }

    [CompatibilityPhase("baseline")]
    public void LegacyBuildCreatesSyntheticLedgerBackupAndPractice()
    {
        Assert.Equal(LegacyVersion, CipherVersion());
        string root = FixtureRoot();
        Assert.False(Path.Exists(root), "Use a new fixture directory for baseline generation.");
        Directory.CreateDirectory(root);
        string original = Path.Combine(root, "Demo.xls");
        File.Copy(Statement, original);
        var batch = PreviewBatch.Read([original]);
        var rows = batch.Preview.Rows.OrderBy(x => x.Entry.Date).ToArray();
        string digest = batch.Preview.Digest(1);
        string live = Path.Combine(root, "LegacyLive");
        using (var ledger = LedgerStore.Create(live, Passphrase))
        {
            var journal = new ReviewJournal(Path.Combine(root, "LegacyReview"));
            journal.Register(digest, new(true, 1), Start, Start.AddDays(29),
                rows.Select(x => (x.Entry.Sheet, x.Entry.Row, x.Fingerprint())));
            for (int i = 0; i < rows.Length; i++)
            {
                var key = new ReviewKey(digest, rows[i].Entry.Sheet, rows[i].Entry.Row);
                journal.Decide([key], OriginalChoices[i]);
            }
            Assert.Equal(new PostResult(false, false), LedgerPosting.Save(ledger, journal, batch, 1, Path.Combine(root, "Inbox")));
            VerifyLedger(ledger, OriginalChoices);
            string backup = ledger.Backup(Path.Combine(root, "LegacyBackups"));
            Directory.Move(backup, Path.Combine(root, "LegacyBackup"));
        }
        using (var practice = Vault.Rehearsal(Path.Combine(root, "LegacyPractice")))
        {
            practice.Save(PracticeEntry, OriginalPractice);
            Assert.Equal(1, practice.Revision());
        }
        File.Delete(original);
        File.WriteAllLines(Path.Combine(root, "baseline-hashes.txt"), BaselineHashes(root));
    }

    [CompatibilityPhase("candidate")]
    public void ReplacementBuildUnlocksWritesBacksUpAndRestoresLegacyData()
    {
        Assert.Equal("4.22.0 community", CipherVersion());
        string root = FixtureRoot();
        VerifyBaselineHashes(root);
        string work = Path.Combine(root, "Candidate-" + Guid.NewGuid().ToString("N"));
        string live = Path.Combine(work, "Live");
        CopyTree(Path.Combine(root, "LegacyLive"), live);
        using (var ledger = LedgerStore.Open(live, Passphrase))
            VerifyLedger(ledger, OriginalChoices);

        string restored = Path.Combine(work, "Restored");
        LedgerStore.Restore(Path.Combine(root, "LegacyBackup"), restored, Passphrase);
        string backup;
        using (var ledger = LedgerStore.Open(restored, Passphrase))
        {
            VerifyLedger(ledger, OriginalChoices);
            var journal = ledger.RestorePostedReview(Path.Combine(work, "Review"));
            var file = Assert.Single(journal.Files);
            Assert.Equal(Start, file.Start);
            Assert.Equal(Start.AddDays(29), file.End);
            var batch = LedgerPosting.Preview(ledger, file.Digest);
            var first = batch.Preview.Rows.MinBy(x => x.Entry.Date)!.Entry;
            journal.Decide([new(file.Digest, first.Sheet, first.Row)], RevisedChoices[0]);
            Assert.Equal(new PostResult(false, false), LedgerPosting.Save(ledger, journal, batch, 1, Path.Combine(work, "Inbox")));
            VerifyLedger(ledger, RevisedChoices);
        }
        using (var reopened = LedgerStore.Open(restored, Passphrase))
        {
            VerifyLedger(reopened, RevisedChoices);
            backup = reopened.Backup(Path.Combine(work, "Backups"));
        }
        string recovered = Path.Combine(work, "Recovered");
        LedgerStore.Restore(backup, recovered, Passphrase);
        using (var ledger = LedgerStore.Open(recovered, Passphrase))
            VerifyLedger(ledger, RevisedChoices);

        string practicePath = Path.Combine(work, "Practice");
        CopyTree(Path.Combine(root, "LegacyPractice"), practicePath);
        using (var practice = Vault.Rehearsal(practicePath))
        {
            Assert.Equal(OriginalPractice, practice.Load(PracticeEntry));
            Assert.Equal(1, practice.Revision());
            practice.Save(PracticeEntry, RevisedPractice);
        }
        using (var practice = Vault.Rehearsal(practicePath))
        {
            Assert.Equal(RevisedPractice, practice.Load(PracticeEntry));
            Assert.Equal(2, practice.Revision());
        }
        VerifyBaselineHashes(root);
        File.WriteAllText(Path.Combine(work, "verified.txt"), CipherVersion());
    }

    [CompatibilityPhase("rollback")]
    public void LegacyBuildRestoresUntouchedPreReplacementBackup()
    {
        Assert.Equal(LegacyVersion, CipherVersion());
        string root = FixtureRoot();
        Assert.Contains(Directory.EnumerateDirectories(root, "Candidate-*"),
            candidate => File.Exists(Path.Combine(candidate, "verified.txt")));
        VerifyBaselineHashes(root);
        string work = Path.Combine(root, "Rollback-" + Guid.NewGuid().ToString("N"));
        LedgerStore.Restore(Path.Combine(root, "LegacyBackup"), work, Passphrase);
        using (var ledger = LedgerStore.Open(work, Passphrase))
            VerifyLedger(ledger, OriginalChoices);
        VerifyBaselineHashes(root);
    }

    private static string FixtureRoot()
    {
        string? path = Environment.GetEnvironmentVariable(FixtureVariable);
        Assert.False(string.IsNullOrWhiteSpace(path), $"Set {FixtureVariable} to the synthetic fixture directory.");
        Assert.True(Path.IsPathFullyQualified(path));
        return Path.GetFullPath(path);
    }

    private static void VerifyLedger(LedgerStore ledger, ReviewChoice[] choices)
    {
        var lines = ledger.Lines().OrderBy(x => x.Date).ToArray();
        Assert.Equal(choices, lines.Select(line => line.Choice));
        Assert.Equal(new long[] { -1000, -725, 300 }, lines.Select(line => line.SignedAgorot));
        Assert.All(lines, line => Assert.Equal(1, line.EvidenceCount));
        Assert.Equal(File.ReadAllBytes(Statement), ledger.ReadOriginal(Assert.Single(ledger.Digests())));
    }

    private static string CipherVersion()
    {
        using var db = new SqliteConnection("Data Source=:memory:;Pooling=False");
        db.Open();
        using var query = db.CreateCommand();
        query.CommandText = "PRAGMA cipher_version";
        return Assert.IsType<string>(query.ExecuteScalar());
    }

    private static IEnumerable<string> BaselineHashes(string root)
    {
        foreach (string folder in new[] { "LegacyLive", "LegacyBackup", "LegacyPractice" })
        {
            foreach (string file in Directory.EnumerateFiles(Path.Combine(root, folder), "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
            {
                using var input = File.OpenRead(file);
                yield return $"{Convert.ToHexString(SHA256.HashData(input))} {Path.GetRelativePath(root, file)}";
            }
        }
    }

    private static void VerifyBaselineHashes(string root) =>
        Assert.Equal(File.ReadAllLines(Path.Combine(root, "baseline-hashes.txt")), BaselineHashes(root));

    private static void CopyTree(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.EnumerateFiles(source))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
        foreach (string directory in Directory.EnumerateDirectories(source))
            CopyTree(directory, Path.Combine(destination, Path.GetFileName(directory)));
    }
}
