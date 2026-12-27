using System.Security.Cryptography;
using Household.Storage;
using Xunit;

public sealed class LedgerStoreTests : IDisposable
{
    private const string Passphrase = "synthetic recovery passphrase";
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("household-ledger-");

    [Fact]
    public void VerifyAndDeclineLeaveBackupAndDestinationAlone()
    {
        string target = Path.Combine(root.FullName, "target");
        using var live = LedgerStore.Create(Path.Combine(root.FullName, "live"), Passphrase);
        string backup = live.Backup(root.FullName);
        var original = Directory.GetFiles(backup).ToDictionary(path => path, File.ReadAllBytes);
        var summary = LedgerStore.VerifyBackup(backup, Passphrase);
        Assert.Equal(new BackupSummary(0, 0, 0, 0, null, null), summary);
        Assert.ThrowsAny<CryptographicException>(() => LedgerStore.VerifyBackup(backup, "wrong"));
        bool asked = false;
        Assert.False(LedgerStore.RestoreIfConfirmed(backup, target, Passphrase, preview =>
        {
            asked = true;
            Assert.Equal(summary, preview);
            Assert.False(Directory.Exists(target));
            return false;
        }));
        Assert.True(asked);
        Assert.False(Directory.Exists(target));
        Assert.Empty(root.GetDirectories("*.partial"));
        Assert.Equal(original.Count, Directory.GetFiles(backup).Length);
        foreach (var file in original) Assert.Equal(file.Value, File.ReadAllBytes(file.Key));
        Assert.Empty(live.Lines());
    }

    [Fact]
    public void WorkingLedgerAndUnfinishedSnapshotsAreRejectedBeforeConfirmation()
    {
        string folder = Path.Combine(root.FullName, "live");
        using var live = LedgerStore.Create(folder, Passphrase);
        Assert.Throws<InvalidDataException>(() => LedgerStore.VerifyBackup(folder, Passphrase));
        string backup = live.Backup(root.FullName);
        string target = Path.Combine(root.FullName, "restore");
        foreach (string suffix in new[] { "-journal", "-wal", "-shm" })
        {
            string sidecar = Path.Combine(backup, "ledger.db" + suffix);
            File.WriteAllText(sidecar, "unfinished");
            Assert.Throws<InvalidDataException>(() => LedgerStore.RestoreIfConfirmed(backup, target, Passphrase,
                _ => throw new InvalidOperationException("Unexpected confirmation.")));
            File.Delete(sidecar);
        }
        Assert.False(Directory.Exists(target));
        Assert.Empty(root.GetDirectories("*.partial"));
    }

    [Fact]
    public void RestoreRechecksDestinationAfterConfirmationAndCleansUpOnInterruption()
    {
        using var live = LedgerStore.Create(Path.Combine(root.FullName, "live"), Passphrase);
        string backup = live.Backup(root.FullName);
        string target = Path.Combine(root.FullName, "target");
        Assert.Throws<OperationCanceledException>(() => LedgerStore.RestoreIfConfirmed(backup, target,
            Passphrase, _ => throw new OperationCanceledException()));
        Assert.False(Directory.Exists(target));
        string marker = Path.Combine(target, "keep.txt");
        Assert.Throws<IOException>(() => LedgerStore.RestoreIfConfirmed(backup, target, Passphrase, _ =>
        {
            Directory.CreateDirectory(target);
            File.WriteAllText(marker, "untouched");
            return true;
        }));
        Assert.Equal("untouched", File.ReadAllText(marker));
        Assert.False(LedgerStore.Exists(target));
        Assert.Empty(root.GetDirectories("*.partial"));
    }

    [Fact]
    public void BackupReopensAfterRemovingTheLiveLedger()
    {
        string live = Path.Combine(root.FullName, "live");
        string backups = Path.Combine(root.FullName, "backups");
        string target = Path.Combine(root.FullName, "restored");
        string backup;
        using (var store = LedgerStore.Create(live, Passphrase))
        {
            Assert.ThrowsAny<IOException>(() => LedgerStore.Open(live, Passphrase));
            backup = store.Backup(backups);
            Assert.NotEqual(backup, store.Backup(backups));
        }

        using (var reopened = LedgerStore.Open(live, Passphrase))
            Assert.Empty(reopened.Lines());

        Directory.Delete(live, recursive: true);
        Directory.CreateDirectory(target);
        LedgerStore.Restore(backup, target, Passphrase);
        using var restored = LedgerStore.Open(target, Passphrase);
        Assert.Empty(restored.Lines());
        Assert.Throws<IOException>(() => LedgerStore.Restore(backup, target, Passphrase));
    }

    [Fact]
    public void WrongPassphraseAndDamagedBackupLeaveDestinationEmpty()
    {
        string live = Path.Combine(root.FullName, "live");
        string target = Directory.CreateDirectory(Path.Combine(root.FullName, "target")).FullName;
        string backups = Path.Combine(root.FullName, "backups");
        using var store = LedgerStore.Create(live, Passphrase);
        string damaged = store.Backup(backups);
        string verified = store.Backup(backups);

        Assert.ThrowsAny<CryptographicException>(() => LedgerStore.Restore(damaged, target, "synthetic wrong password"));
        Assert.Empty(Directory.EnumerateFileSystemEntries(target));

        string envelope = Path.Combine(damaged, "ledger.keys");
        byte[] bytes = File.ReadAllBytes(envelope);
        bytes[^1] ^= 1;
        File.WriteAllBytes(envelope, bytes);
        Assert.ThrowsAny<CryptographicException>(() => LedgerStore.Restore(damaged, target, Passphrase));
        Assert.Empty(Directory.EnumerateFileSystemEntries(target));

        LedgerStore.Restore(verified, target, Passphrase);
        using var restored = LedgerStore.Open(target, Passphrase);
        Assert.Empty(restored.Lines());
    }

    public void Dispose() => root.Delete(recursive: true);
}
