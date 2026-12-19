using Household.Domain;
using Household.Imports;
using Household.Storage;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

public sealed class ReviewJournalTests : IDisposable
{
    readonly DirectoryInfo directory=Directory.CreateTempSubdirectory("finance-review-");
    static readonly string First=new('A',64), Second=new('B',64), Third=new('C',64);
    static readonly ReviewSource Bank=new(true,1), Card=new(false,1);
    static readonly DateOnly Start=new(2026,11,1), End=new(2026,11,30);
    static readonly Period Month=new(Start,End);
    static readonly ReviewKey One=new(First,1,1), Two=new(First,1,2), Other=new(Second,1,1);
    static readonly (int Sheet,int Row,string Fingerprint)[] Pair=[(1,1,Third),(1,2,Third)];
    ReviewJournal Open()=>new(directory.FullName);

    [Fact]
    public void DecisionsAndPeriodsSurviveReopeningAndReordering()
    {
        var journal=Open();
        journal.Register(First,Bank,null,null,Pair);
        Assert.Equal(Month,Assert.Single(journal.Gaps(Bank,Month)));
        journal.Decide([One,Two],ReviewChoice.Personal);
        journal.Decide([One],ReviewChoice.Shared);
        journal.Register(First,Bank,Start,End,Pair);
        var revision=journal.Revision;
        var reopened=Open();
        reopened.Register(First,Bank,Start,End,Pair.Reverse());
        reopened.ValidateMapping(First,Pair.Reverse());
        Assert.Equal(revision,reopened.Revision);
        Assert.Empty(reopened.Gaps(Bank,Month));
        Assert.Equal(ReviewChoice.Shared,reopened.Choice(One));
        Assert.Equal(ReviewChoice.Personal,reopened.Choice(Two));
        reopened.Decide([Two],ReviewChoice.Pending);
        Assert.Equal(ReviewChoice.Pending,Open().Choice(Two));
        Assert.Throws<InvalidOperationException>(()=>reopened.ValidateMapping(First,[Pair[0]]));
        Assert.Throws<InvalidOperationException>(()=>reopened.ValidateMapping(First,[Pair[0],Pair[0]]));
        Assert.Throws<InvalidOperationException>(()=>reopened.Register(First,Bank,null,null,[(1,1,Second)]));
        Assert.Empty(Open().Gaps(Bank,Month));
    }

    [Fact]
    public void SourceAndCoverageCorrectionsCannotBridgeDifferentAccounts()
    {
        var journal=Open();
        var mid=Start.AddDays(11);
        journal.Register(First,Bank,Start,mid,Pair);
        journal.Register(Second,Bank,mid,End,Pair);
        journal.Register(Third,Card,mid,End,Pair);
        Assert.Empty(journal.Gaps(Bank,Month));
        Assert.Equal(new Period(Start,mid.AddDays(-1)),Assert.Single(journal.Gaps(Card,Month)));
        journal.Register(Second,new(true,2),mid,End,Pair);
        Assert.Empty(journal.Matches(Other));
        Assert.Equal(new Period(mid.AddDays(1),End),Assert.Single(Open().Gaps(Bank,Month)));
        journal.Register(First,Bank,null,null,Pair);
        Assert.Equal(Month,Assert.Single(journal.Gaps(Bank,Month)));
        Assert.Throws<ArgumentException>(()=>journal.Register(First,Bank,null,End,Pair));
        Assert.Throws<ArgumentException>(()=>journal.Register(First,Bank,End,Start,Pair));
    }

