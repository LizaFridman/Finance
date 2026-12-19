using System.Security.Cryptography;

namespace Household.Storage;

// Receives only inputs cleared by the caller's retention policy.
// Originals are never deleted here. Restore to memory for inspection.
public static class Archive
{
    const int Limit=16*1024*1024;
    const int Tag=16;
    const int Nonce=12;
    static ReadOnlySpan<byte> Header=>"HF01"u8;

    public static void Seal(byte[] content,string destination,byte[] key)
    {
        if(content.Length is 0 or > Limit || key.Length!=32) throw new ArgumentException();
        var envelope=new byte[Header.Length+Nonce+Tag+content.Length];
        Header.CopyTo(envelope);
        var nonce=envelope.AsSpan(Header.Length,Nonce);
        RandomNumberGenerator.Fill(nonce);
        using var aes=new AesGcm(key,Tag);
        aes.Encrypt(nonce,content,envelope.AsSpan(Header.Length+Nonce+Tag),
            envelope.AsSpan(Header.Length+Nonce,Tag),Header);
        string temp=destination+"."+Guid.NewGuid().ToString("N")+".partial";
        try
        {
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                stream.Write(envelope);
                stream.Flush(true);
            }
            var check=Open(temp,key);
            try
            {
                if(!CryptographicOperations.FixedTimeEquals(check,content)) throw new CryptographicException();
            }
            finally { CryptographicOperations.ZeroMemory(check); }
            File.Move(temp,destination,false);
        }
        finally { if(File.Exists(temp)) File.Delete(temp); }
    }

    public static byte[] Open(string path,byte[] key)
    {
        int start=Header.Length+Nonce+Tag;
        using var input=File.OpenRead(path);
        if(input.Length<=start || input.Length>Limit+start || key.Length!=32)
            throw new InvalidDataException();
        var bytes=new byte[input.Length];
        input.ReadExactly(bytes);
        if(!bytes.AsSpan().StartsWith(Header)) throw new InvalidDataException();
        var content=new byte[bytes.Length-start];
        using var aes=new AesGcm(key,Tag);
        aes.Decrypt(bytes.AsSpan(Header.Length,Nonce),bytes.AsSpan(start),
            bytes.AsSpan(Header.Length+Nonce,Tag),content,Header);
        return content;
    }
}
