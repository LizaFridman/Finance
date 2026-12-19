using System.Security.Cryptography;
using Household.Storage;
using Xunit;

public sealed class LedgerStoreTests : IDisposable
{
    private const string Passphrase = "synthetic recovery passphrase";
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("household-ledger-");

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