    [Fact]
    public void OverlapRequiresExplicitChoiceAndCannotConsumeOnePurchaseTwice()
    {
        var journal=Open();
        journal.Register(First,Bank,Start,End,Pair);
        journal.Decide([One],ReviewChoice.Shared);
        journal.Register(Second,Bank,Start,End,Pair);
        Assert.Equal(ReviewChoice.Pending,journal.Choice(Other));
        Assert.Equal(2,journal.Matches(Other).Count());
        var match=journal.Matches(Other).Single(x=>x.Key==One);
        journal.Link(Other,match.Movement);
        var reopened=Open();
        Assert.True(reopened.CanUnlink(Other));
        Assert.False(reopened.CanUnlink(One));
        Assert.Throws<InvalidOperationException>(()=>reopened.Link(One,null));
        Assert.Equal(ReviewChoice.Shared,reopened.Choice(Other));
        var last=new ReviewKey(Second,1,2);
        Assert.Equal(Two,Assert.Single(reopened.Matches(last)).Key);
        Assert.Throws<InvalidOperationException>(()=>reopened.Link(last,match.Movement));
        Assert.Throws<InvalidOperationException>(()=>reopened.Register(Second,new(true,2),Start,End,Pair));
        reopened.Link(Other,null);
        Assert.Equal(ReviewChoice.Pending,reopened.Choice(Other));
        Assert.Equal(ReviewChoice.Shared,reopened.Choice(One));
    }

    [Fact]
    public void ContendingWriterAndCorruptFileCannotSilentlyReplaceDecisions()
    {
        var journal=Open();
        journal.Register(First,Card,Start,End,Pair);
        var stale=Open();
        journal.Decide([One],ReviewChoice.Excluded);
        Assert.Throws<IOException>(()=>stale.Decide([Two],ReviewChoice.Personal));
        Assert.Equal(ReviewChoice.Excluded,Open().Choice(One));
        journal.Decide([Two],ReviewChoice.Shared);
        Assert.Throws<InvalidOperationException>(()=>ReviewJournal.RecoverPrevious(directory.FullName));
        string path=Path.Combine(directory.FullName,"review.v1");
        var bytes=File.ReadAllBytes(path);
        bytes[^1]^=1;
        File.WriteAllBytes(path,bytes);
        Assert.Throws<CryptographicException>(()=>Open());
        ReviewJournal.RecoverPrevious(directory.FullName);
        Assert.Equal(ReviewChoice.Excluded,Open().Choice(One));
        Assert.Equal(ReviewChoice.Pending,Open().Choice(Two));
        Assert.Single(directory.GetFiles("*.damaged"));
        Open().Decide([Two],ReviewChoice.Personal);
        // Recovery can reuse the same numeric revision. A stale open window
        // must not overwrite a different branch of the saved history.
        Assert.Throws<IOException>(()=>journal.Decide([One],ReviewChoice.Shared));
        Assert.Equal(ReviewChoice.Personal,Open().Choice(Two));
    }

    [Fact]
    public void OnlyFingerprintsAndChoicesReachProtectedStorage()
    {
        var entry=new Entry(1,1,Start,End,"בדיקה מיוחדת", -732145,"ILS","bank"){IsBank=true};
        var row=new PreviewRow(entry,1,false);
        var journal=Open();
        journal.Register(First,Bank,Start,End,[(1,1,row.Fingerprint())]);
        journal.Decide([One],ReviewChoice.Personal);
        var bytes=File.ReadAllBytes(Path.Combine(directory.FullName,"review.v1"));
        Assert.DoesNotContain(First,Encoding.UTF8.GetString(bytes));
        var clear=ProtectedData.Unprotect(bytes,null,DataProtectionScope.CurrentUser);
        using var doc=JsonDocument.Parse(clear);
        Assert.Contains(First,doc.RootElement.ToString());
        Assert.DoesNotContain("-732145",Encoding.UTF8.GetString(clear));
        Assert.DoesNotContain("Description",Encoding.UTF8.GetString(clear));
        Assert.DoesNotContain("SignedAgorot",Encoding.UTF8.GetString(clear));
        Assert.Equal(row.Fingerprint(),(row with {Batch=4}).Fingerprint());
        Assert.NotEqual(row.Fingerprint(),(row with {Entry=entry with {SignedAgorot=-1}}).Fingerprint());
    }

    public void Dispose()
    {
        foreach(var file in directory.GetFiles()) file.Delete();
        directory.Delete();
    }
}
