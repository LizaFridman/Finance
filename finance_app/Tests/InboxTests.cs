using Household.Imports;
using Xunit;

public sealed class InboxTests : IDisposable
{
    readonly DirectoryInfo dir=Directory.CreateTempSubdirectory("household-inbox-");
    readonly List<string> created=[];
    internal const string Valid="""
        <table><tr><th>תאריך</th><th>תאריך ערך</th><th>תיאור</th><th>אסמכתא</th>
        <th>בחובה</th><th>בזכות</th><th>היתרה בש"ח</th><th></th><th></th></tr>
        <tr><td>01/11/2026</td><td>02/11/2026</td><td>מכולת</td><td></td>
        <td>10</td><td></td><td>120</td><td></td><td></td></tr></table>
        """;

    string Write(string name,string content=Valid)
    {
        var path=Path.Combine(dir.FullName,name);
        File.WriteAllText(path,content);
        created.Add(path);
        return path;
    }

    [Fact]
    public void WaitsForStableExportsAndDoesNotReadSubfolders()
    {
        var inbox=new Inbox(dir.FullName);
        Write("~$open.xlsx");
        Write("download.xls.crdownload");
        Write("notes.txt");
        dir.CreateSubdirectory("outside");
        Write("outside/other.xls");
        var path=Write("תנועות.XLS","partial");
        Assert.Null(inbox.Poll());
        File.WriteAllText(path,Valid);
        Assert.Null(inbox.Poll());
        var stable=inbox.Poll()!;
        Assert.Equal(path,Assert.Single(stable).Path);
        inbox.Acknowledge(stable);
        Assert.Null(inbox.Poll());
        File.Delete(path);
        Assert.Null(inbox.Poll());
        Assert.Empty(inbox.Poll()!);
    }

    [Fact]
    public void OneBadFileDoesNotHideValidStatementsOrExposeParserDetails()
    {
        var bad=Write("bad.xls","private-marker");
        var good=Write("good.xls");
        var result=PreviewBatch.Read([bad,good,Write("copy.xls")]);
        Assert.Equal(3,result.Results.Count);
        Assert.DoesNotContain("private-marker",result.Results[0].Detail);
        Assert.Equal("מכולת",Assert.Single(result.Preview.Rows).Entry.Description);
        Assert.Equal(1,result.Preview.DuplicateFiles);
        Assert.Contains("unverified",result.Results[1].Detail);
        Assert.Equal(Valid,File.ReadAllText(good));
        Assert.Equal("private-marker",File.ReadAllText(bad));
    }

    [Fact]
    public void LockedFileCanBeRetried()
    {
        var path=Write("locked.xls");
        using(var handle=File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            Assert.True(PreviewBatch.Read([path]).NeedsRetry);
        Assert.Single(PreviewBatch.Read([path]).Preview.Rows);
    }

    public void Dispose()
    {
        foreach(var file in created) File.Delete(file);
        foreach(var child in dir.EnumerateDirectories()) child.Delete();
        dir.Delete();
    }
}
