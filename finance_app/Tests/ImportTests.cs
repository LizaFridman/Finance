using Xunit;
using Household.Imports;
using Household.Storage;
using System.Text;
using System.Security.Cryptography;
using System.IO.Compression;

public class ImportTests
{
    [Fact]
    public void ExcelEpochsAndInvalidDates()
    {
        Assert.Equal(new DateOnly(1904,1,1), Statements.SpreadsheetDate("0",true));
        Assert.Equal(new DateOnly(1900,3,1), Statements.SpreadsheetDate("61",false));
        Assert.Throws<InvalidDataException>(()=>Statements.SpreadsheetDate("60",false));
        Assert.Throws<InvalidDataException>(()=>Statements.SpreadsheetDate("31/02/2026",false));
        Assert.Equal("שלום עולם",Statements.Clean("\u202bשלום\u202c\u00a0עולם"));
    }

    [Fact]
    public void HebrewBankExportWithDirectionMarks()
    {
        var data="""
            <table><tr><th>תאריך</th><th>תאריך ערך</th><th>תיאור</th><th>אסמכתא</th>
            <th>בחובה</th><th>בזכות</th><th>היתרה בש"ח</th><th>תאור מורחב</th><th>הערה</th></tr>
            <tr><td>08/01/2026</td><td>09/01/2026</td><td>חנות&nbsp;Test</td><td></td>
            <td>&#8207;1,234.50 ₪</td><td></td><td>120</td><td></td><td></td></tr></table>
            """;
        var row=Assert.Single(Statements.Read(new MemoryStream(Encoding.UTF8.GetBytes(data))));
        Assert.Equal("חנות Test",row.Description);
        Assert.Equal(-123450,row.SignedAgorot);
        Assert.Equal(new DateOnly(2026,1,8),row.Date);
        Assert.Equal(-1250,Statements.Money("\u200f12.50-\u200e"));
        Assert.Throws<InvalidDataException>(()=>Statements.Money("1,23"));
        Assert.Throws<InvalidDataException>(()=>Statements.Money("1₪23"));
        var next=data.Replace("</table>","<tr><td>07/01/2026</td><td>07/01/2026</td><td>הכנסה</td><td></td><td></td><td>1</td><td>1354.50</td><td></td><td></td></tr></table>");
        Assert.Equal(100, Statements.Read(new MemoryStream(Encoding.UTF8.GetBytes(next)))[1].SignedAgorot);
        Assert.Throws<InvalidDataException>(()=>Statements.Read(new MemoryStream(Encoding.UTF8.GetBytes(next.Replace("1354.50","1300")))));
    }

    [Theory]
    [InlineData("script")]
    [InlineData("iframe")]
    [InlineData("object")]
    public void RejectActiveBankFilesBeforePreview(string tag)
    {
        var bytes = Encoding.UTF8.GetBytes(InboxTests.Valid + $"<{tag}></{tag}>");
        Assert.Throws<InvalidDataException>(() => Statements.Read(new MemoryStream(bytes)));
    }

    [Theory]
    [InlineData("35.01₪",false,"relationship")]
    [InlineData("35.01₪",false,"double value")]
    [InlineData("35.01₪",false,"duplicate cell")]
    [InlineData("35.01₪",false,"boolean")]
    [InlineData("35.01₪",false,"bad string")]
    [InlineData("35.01₪",false,"sheet alias")]
    [InlineData("35.01₪",true)]
    [InlineData("35.02₪",false)]
    [InlineData("",false)]
    [InlineData("35.01₪",false,"formula")]
    [InlineData("35.01₪",false,"wrong layout")]
    [InlineData("35.01₪",false,"misplaced cell")]
    [InlineData("35.01₪",false,"external")]
    public void HebrewCardSheetsPreserveDatesAndIgnoreSensitiveColumn(string total,bool valid,string variant="")
    {
        using var stream=new MemoryStream();
        using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,true))
        {
            void Add(string path,string content)
            {
                using var writer=new StreamWriter(zip.CreateEntry(path).Open());
                writer.Write(content);
            }
            const string ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            if(variant=="external") Add("xl/externalLinks/externalLink1.xml","<link/>");
            if(variant=="relationship") Add("_rels/.rels","<Relationships><Relationship TargetMode='External'/></Relationships>");
            Add("xl/workbook.xml",$"<workbook xmlns='{ns}'><sheets><sheet/><sheet/></sheets></workbook>");
            Add("xl/sharedStrings.xml",$"<sst xmlns='{ns}'><si><t>מכולת ABC</t></si></sst>");
            for(int i=1;i<=2;i++)
                Add($"xl/worksheets/sheet{(variant=="sheet alias" && i==2?"01":i.ToString())}.xml",$"""
                    <worksheet xmlns="{ns}"><sheetData>
                    <row r="4"><c r="A4"><v>תאריך עסקה</v></c><c r="B4"><v>שם בית העסק</v></c>
                    <c r="F4"><v>סכום חיוב</v></c><c r="G4"><v>מטבע חיוב</v></c><c r="J4"><v>תאריך חיוב</v></c></row>
                    <row r="5"><c r="A5"><v>08-01-2026</v></c><c r="B5" t="s"><v>0</v></c>
                    <c r="D5"><v>excluded</v></c><c r="F5"><v>35.01</v></c>
                    <c r="G5" t="inlineStr"><is><t>₪</t></is></c><c r="J5"><v>15-01-2026</v></c></row>
                    <row r="7"><c r="A7"><v>{total}</v></c></row>
                    </sheetData></worksheet>
                    """.Replace("<v>35.01</v>",variant=="formula"?"<f>1+1</f><v>35.01</v>":"<v>35.01</v>")
                       .Replace("תאריך עסקה",variant=="wrong layout"?"לא ידוע":"תאריך עסקה")
                       .Replace("F5",variant=="misplaced cell"?"F7":"F5")
                       .Replace("<v>0</v>",variant=="bad string"?"<v>1</v>":"<v>0</v>")
                       .Replace("<v>35.01</v>",variant switch
                       {
                           "double value"=>"<v>35.01</v><v>1</v>",
                           "duplicate cell"=>"<v>35.01</v></c><c r='F5'><v>1</v>",
                           _=>"<v>35.01</v>"
                       }).Replace("r=\"F5\"",variant=="boolean"?"r='F5' t='b'":"r='F5'"));
        }
        if(!valid)
        {
            Assert.Throws<InvalidDataException>(()=>Statements.Read(stream));
            return;
        }
        var rows=Statements.Read(stream);
        Assert.Equal(2,rows.Count);
        Assert.Equal("מכולת ABC",rows[1].Description);
        Assert.Equal(-3501,rows[0].SignedAgorot);
        Assert.Equal(new DateOnly(2026,1,15),rows[0].DebitDate);
    }

    [Fact]
    public void ProtectedCheckpointSurvivesRestartAndRejectsWrongKey()
    {
        var dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        var db=Path.Combine(dir,"practice.db");
        const string value="חשמל  •  Household";
        using(var store=Vault.Rehearsal(dir)) store.Save("resume",value);
        Assert.False(File.ReadAllBytes(db).AsSpan().IndexOf(Encoding.UTF8.GetBytes(value))>=0);
        Assert.Throws<Microsoft.Data.Sqlite.SqliteException>(()=>new Vault(db,RandomNumberGenerator.GetBytes(32)));
        using(var store=Vault.Rehearsal(dir)) Assert.Equal(value,store.Load("resume"));
        File.Delete(db);
        File.Delete(Path.Combine(dir,"practice.key"));
        Directory.Delete(dir);
    }
}
