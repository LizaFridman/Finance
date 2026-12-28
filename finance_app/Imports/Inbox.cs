namespace Household.Imports;

// This snapshot stays in memory. Never persist paths or pass them to logs.
public sealed record Candidate(string Path, long Bytes, DateTime ModifiedUtc)
{
    public override string ToString() => "Statement candidate";
}

public sealed class Inbox(string folder)
{
    Candidate[] previous=[];
    Candidate[] delivered=[];
    public string Folder { get; } = Path.GetFullPath(folder);

    public void EnsureLocal()
    {
        if (new Uri(Folder).IsUnc || new DriveInfo(Path.GetPathRoot(Folder)!).DriveType!=DriveType.Fixed)
            throw new IOException("Inbox needs a local drive.");
        for(var dir=new DirectoryInfo(Folder);dir!=null;dir=dir.Parent)
            if(dir.Exists && dir.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("Inbox cannot use folder links.");
        Directory.CreateDirectory(Folder);
    }

    public static bool Supported(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".xlsx" or ".xls";

    // Two equal scans avoid reading a growing download. Never follow links or
    // recurse into subdirectories. Retry busy files on the next scan.
    public Candidate[]? Poll()
    {
        EnsureLocal();
        var current=new DirectoryInfo(Folder).EnumerateFiles()
            .Where(x=>Supported(x.Name) && !x.Name.StartsWith('~') &&
                (x.Attributes & (FileAttributes.ReparsePoint|FileAttributes.Hidden|FileAttributes.Temporary))==0)
            .OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase)
            .Select(x=>new Candidate(x.FullName,x.Length,x.LastWriteTimeUtc)).ToArray();
        if(!previous.SequenceEqual(current))
        {
            previous=current;
            return null;
        }
        return current.SequenceEqual(delivered) ? null : current;
    }

    public void Acknowledge(Candidate[] snapshot) => delivered=snapshot;
}

public sealed record FileResult(string Name, int Batch, string Detail, bool Retry=false)
{
    public string Label=> Batch switch
    {
        -1=>"All files",
        0=>Name+" · "+Detail,
        _=>$"{Batch} · {Name}"
    };
    public override string ToString()=>Detail;
}

public sealed class PreviewBatch
{
    readonly Dictionary<int,string> paths=[];
    public string? SourcePath(int batch)=>paths.GetValueOrDefault(batch);
    public static PreviewBatch FromArchive(byte[] content)
    {
        var batch=new PreviewBatch();
        using var input=new MemoryStream(content,false);
        batch.Preview.Add(input);
        batch.Results.Add(new("Archived statement",1,"Verified archive"));
        return batch;
    }
    public Preview Preview { get; } = new();
    public List<FileResult> Results { get; } = [];
    public bool NeedsRetry=>Results.Any(x=>x.Retry);

    public static PreviewBatch Read(IEnumerable<string> paths)
    {
        var batch=new PreviewBatch();
        foreach(var path in paths) batch.ReadOne(path);
        return batch;
    }

    void ReadOne(string path)
    {
        string name=Path.GetFileName(path);
        try
        {
            if (!Inbox.Supported(path) || File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
            {
                Results.Add(new(name,0,"Select a local Excel export."));
                return;
            }
            int first=Preview.Rows.Count;
            using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
            Preview.Add(stream);
            if(first==Preview.Rows.Count)
            {
                Results.Add(new(name,0,"Identical file already in this preview."));
                return;
            }
            paths.Add(Preview.Files,Path.GetFullPath(path));
            var rows=Preview.Rows.Skip(first).ToArray();
            var dates=rows.Select(x=>x.Entry.Date);
            var check=rows[0].Entry.IsBank
                ? rows.Length>1 ? "Running balances matched" : "Single bank row · no balance comparison"
                : "Sheet totals matched";
            Results.Add(new(name,Preview.Files,
                $"{check} · {rows.Length} rows · activity {dates.Min():dd MMM yyyy} – {dates.Max():dd MMM yyyy} · full coverage unverified"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Results.Add(new(name,0,"File unavailable. Finish downloading or close it and retry.",true));
        }
        catch (Exception e) when(e is not OutOfMemoryException)
        {
            // Parser exceptions may include raw data. Expose only fixed guidance.
            string message=e.Message switch
            {
                "Check worksheet total." or "Missing card total." => "Card total missing or inconsistent. Re-export the whole sheet.",
                "Check bank running balances." => "Bank balances disagree. Check for missing rows.",
                "Formula or error requires review." => "Use the original export without formulas.",
                "External workbook relationship." or "Unsupported active HTML content." =>
                    "External links or active content detected. Use a plain export.",
                "Ambiguous workbook cell." or "Unsupported workbook cell." =>
                    "A cell is ambiguous or unsupported. Download a fresh export.",
                "Check statement dates." or "Unsupported Excel date." => "Dates need review. Use the original export.",
                _ => "Unsupported or incomplete export. Check the layout and download again."
            };
            Results.Add(new(name,0,message));
        }
    }
}
