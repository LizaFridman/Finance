using System.IO;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Household.Storage;
using Household.Imports;

namespace Household.Desktop;

internal sealed record PostResult(bool InboxRemoved,bool InboxRetained,bool BackupFailed=false);

internal static class LedgerPosting
{
    public static PreviewBatch Preview(LedgerStore store,string digest)
    {
        var bytes=store.ReadOriginal(digest);
        try { return PreviewBatch.FromArchive(bytes); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    public static PostResult Save(LedgerStore store, ReviewJournal journal, PreviewBatch batch,
        int batchNumber, string inboxDirectory)
    {
        string digest=batch.Preview.Digest(batchNumber);
        string? path=batch.SourcePath(batchNumber);
        bool inbox=path!=null && string.Equals(Path.GetDirectoryName(path),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(inboxDirectory)),StringComparison.Ordinal);
        byte[] bytes=path==null || !File.Exists(path) ? store.ReadOriginal(digest) : Read(path);
        try
        {
            if(Convert.ToHexString(SHA256.HashData(bytes))!=digest) throw new InvalidDataException();
            ArchivePolicy.Check(bytes);
            using var stream=new MemoryStream(bytes,false);
            var rows=Statements.Read(stream).Select(e=>new LedgerInput(e.Sheet,e.Row,e.Date,e.DebitDate,
                e.SignedAgorot,new PreviewRow(e,batchNumber,false).Fingerprint())).ToArray();
            store.Post(journal,digest,bytes,rows);
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }

        try { store.BackupLocally(); }
        catch(Exception e) when(e is not OutOfMemoryException) { return new(false,inbox,true); }
        if(!inbox || !File.Exists(path)) return new(false,false);
        try
        {
            new Inbox(inboxDirectory).EnsureLocal();
            if(RemoveVerified(path,digest)) return new(true,false);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) { }
        return new(false,true);
    }

    static byte[] Read(string path)
    {
        if(File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new IOException();
        using var stream=File.OpenRead(path);
        if(stream.Length is <=0 or >16*1024*1024) throw new InvalidDataException();
        var bytes=new byte[stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }

    // Request DELETE and read access on the same Windows handle. Deny writers and
    // renames until the verified file is marked for removal. Never follow a file link.
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
    static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,
        uint disposition,uint flags,IntPtr template);
    [DllImport("kernel32.dll")]
    static extern bool SetFileInformationByHandle(SafeFileHandle file,int infoClass,ref int value,uint size);

    static bool RemoveVerified(string path,string digest)
    {
        using var handle=CreateFile(path,0x80010000,1,IntPtr.Zero,3,0x00200000,IntPtr.Zero);
        if(handle.IsInvalid || File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) return false;
        using var stream=new FileStream(handle,FileAccess.Read);
        if(stream.Length>16*1024*1024 || Convert.ToHexString(SHA256.HashData(stream))!=digest) return false;
        int delete=1;
        return SetFileInformationByHandle(handle,4,ref delete,sizeof(int));
    }
}
