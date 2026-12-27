using System.Security.Cryptography;

namespace Household.Storage;

public sealed partial class LedgerStore : IDisposable
{
    private const string DatabaseName = "ledger.db";
    private const string KeyName = "ledger.keys";
    private const string ArchivesName = "archives";
    private const int KeySize = 32;
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int Iterations = 600_000;
    private static ReadOnlySpan<byte> Format => "HFL1"u8;

    private readonly object gate = new();
    private readonly Vault vault;
    private readonly string directory;
    private readonly FileStream sessionLock;
    private readonly byte[] databaseKey;
    private readonly byte[] archiveKey;
    private readonly byte[] keyEnvelope;
    private bool disposed;

    private LedgerStore(string directory, FileStream sessionLock, Vault vault, byte[] databaseKey, byte[] archiveKey, byte[] keyEnvelope)
    {
        this.directory = directory;
        this.sessionLock = sessionLock;
        this.vault = vault;
        this.databaseKey = databaseKey;
        this.archiveKey = archiveKey;
        this.keyEnvelope = keyEnvelope;
    }

    public static bool Exists(string directory)
    {
        directory = SafePath(directory);
        // Surface an incomplete ledger through Open rather than starting a new one over it.
        return File.Exists(SafePath(Path.Combine(directory, DatabaseName)))
            || File.Exists(SafePath(Path.Combine(directory, KeyName)));
    }

    public static LedgerStore Create(string directory, string password)
    {
        if (password is null || password.Length < 12)
            throw new ArgumentException("Use a recovery passphrase of at least 12 characters.", nameof(password));

        string destination = EmptyDestination(directory);
        string staging = StartStaging(Path.GetDirectoryName(destination)!);
        byte[] keys = RandomNumberGenerator.GetBytes(2 * KeySize);
        byte[] databaseKey = keys[..KeySize];
        try
        {
            WriteEnvelope(Path.Combine(staging, KeyName), password, keys);
            using (var fresh = new Vault(Path.Combine(staging, DatabaseName), databaseKey))
                fresh.CheckIntegrity();
            Activate(staging, destination);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(keys);
            CryptographicOperations.ZeroMemory(databaseKey);
            RemoveStaging(staging);
        }
        return Open(destination, password);
    }

