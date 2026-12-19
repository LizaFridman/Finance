using System.Security.Cryptography;

namespace Household.Imports;

public sealed record PreviewRow(Entry Entry,int Batch,bool PossibleOverlap);

// A preview has no permission to modify evidence or financial balances.
public sealed class Preview
{
    readonly HashSet<string> sources=[];
    readonly List<PreviewRow> rows=[];
    readonly Dictionary<(bool,DateOnly,DateOnly?,long,string),int> seen=[];
    public IReadOnlyList<PreviewRow> Rows=>rows;
    public int DuplicateFiles { get; private set; }
    public int Files=>sources.Count;

    public void Add(Stream input)
    {
        if(!input.CanSeek || input.Length>16*1024*1024) throw new InvalidDataException();
        input.Position=0;
        string digest=Convert.ToHexString(SHA256.HashData(input));
        if(sources.Contains(digest)) { DuplicateFiles++; return; }
        var parsed=Statements.Read(input);
        var batch=Files+1;
        sources.Add(digest);
        foreach(var entry in parsed)
        {
            var key=(entry.IsBank,entry.Date,entry.DebitDate,entry.SignedAgorot,entry.Description.ToUpperInvariant());
            bool match=seen.TryGetValue(key,out int earlier) && earlier!=batch;
            seen.TryAdd(key,batch);
            rows.Add(new(entry,batch,match));
        }
    }
}
