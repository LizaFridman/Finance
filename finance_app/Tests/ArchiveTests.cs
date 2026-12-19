using Household.Imports;
using Household.Storage;
using System.Security.Cryptography;
using System.Text;
using Xunit;

public class ArchiveTests
{
    [Fact]
    public void ArchiveChecksEveryByteAndNeverReplacesAnExistingCopy()
    {
        var dir=Directory.CreateTempSubdirectory("household-archive");
        var path=Path.Combine(dir.FullName,"test.vault");
        var key=RandomNumberGenerator.GetBytes(32);
        var data=Encoding.UTF8.GetBytes("בדיקה בלבד");
        Archive.Seal(data,path,key);
        Assert.Throws<IOException>(()=>Archive.Seal(data,path,key));
        Assert.Equal(data,Archive.Open(path,key));
        var bytes=File.ReadAllBytes(path);
        bytes[^1]^=1;
        File.WriteAllBytes(path,bytes);
        Assert.Throws<AuthenticationTagMismatchException>(()=>Archive.Open(path,key));
        File.Delete(path);
        dir.Delete();
    }

    [Fact]
    public void PreviewSeparatesIdenticalPurchasesAndFlagsOverlappingExports()
    {
        const string header="<table><tr><th>תאריך</th><th>תאריך ערך</th><th>תיאור</th><th>אסמכתא</th><th>בחובה</th><th>בזכות</th><th>היתרה בש״ח</th><th></th><th></th></tr>";
        const string row="<tr><td>02/11/2026</td><td>02/11/2026</td><td>קפה</td><td></td><td>10</td><td></td><td>100</td><td></td><td></td></tr>";
        static MemoryStream Source(string data)=>new(Encoding.UTF8.GetBytes(data));
        var two=header+row+row.Replace(">100<",">90<")+"</table>";
        var preview=new Preview();
        preview.Add(Source(two));
        preview.Add(Source(two));
        Assert.Equal(1,preview.DuplicateFiles);
        Assert.Equal(2,preview.Rows.Count);
        Assert.All(preview.Rows,r=>Assert.False(r.PossibleOverlap));
        preview.Add(Source(header+row+"</table>"));
        Assert.True(preview.Rows[2].PossibleOverlap);
        Assert.Throws<InvalidDataException>(()=>preview.Add(Source("<table></table>")));
        Assert.Equal(2,preview.Files);
    }
}
