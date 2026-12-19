using System.Security.Cryptography;

namespace Household.Storage;

public sealed partial class LedgerStore
{
    public IReadOnlyList<string> Digests()
    {
        lock(gate)
        {
            ThrowIfDisposed();
            return vault.ArchivedDigests();
        }
    }

    public byte[] ReadOriginal(string digest)
    {
        lock(gate)
        {
            ThrowIfDisposed();
            if(!vault.ArchivedDigests().Contains(digest)) throw new InvalidDataException();
            var bytes=Archive.Open(ArchivePath(digest),archiveKey);
            if(Convert.ToHexString(SHA256.HashData(bytes))==digest) return bytes;
            CryptographicOperations.ZeroMemory(bytes);
            throw new InvalidDataException();
        }
    }

    public void Post(ReviewJournal journal,string digest,byte[] original,IReadOnlyList<LedgerInput> rows)
    {
        lock(gate)
        {
            ThrowIfDisposed();
            journal.EnsureCurrent();
            if(journal.Find(digest) is not {Start:not null,End:not null} file ||
                file.Items.Any(item=>journal.Choice(item.Key)==ReviewChoice.Pending))
                throw new InvalidOperationException("Finish review before saving.");
            journal.ValidateMapping(digest,rows.Select(r=>(r.Sheet,r.Row,r.Fingerprint)));
            if(Convert.ToHexString(SHA256.HashData(original))!=digest) throw new InvalidDataException();
            string path=ArchivePath(digest);
            // The database can never commit a reference before durable evidence exists.
            // An interrupted save may leave a sealed orphan. Verify it on retry.
            if(!File.Exists(path)) Archive.Seal(original,path,archiveKey);
            VerifyArchive(path,digest,archiveKey);
            vault.PostReviewed(journal,digest,rows);
        }
    }

    public void BackupLocally()
    {
        lock(gate)
        {
            ThrowIfDisposed();
            string parent=Path.Combine(Path.GetDirectoryName(directory)!,"LedgerBackups");
            Directory.CreateDirectory(SafePath(parent));
            Backup(parent);
        }
    }
}
