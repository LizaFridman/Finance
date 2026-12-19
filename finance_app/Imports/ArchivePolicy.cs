using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using HtmlAgilityPack;

namespace Household.Imports;

public static class ArchivePolicy
{
    private const int MaxFile = 16 * 1024 * 1024;
    private const int MaxWorkbookContent = 48_000_000;
    private const string Refusal = "This original cannot be archived under the local retention policy.";
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly Regex Sensitive = new(
        """
        \b(?:password|passphrase|passcode|credentials?|pin[\s_-]*code|client[\s_-]*secret|api[\s_-]*(?:key|token)|(?:access|refresh|auth|session)[\s_-]*token|private[\s_-]*key|bearer\s+[A-Za-z0-9_./+-]+|(?:national|government|citizen|passport|identity|social[\s_-]*security|tax)[\s_-]*(?:id(?:entification)?|number|no\.?))\b
        |\b(?:id[\s_-]*number|passport|ssn|israeli[\s_-]*id|identitycard)\b
        |סיסמ[הא]|קוד\s*(?:סודי|אימות|גישה|חד\s*פעמי)|מפתח\s*(?:גישה|פרטי)|תעודת\s*זהות|מספר\s*זהות|ת\s*["'״׳]\s*ז|דרכון
        |\b(?:AKIA|ASIA)[A-Z0-9]{16}\b|\bgh[pousr]_[A-Za-z0-9_]{20,}\b|\beyJ[A-Za-z0-9_-]+\.eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\b
        """,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace | RegexOptions.NonBacktracking);

    public static void Check(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length is < 4 or > MaxFile)
            throw new InvalidDataException(Refusal);

        try
        {
            if (bytes.AsSpan().StartsWith("PK\u0003\u0004"u8))
                CheckWorkbook(bytes);
            else
                CheckHtml(bytes);
        }
        catch (Exception error) when (error is XmlException or ArgumentException
            or InvalidDataException or NotSupportedException or IOException)
        {
            // Format exceptions can include XML names or document content.
            throw new InvalidDataException(Refusal);
        }
    }

    private static void Scan(string value)
    {
        string text = Statements.Clean(value.Normalize(NormalizationForm.FormKC));
        if (Sensitive.IsMatch(text))
            throw new InvalidDataException(Refusal);
    }

    private static void CheckHtml(byte[] bytes)
    {
        if (bytes.Length > 4_000_000) throw new InvalidDataException(Refusal);
        string html = Utf8.GetString(bytes);
        string start = html.TrimStart('\uFEFF', ' ', '\r', '\n', '\t');
        if ((!start.StartsWith("<html", StringComparison.OrdinalIgnoreCase)
                && !start.StartsWith("<!doctype html", StringComparison.OrdinalIgnoreCase)
                && !start.StartsWith("<table", StringComparison.OrdinalIgnoreCase))
            || html.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')))
            throw new InvalidDataException(Refusal);

        Scan(WebUtility.HtmlDecode(html));
        var document = new HtmlDocument { OptionMaxNestedChildNodes = 100 };
        document.LoadHtml(html);
        if (document.DocumentNode.SelectSingleNode("//table") is null
            || document.DocumentNode.SelectSingleNode("//script|//object|//embed|//iframe|//input") is not null)
            throw new InvalidDataException(Refusal);
        foreach (var cell in document.DocumentNode.Descendants().Where(node => node.Name is "td" or "th"))
            Scan(WebUtility.HtmlDecode(cell.InnerText));
    }

    private static void CheckWorkbook(byte[] bytes)
    {
        using var input = new MemoryStream(bytes, writable: false);
        using var zip = new ZipArchive(input, ZipArchiveMode.Read);
        if (zip.Entries.Count > 400 || zip.GetEntry("[Content_Types].xml") is null
            || zip.GetEntry("xl/workbook.xml") is null)
            throw new InvalidDataException(Refusal);

        Scan(zip.Comment ?? "");
        long total = 0;
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in zip.Entries)
        {
            string path = part.FullName;
            if (!paths.Add(path) || path.Split('/').Any(segment => segment is "" or "." or "..")
                || path.Contains('\\') || path.Contains(':') || path.StartsWith("xl/externalLinks/", StringComparison.OrdinalIgnoreCase)
                || (!path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".rels", StringComparison.OrdinalIgnoreCase))
                || part.Length < 1 || part.Length > MaxWorkbookContent - total)
                throw new InvalidDataException(Refusal);

            total += part.Length;
            Scan(path);
            Scan(part.Comment ?? "");
            using var stream = part.Open();
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxWorkbookContent
            });
            var xml = XDocument.Load(reader);
            if (xml.Root is null) throw new InvalidDataException(Refusal);
            foreach (var element in xml.Descendants())
            {
                Scan(element.Name.LocalName);
                foreach (var attribute in element.Attributes())
                {
                    Scan(attribute.Name.LocalName);
                    Scan(attribute.Value);
                    if (attribute.Name.LocalName == "TargetMode" && attribute.Value.Equals("External", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException(Refusal);
                }
                if (element.Name.LocalName is "si" or "is" or "text")
                {
                    var runs = element.Elements().SelectMany(child => child.Name.LocalName == "r"
                        ? child.Elements().Where(text => text.Name.LocalName == "t")
                        : child.Name.LocalName == "t" ? new[] { child } : Enumerable.Empty<XElement>());
                    Scan(string.Concat(runs.SelectMany(run => run.Nodes().OfType<XText>()).Select(text => text.Value)));
                }
            }
            foreach (var node in xml.DescendantNodes())
            {
                if (node is XText text) Scan(text.Value);
                if (node is XComment comment) Scan(comment.Value);
                if (node is XProcessingInstruction instruction) Scan(instruction.Data);
            }
        }
    }
}