    public static LedgerStore Open(string directory, string password)
    {
        directory = SafePath(directory);
        var sessionLock = new FileStream(SafePath(Path.Combine(directory, "session.lock")),
            FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        try
        {
            var (databaseKey, archiveKey) = ReadEnvelope(Path.Combine(directory, KeyName), password, out byte[] keyEnvelope);
            try
            {
                RequireArchiveDirectory(directory);
                var live = new Vault(DatabasePath(directory), databaseKey, existingOnly: true);
                try
                {
                    Verify(live, directory, archiveKey);
                    return new LedgerStore(directory, sessionLock, live, databaseKey, archiveKey, keyEnvelope);
                }
                catch
                {
                    live.Dispose();
                    throw;
                }
            }
            catch
            {
                CryptographicOperations.ZeroMemory(databaseKey);
                CryptographicOperations.ZeroMemory(archiveKey);
                throw;
            }
        }
        catch
        {
            sessionLock.Dispose();
            throw;
        }
    }

    public IReadOnlyList<LedgerLine> Lines()
    {
        lock (gate)
        {
            ThrowIfDisposed();
            return vault.LedgerLines();
        }
    }

    public string Backup(string parentDirectory)
    {
        lock (gate)
        {
            ThrowIfDisposed();
            string staging = StartStaging(parentDirectory);
            try
            {
                var digests = vault.ArchivedDigests();
                vault.Snapshot(Path.Combine(staging, DatabaseName), databaseKey);
                // Copy the authenticated envelope that belongs to this open session.
                WriteEnvelopeFile(Path.Combine(staging, KeyName), keyEnvelope);
                foreach (string digest in digests)
                    File.Copy(ArchivePath(digest), ArchivePath(staging, digest));

                using (var copy = new Vault(DatabasePath(staging), databaseKey, existingOnly: true))
                {
                    Verify(copy, staging, archiveKey);
                    if (!copy.ArchivedDigests().ToHashSet(StringComparer.Ordinal).SetEquals(digests))
                        throw new InvalidDataException("Backup archive references differ from the ledger.");
                }

                string destination = Path.Combine(Path.GetDirectoryName(staging)!, "ledger-backup-" + Guid.NewGuid().ToString("N"));
                Directory.Move(staging, destination);
                return destination;
            }
            finally
            {
                RemoveStaging(staging);
            }
        }
    }

    public static BackupSummary VerifyBackup(string backupDirectory, string password)
    {
        string staging = StartStaging(Path.GetTempPath());
        try { return StageBackup(backupDirectory, staging, password); }
        finally { RemoveStaging(staging); }
    }

    public static void Restore(string backupDirectory, string emptyDestination, string password) =>
        RestoreIfConfirmed(backupDirectory, emptyDestination, password, _ => true);

    public static bool RestoreIfConfirmed(string backupDirectory, string emptyDestination, string password,
        Func<BackupSummary, bool> confirm)
    {
        ArgumentNullException.ThrowIfNull(confirm);
        string destination = EmptyDestination(emptyDestination);
        string staging = StartStaging(Path.GetDirectoryName(destination)!);
        try
        {
            var summary = StageBackup(backupDirectory, staging, password);
            if (!confirm(summary)) return false;
            // Activate only the verified copy, even if the transfer drive changes.
            Activate(staging, destination);
            return true;
        }
        finally { RemoveStaging(staging); }
    }

    private static BackupSummary StageBackup(string backupDirectory, string staging, string password)
    {
        string source = SafePath(backupDirectory);
        RequireArchiveDirectory(source);
        // Copying only the main file of an active ledger can omit journaled data.
        foreach (string name in new[] { "session.lock", DatabaseName + "-journal", DatabaseName + "-wal", DatabaseName + "-shm" })
            if (Path.Exists(SafePath(Path.Combine(source, name))))
                throw new InvalidDataException("Select a completed backup, not a working ledger.");
        string envelope = Path.Combine(staging, KeyName);
        File.Copy(SafePath(Path.Combine(source, KeyName)), envelope);
        var (databaseKey, archiveKey) = ReadEnvelope(envelope, password, out _);
        try
        {
            File.Copy(DatabasePath(source), Path.Combine(staging, DatabaseName));
            using var copy = new Vault(DatabasePath(staging), databaseKey, existingOnly: true);
            copy.CheckIntegrity();
            foreach (string digest in copy.ArchivedDigests())
            {
                string target = ArchivePath(staging, digest);
                File.Copy(ArchivePath(source, digest), target);
                VerifyArchive(target, digest, archiveKey);
            }
            return copy.SummarizeBackup();
        }
        finally
        {
            CryptographicOperations.ZeroMemory(databaseKey);
            CryptographicOperations.ZeroMemory(archiveKey);
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            try { vault.Dispose(); }
            finally
            {
                CryptographicOperations.ZeroMemory(databaseKey);
                CryptographicOperations.ZeroMemory(archiveKey);
                sessionLock.Dispose();
            }
        }
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(disposed, this);

    private string ArchivePath(string digest) => ArchivePath(directory, digest);

    private static string ArchivePath(string root, string digest)
    {
        if (digest.Length != 64 || digest.Any(c => c is not (>= '0' and <= '9' or >= 'A' and <= 'F')))
            throw new InvalidDataException("Invalid archive digest.");
        return SafePath(Path.Combine(root, ArchivesName, digest + ".bin"));
    }

    private static void RequireArchiveDirectory(string root)
    {
        if (!Directory.Exists(SafePath(Path.Combine(root, ArchivesName))))
            throw new InvalidDataException("The ledger archive directory is missing.");
    }

    private static string DatabasePath(string root)
    {
        string path = SafePath(Path.Combine(root, DatabaseName));
        foreach (string suffix in new[] { "-journal", "-wal", "-shm" })
            SafePath(path + suffix);
        return path;
    }

    private static void Verify(Vault candidate, string root, byte[] key)
    {
        candidate.CheckIntegrity();
        foreach (string digest in candidate.ArchivedDigests())
            VerifyArchive(ArchivePath(root, digest), digest, key);
    }

    private static void VerifyArchive(string path, string digest, byte[] key)
    {
        byte[] original = Archive.Open(path, key);
        try
        {
            if (!string.Equals(Convert.ToHexString(SHA256.HashData(original)), digest, StringComparison.Ordinal))
                throw new InvalidDataException("An encrypted original does not match its ledger reference.");
        }
        finally { CryptographicOperations.ZeroMemory(original); }
    }

    private static string SafePath(string path)
    {
        string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        for (string? current = fullPath; current is not null; current = Path.GetDirectoryName(current))
        {
            try
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Ledger paths cannot contain reparse points.");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
        return fullPath;
    }

    private static string EmptyDestination(string path)
    {
        string fullPath = SafePath(path);
        if (Path.GetDirectoryName(fullPath) is null || File.Exists(fullPath)
            || (Directory.Exists(fullPath) && Directory.EnumerateFileSystemEntries(fullPath).Any()))
            throw new IOException("Choose an empty ledger destination.");
        return fullPath;
    }

    private static string StartStaging(string parent)
    {
        parent = SafePath(parent);
        Directory.CreateDirectory(parent);
        string staging = Path.Combine(parent, ".ledger-" + Guid.NewGuid().ToString("N") + ".partial");
        Directory.CreateDirectory(Path.Combine(staging, ArchivesName));
        return staging;
    }

    private static void Activate(string staging, string destination)
    {
        destination = EmptyDestination(destination);
        if (Directory.Exists(destination))
            Directory.Delete(destination, recursive: false);
        Directory.Move(staging, destination);
    }

    private static void RemoveStaging(string staging)
    {
        if (Directory.Exists(staging))
            Directory.Delete(SafePath(staging), recursive: true);
    }

    private static byte[] DeriveKey(string password, ReadOnlySpan<byte> salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);

    private static int EnvelopePrefixSize => Format.Length + SaltSize + NonceSize;

    private static void WriteEnvelope(string path, string password, byte[] keys)
    {
        var envelope = new byte[EnvelopePrefixSize + TagSize + keys.Length];
        Format.CopyTo(envelope);
        var salt = envelope.AsSpan(Format.Length, SaltSize);
        var nonce = envelope.AsSpan(Format.Length + SaltSize, NonceSize);
        RandomNumberGenerator.Fill(salt);
        RandomNumberGenerator.Fill(nonce);
        var wrappingKey = DeriveKey(password, salt);
        try
        {
            using var aes = new AesGcm(wrappingKey, TagSize);
            aes.Encrypt(nonce, keys, envelope.AsSpan(EnvelopePrefixSize + TagSize),
                envelope.AsSpan(EnvelopePrefixSize, TagSize), envelope.AsSpan(0, EnvelopePrefixSize));
            WriteEnvelopeFile(path, envelope);
        }
        finally { CryptographicOperations.ZeroMemory(wrappingKey); }
    }

    private static void WriteEnvelopeFile(string path, byte[] envelope)
    {
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        output.Write(envelope);
        output.Flush(flushToDisk: true);
    }

    private static (byte[] DatabaseKey, byte[] ArchiveKey) ReadEnvelope(string path, string password, out byte[] envelope)
    {
        envelope = new byte[EnvelopePrefixSize + TagSize + 2 * KeySize];
        using (var input = File.OpenRead(SafePath(path)))
        {
            if (input.Length != envelope.Length)
                throw new InvalidDataException("Invalid ledger key envelope.");
            input.ReadExactly(envelope);
        }
        if (!envelope.AsSpan().StartsWith(Format))
            throw new InvalidDataException("Unsupported ledger key envelope.");

        var wrappingKey = DeriveKey(password, envelope.AsSpan(Format.Length, SaltSize));
        var keys = new byte[2 * KeySize];
        try
        {
            using var aes = new AesGcm(wrappingKey, TagSize);
            aes.Decrypt(envelope.AsSpan(Format.Length + SaltSize, NonceSize),
                envelope.AsSpan(EnvelopePrefixSize + TagSize), envelope.AsSpan(EnvelopePrefixSize, TagSize),
                keys, envelope.AsSpan(0, EnvelopePrefixSize));
            return (keys[..KeySize], keys[KeySize..]);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(wrappingKey);
            CryptographicOperations.ZeroMemory(keys);
        }
    }
}
