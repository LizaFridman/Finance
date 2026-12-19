using Household.Domain;
using System.Security.Cryptography;
using System.Text.Json;

namespace Household.Storage;

public enum ReviewChoice { Pending, Shared, Personal, Excluded }
public readonly record struct ReviewSource(bool Bank,int Number)
{
    public override string ToString() => $"{(Bank?"Bank":"Card")} {Number}";
}
public readonly record struct ReviewKey(string Digest,int Sheet,int Row);
public sealed record ReviewItem(ReviewKey Key,string Fingerprint,Guid Movement);
public sealed record ReviewedFile(string Digest,ReviewSource Source,DateOnly? Start,DateOnly? End,
    ReviewItem[] Items);
public sealed record Decision(Guid Movement,ReviewChoice Choice,DateTimeOffset When);
public sealed record Match(ReviewKey Key,int FileNumber,Guid Movement,ReviewChoice Choice);

// A user-scoped checkpoint, separate from the ledger, original files and practice database.
// Only derived row fingerprints, file digests, source slots, ranges and decisions are saved.
public sealed class ReviewJournal
{
    sealed record State(int Version,long Revision,List<ReviewedFile> Files,List<Decision> Changes,
        Guid Checkpoint,List<ReviewEdit> Edits,Guid? Generation=null,LedgerReview? Ledger=null,
        bool NeedsLedgerCheck=false);
    sealed record LedgerReview(Guid Checkpoint,Guid Previous,HashSet<string> Posted);
    sealed record ReviewEdit(DateTimeOffset When,string Digest,ReviewSource Source,DateOnly? Start,
        DateOnly? End,ReviewKey? Row=null,Guid? Previous=null,Guid? Current=null);
    readonly string path;
    State state;
    Dictionary<Guid,ReviewChoice> choices=[];
    Dictionary<ReviewKey,ReviewItem> items=[];
    HashSet<Guid> linked=[];
    HashSet<ReviewKey> possible=[];
    public IReadOnlyList<ReviewedFile> Files=>state.Files;
    public long Revision=>state.Revision;
    public bool HasLedgerProtection=>state.Ledger!=null && !state.NeedsLedgerCheck;
    public bool ReconciledDifferentCheckpoint { get; private set; }

    public ReviewJournal(string directory)
    {
        Directory.CreateDirectory(directory);
        path=Path.Combine(directory,"review.v1");
        state=Read();
        Index();
    }

    State Read()
    {
        if(!File.Exists(path))
        {
            if(File.Exists(path+".previous")) throw new InvalidDataException("Review file missing.");
            return new(1,0,[],[],Guid.Empty,[]);
        }
        return Decode(path);
    }

