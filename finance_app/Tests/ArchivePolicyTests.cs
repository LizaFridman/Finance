using System.IO.Compression;
using System.Text;
using Household.Imports;
using Xunit;

public sealed class ArchivePolicyTests
{
    [Theory]
    [InlineData("<table><tr><td>תעודת <strong>זהות</strong></td></tr></table>")]
    [InlineData("<html><head><meta name='api&#75;ey' content='synthetic'></head><table></table></html>")]
    [InlineData("<table><!-- password=synthetic --></table>")]
    public void SensitiveHtmlOutsideOrInsideRowsIsRefused(string html) =>
        Assert.Throws<InvalidDataException>(() => ArchivePolicy.Check(Encoding.UTF8.GetBytes(html)));

    [Theory]
    [InlineData("docProps/core.xml", "<properties><note>passport number</note></properties>")]
    [InlineData("xl/sharedStrings.xml", "<sst><si><r><t>pass</t></r><r><t>word</t></r></si></sst>")]
    [InlineData("xl/worksheets/sheet2.xml", "<worksheet><row><cell>תעודת זהות</cell></row></worksheet>")]
    [InlineData("xl/embeddings/file.bin", "opaque")]
    public void SensitiveOrUninspectableWorkbookPartsAreRefused(string path, string xml) =>
        Assert.Throws<InvalidDataException>(() => ArchivePolicy.Check(Workbook(path, xml)));

    [Fact]
    public void PermittedIdentifiersAndUnsupportedBinary()
    {
        ArchivePolicy.Check("<table><tr><td>Card number</td><td>0000</td></tr></table>"u8.ToArray());
        ArchivePolicy.Check(Workbook("xl/sharedStrings.xml", "<sst><si><t>Account number</t></si></sst>"));
        Assert.Throws<InvalidDataException>(() => ArchivePolicy.Check([0xd0, 0xcf, 0x11, 0xe0]));
    }

    private static byte[] Workbook(string path, string xml)
    {
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add("[Content_Types].xml", "<Types/>");
            Add("xl/workbook.xml", "<workbook/>");
            Add(path, xml);

            void Add(string name, string content)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open());
                writer.Write(content);
            }
        }
        return output.ToArray();
    }
}