    static State Decode(string file)
    {
        var data=ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser);
        try
        {
            var snapshot=JsonSerializer.Deserialize<State>(data);
            if(snapshot is not {Version:1} || snapshot.Checkpoint==Guid.Empty)
                throw new InvalidDataException();
            return snapshot;
        }
        finally { CryptographicOperations.ZeroMemory(data); }
    }

    void Index()
    {
        choices=state.Changes.GroupBy(x=>x.Movement).ToDictionary(x=>x.Key,x=>x.Last().Choice);
        items=state.Files.SelectMany(x=>x.Items).ToDictionary(x=>x.Key);
        linked=items.Values.GroupBy(x=>x.Movement).Where(x=>x.Count()>1).Select(x=>x.Key).ToHashSet();
        possible.Clear();
        HashSet<(ReviewSource,string)> prior=[];
        foreach(var file in state.Files)
        {
            foreach(var row in file.Items)
                if(prior.Contains((file.Source,row.Fingerprint))) possible.Add(row.Key);
            foreach(var row in file.Items) prior.Add((file.Source,row.Fingerprint));
        }
    }

    internal Guid Checkpoint=>state.Checkpoint;
    Guid Generation=>state.Generation??Checkpoint;
    internal bool Follows(Guid checkpoint)=>checkpoint==Guid.Empty || checkpoint==Checkpoint
        || state.Ledger?.Checkpoint==checkpoint || state.Ledger?.Previous==checkpoint;

    public bool IsPosted(string digest)=>state.Ledger?.Posted.Contains(digest)==true;
    public void EnsureCurrent() { using var guard=LockCurrent(); }
    public void RefreshLedgerProtection() { using var guard=LockCurrent(refreshLedgerProtection:true); }

    IDisposable LockFile()=>new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None);

    internal IDisposable LockCurrent(bool refreshLedgerProtection=false)
    {
        var guard=LockFile();
        try
        {
            var current=Read();
            if(refreshLedgerProtection && current.Checkpoint==Checkpoint) state=current;
            if((current.Generation??current.Checkpoint)!=Generation)
                throw new IOException("Reopen to load newer decisions.");
            return guard;
        }
        catch { guard.Dispose(); throw; }
    }

    void Commit(State next)
    {
        using var guard=LockCurrent();
        next=next with {Revision=checked(state.Revision+1),Checkpoint=Guid.NewGuid()};
        Write(next);
    }

    // Called while both the review lock and a validated ledger transaction are held.
    // Persist protection before committing the evidence so a crash cannot expose it to edits.
    internal void ProtectPosting(string digest,Guid previous)
    {
        if(IsPosted(digest) && state.Ledger?.Checkpoint==Checkpoint) return;
        HashSet<string> posted=[..state.Ledger?.Posted??[],digest];
        Write(state with {Ledger=new(Checkpoint,previous,posted)});
    }

    internal static ReviewJournal RestorePosted(string directory,long revision,Guid checkpoint,
        List<ReviewedFile> files,List<Decision> choices)
    {
        var journal=new ReviewJournal(directory);
        using var guard=journal.LockCurrent();
        journal.ReconcilePosted(revision,checkpoint,files,choices);
        return journal;
    }

    public static void RequireLedgerCheck(string directory)
    {
        if(!File.Exists(Path.Combine(directory,"review.v1"))) return;
        ReviewJournal journal;
        try { journal=new(directory); }
        catch(Exception error) when(error is CryptographicException or InvalidDataException or JsonException)
        {
            // An unreadable checkpoint already blocks review. RecoverPrevious also sets this flag.
            return;
        }
        using var guard=journal.LockCurrent();
        if(journal.HasLedgerProtection) journal.Write(journal.state with {NeedsLedgerCheck=true});
    }

    void ReconcilePosted(long revision,Guid checkpoint,List<ReviewedFile> files,List<Decision> postedChoices)
    {
        var posted=files.Select(file=>file.Digest).ToHashSet();
        var incompatible=files.Where(file=>
        {
            var local=Find(file.Digest);
            return local is null || local.Source!=file.Source || local.Items.Length!=file.Items.Length ||
                file.Items.Any(item=>items.GetValueOrDefault(item.Key)!=item);
        }).ToArray();
        bool follows=Follows(checkpoint) && Revision>=revision &&
            (checkpoint==Guid.Empty || !state.NeedsLedgerCheck || Checkpoint==checkpoint);
        if(follows && incompatible.Length==0)
        {
            if(!HasLedgerProtection || state.Ledger?.Posted.SetEquals(posted)!=true || !FollowsLedger(checkpoint))
                Write(state with {Ledger=new(checkpoint,Guid.Empty,posted),NeedsLedgerCheck=false});
            return;
        }

        var postedMovements=files.SelectMany(file=>file.Items).Select(item=>item.Movement).ToHashSet();
        var displacedMovements=incompatible.Select(file=>Find(file.Digest)).OfType<ReviewedFile>()
            .SelectMany(file=>file.Items).Select(item=>item.Movement)
            .Where(movement=>!postedMovements.Contains(movement)).ToHashSet();
        // A draft linked to a displaced identity needs another explicit overlap review.
        var draftMovements=displacedMovements.ToDictionary(movement=>movement,_=>Guid.NewGuid());
        var drafts=state.Files.Where(file=>!posted.Contains(file.Digest)).Select(file=>file with
        {
            Items=file.Items.Select(item=>draftMovements.TryGetValue(item.Movement,out var replacement)
                ? item with {Movement=replacement} : item).ToArray()
        });
        var draftChoices=state.Changes.Where(choice=>!postedMovements.Contains(choice.Movement)
            && !displacedMovements.Contains(choice.Movement));
        if(Checkpoint!=Guid.Empty)
        {
            File.Copy(path,path+"."+Guid.NewGuid().ToString("N")+".displaced");
            ReconciledDifferentCheckpoint=true;
        }
        var draftEdits=state.Edits.Where(edit=>!posted.Contains(edit.Digest));
        Write(new(1,checked(Math.Max(Revision,revision)+1),[..files,..drafts],
            [..postedChoices,..draftChoices],Guid.NewGuid(),[..draftEdits],Ledger:new(checkpoint,Guid.Empty,posted)));
    }

    bool FollowsLedger(Guid checkpoint)=>state.Ledger?.Checkpoint==checkpoint ||
        state.Ledger?.Previous==checkpoint;

    void Write(State next)
    {
        next=next with {Generation=Guid.NewGuid(),
            Checkpoint=next.Checkpoint==Guid.Empty?Guid.NewGuid():next.Checkpoint};
        Persist(path,next,path+".previous");
        state=next;
        Index();
    }

    static void Persist(string path,State next,string previous)
    {
        byte[] data=JsonSerializer.SerializeToUtf8Bytes(next);
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            var encrypted=ProtectedData.Protect(data,null,DataProtectionScope.CurrentUser);
            using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                output.Write(encrypted);
                output.Flush(true);
            }
            if(File.Exists(path)) File.Replace(temp,path,previous);
            else File.Move(temp,path);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(data);
            if(File.Exists(temp)) File.Delete(temp);
        }
    }

    static bool Valid(string digest)=>digest.Length==64 && digest.All(char.IsAsciiHexDigit);

    public ReviewedFile? Find(string digest)=>state.Files.Find(x=>x.Digest==digest);

    public void ValidateMapping(string digest,IEnumerable<(int Sheet,int Row,string Fingerprint)> rows)
    {
        var file=Find(digest);
        if(file==null) return;
        HashSet<ReviewKey> supplied=[];
        foreach(var row in rows)
        {
            ReviewKey key=new(digest,row.Sheet,row.Row);
            if(!supplied.Add(key) || !items.TryGetValue(key,out var saved) || saved.Fingerprint!=row.Fingerprint)
                throw new InvalidOperationException("Statement mapping changed.");
        }
        if(supplied.Count!=file.Items.Length)
            throw new InvalidOperationException("Statement mapping changed.");
    }

    // Only restore an unreadable or missing checkpoint. Never silently revert a
    // healthy session or overwrite a damaged copy needed for recovery.
    public static void RecoverPrevious(string directory)
    {
        var file=Path.Combine(directory,"review.v1");
        using var guard=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None);
        var backup=Decode(file+".previous");
        if(File.Exists(file))
        {
            try
            {
                Decode(file);
                throw new InvalidOperationException("Current checkpoint is readable.");
            }
            catch(Exception error) when(error is CryptographicException or InvalidDataException or JsonException) { }
        }
        Persist(file,backup with {Generation=Guid.NewGuid(),NeedsLedgerCheck=true},
            file+"."+Guid.NewGuid().ToString("N")+".damaged");
    }

    public void Register(string digest,ReviewSource source,DateOnly? start,DateOnly? end,
        IEnumerable<(int Sheet,int Row,string Fingerprint)> rows)
    {
        if(!Valid(digest) || source.Number<1 || (start==null)!=(end==null) || start>end)
            throw new ArgumentException("Check the source and period.");
        var prior=Find(digest);
        if(prior!=null && prior.Source!=source && IsPosted(digest))
            throw new InvalidOperationException("The posted statement source is fixed.");
        if(prior!=null && prior.Source!=source && (prior.Source.Bank!=source.Bank || !CanChangeSource(digest)))
            throw new InvalidOperationException("Unlink overlapping purchases before changing source.");
        var mapped=rows.Select(r=>
        {
            if(r.Sheet<1 || r.Row<1 || !Valid(r.Fingerprint)) throw new ArgumentException();
            ReviewKey key=new(digest,r.Sheet,r.Row);
            if(items.TryGetValue(key,out var item) && item.Fingerprint==r.Fingerprint) return item;
            if(prior!=null) throw new InvalidOperationException("Statement mapping changed.");
            return new ReviewItem(key,r.Fingerprint,Guid.NewGuid());
        }).ToArray();
        if(mapped.Length==0 || mapped.Select(i=>i.Key).Distinct().Count()!=mapped.Length ||
            (prior!=null && mapped.Length!=prior.Items.Length)) throw new ArgumentException();
        if(prior!=null && prior.Source==source && prior.Start==start && prior.End==end) return;
        List<ReviewedFile> files=[..state.Files];
        ReviewedFile updated=new(digest,source,start,end,mapped);
        if(prior==null) files.Add(updated);
        else files[files.IndexOf(prior)]=updated;
        Commit(state with {Files=files,Edits=[..state.Edits,
            new(DateTimeOffset.UtcNow,digest,source,start,end)]});
    }

    public IReadOnlyList<Period> Gaps(ReviewSource source,Period target) =>
        target.Missing(state.Files.Where(x=>x.Source==source && x.Start.HasValue && x.End.HasValue)
            .Select(x=>new Period(x.Start!.Value,x.End!.Value)));

    public ReviewChoice Choice(ReviewKey key)=>choices.GetValueOrDefault(items[key].Movement);

    public void Decide(IEnumerable<ReviewKey> keys,ReviewChoice choice)
    {
        if(!Enum.IsDefined(choice)) throw new ArgumentException();
        var additions=keys.Select(k=>items[k].Movement).Distinct()
            .Where(id=>choices.GetValueOrDefault(id)!=choice)
            .Select(id=>new Decision(id,choice,DateTimeOffset.UtcNow)).ToArray();
        if(additions.Length>0) Commit(state with {Changes=[..state.Changes,..additions]});
    }

    public IEnumerable<Match> Matches(ReviewKey key)
    {
        var current=items[key];
        var file=Find(key.Digest)!;
        var used=file.Items.Select(x=>x.Movement).ToHashSet();
        return state.Files.TakeWhile(x=>x.Digest!=key.Digest)
            .Select((f,i)=>(File:f,Number:i+1))
            .Where(x=>x.File.Source==file.Source)
            .SelectMany(x=>x.File.Items.Where(i=>i.Fingerprint==current.Fingerprint && !used.Contains(i.Movement))
                .Select(i=>new Match(i.Key,x.Number,i.Movement,Choice(i.Key))))
            .DistinctBy(x=>x.Movement);
    }

    public bool Linked(ReviewKey key) => linked.Contains(items[key].Movement);
    public bool CanChangeSource(string digest) => !IsPosted(digest) &&
        (Find(digest)?.Items.All(i=>!linked.Contains(i.Movement))??true);
    public bool CanUnlink(ReviewKey key) => !IsPosted(key.Digest) && Linked(key) &&
        state.Files.TakeWhile(f=>f.Digest!=key.Digest)
        .Any(f=>f.Items.Any(i=>i.Movement==items[key].Movement));
    public bool Possible(ReviewKey key) => !IsPosted(key.Digest) && possible.Contains(key) && !Linked(key);

    public void Link(ReviewKey key,Guid? target)
    {
        if(IsPosted(key.Digest)) throw new InvalidOperationException("The posted statement links are fixed.");
        var current=items[key];
        if(target!=null && (Linked(key) || Choice(key)!=ReviewChoice.Pending ||
            !Matches(key).Any(x=>x.Movement==target))) throw new InvalidOperationException("Check the match.");
        if(target==null && !CanUnlink(key)) throw new InvalidOperationException();
        var file=Find(key.Digest)!;
        var edited=current with { Movement=target??Guid.NewGuid() };
        var changed=file with { Items=file.Items.Select(x=>x.Key==key?edited:x).ToArray() };
        Commit(state with {Files=state.Files.Select(x=>x==file?changed:x).ToList(),
            Edits=[..state.Edits,new(DateTimeOffset.UtcNow,key.Digest,file.Source,file.Start,file.End,
                key,current.Movement,edited.Movement)]});
    }
}
