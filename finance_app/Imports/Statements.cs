using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using HtmlAgilityPack;

namespace Household.Imports;

// For in-memory review. Never log a row or persist raw descriptions automatically.
public sealed record Entry(int Sheet, int Row, DateOnly Date, DateOnly? DebitDate,
    string Description, long SignedAgorot, string Currency, string Type)
{
    public decimal? OriginalAmount { get; init; }
    public string? OriginalCurrency { get; init; }
    public bool IsBank { get; init; }
    public override string ToString() => $"Sheet {Sheet}, row {Row}";
}

public static class Statements
{
    static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    static readonly Encoding Utf8 = new UTF8Encoding(false,true);
    public static string Clean(string text) => Regex.Replace(
        Regex.Replace(text.Normalize(), @"[\u061c\u200b-\u200f\u202a-\u202e\u2066-\u2069\ufeff]", ""),
        @"\s+", " ").Trim();

    public static long Money(string raw)
    {
        string s = Clean(raw).Replace('−','-');
        if(s.StartsWith('₪')) s=s[1..].TrimStart();
        else if(s.EndsWith('₪')) s=s[..^1].TrimEnd();
        if (s.StartsWith('(') && s.EndsWith(')')) s = "-" + s[1..^1];
        if (s.EndsWith('-')) s = "-" + s[..^1];
        if (!Regex.IsMatch(s, @"^[+-]?(?:[0-9]+|[0-9]{1,3}(?:,[0-9]{3})+)(?:\.[0-9]+)?$"))
            throw new InvalidDataException("Check amount format.");
        var amount = decimal.Parse(s, NumberStyles.Number, Invariant)*100;
        var cents = decimal.Round(amount,0);
        if (Math.Abs(amount-cents)>0.000001m) throw new InvalidDataException("Fractional agora.");
        return checked((long)cents);
    }

    static DateOnly Date(string value) => DateOnly.TryParseExact(Clean(value),
        ["d-M-yyyy","d/M/yyyy","d.M.yyyy","yyyy-MM-dd"],Invariant,DateTimeStyles.None,out var result)
        ? result : throw new InvalidDataException("Check statement dates.");

    public static DateOnly SpreadsheetDate(string value,bool from1904)
    {
        if(!int.TryParse(value,NumberStyles.None,Invariant,out int serial)) return Date(value);
        if(serial<0 || serial>2900000 || (!from1904 && serial is 0 or 60))
            throw new InvalidDataException("Unsupported Excel date.");
        if(from1904) return new DateOnly(1904,1,1).AddDays(serial);
        return new DateOnly(1899,12,31).AddDays(serial>60 ? serial-1 : serial);
    }

    public static List<Entry> Read(Stream file)
    {
        if (!file.CanSeek || file.Length is < 4 or > 16*1024*1024)
            throw new InvalidDataException("Unsupported file size.");
        file.Position=0;
        bool zip=file.ReadByte()=='P' && file.ReadByte()=='K';
        file.Position=0;
        var result=zip ? Card(file) : Bank(file);
        if (result.Count==0) throw new InvalidDataException("No supported activity.");
        return result;
    }

    static XDocument Xml(ZipArchive zip,string path)
    {
        using var stream=(zip.GetEntry(path) ?? throw new InvalidDataException("Missing workbook part.")).Open();
        using var reader=XmlReader.Create(stream,new XmlReaderSettings
        {
            DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=12000000
        });
        return XDocument.Load(reader);
    }

    static List<Entry> Card(Stream file)
    {
        using var zip=new ZipArchive(file,ZipArchiveMode.Read,true);
        if (zip.Entries.Count>400 || zip.Entries.Sum(x=>x.Length)>48000000 ||
            zip.Entries.Any(x=>x.FullName.Contains('\\') || x.FullName.Split('/').Any(p=>p is "." or "..")
                || x.FullName.EndsWith(".bin",StringComparison.OrdinalIgnoreCase)
                || x.FullName.StartsWith("xl/connections.",StringComparison.OrdinalIgnoreCase)
                || x.FullName.StartsWith("xl/queryTables/",StringComparison.OrdinalIgnoreCase)
                || x.FullName.StartsWith("xl/externalLinks/",StringComparison.OrdinalIgnoreCase)) ||
            zip.Entries.Select(x=>x.FullName).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=zip.Entries.Count)
            throw new InvalidDataException("Unsupported workbook.");
        foreach (var part in zip.Entries.Where(p=>p.FullName.EndsWith(".rels",StringComparison.OrdinalIgnoreCase)))
            if (Xml(zip,part.FullName).Descendants().Attributes().Any(a =>
                a.Name.LocalName == "TargetMode" && !a.Value.Equals("Internal", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("External workbook relationship.");
        XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        string Runs(XElement e)=>string.Concat(e.Descendants(ns+"t").Select(t=>t.Value));
        string[] strings=zip.GetEntry("xl/sharedStrings.xml")==null ? [] :
            Xml(zip,"xl/sharedStrings.xml").Descendants(ns+"si").Select(Runs).ToArray();
        var sheets=zip.Entries.Where(x=>Regex.IsMatch(x.FullName,@"^xl/worksheets/sheet\d+\.xml$")).ToArray();
        var workbook=Xml(zip,"xl/workbook.xml");
        bool from1904=(bool?)workbook.Root?.Element(ns+"workbookPr")?.Attribute("date1904")??false;
        if (workbook.Root?.Name != ns+"workbook" || workbook.Descendants(ns+"externalReference").Any()
            || sheets.Length!=workbook.Descendants(ns+"sheet").Count())
            throw new InvalidDataException("Unknown sheet layout.");
        List<Entry> entries=[];
        foreach (var part in sheets)
        {
            if (!int.TryParse(Regex.Match(part.Name,@"\d+").Value, out int sheet) || sheet < 1 ||
                part.Name != $"sheet{sheet}.xml") throw new InvalidDataException("Invalid sheet number.");
            bool header=false, totalSeen=false;
            long sum=0;
            int previousIndex=0;
            foreach (var row in Xml(zip,part.FullName).Descendants(ns+"row"))
            {
                int index=(int?)row.Attribute("r") ?? throw new InvalidDataException();
                if(index<=previousIndex) throw new InvalidDataException("Unexpected row order.");
                previousIndex=index;
                if(index<4) continue;
                var cells=new Dictionary<string,string>();
                foreach(var c in row.Elements(ns+"c"))
                {
                    string col=Regex.Match((string?)c.Attribute("r")??"", "^[A-Z]+").Value;
                    if(col.Length==0 || (string?)c.Attribute("r")!=col+index.ToString(Invariant))
                        throw new InvalidDataException("Unexpected cell reference.");
                    if (col is not ("A" or "B" or "E" or "F" or "G" or "H" or "I" or "J")) continue;
                    if(c.Element(ns+"f")!=null || (string?)c.Attribute("t")=="e")
                        throw new InvalidDataException("Formula or error requires review.");
                    if (cells.ContainsKey(col) || c.Elements(ns+"v").Skip(1).Any() ||
                        c.Elements(ns+"is").Skip(1).Any() || (c.Element(ns+"is") != null &&
                        ((string?)c.Attribute("t") != "inlineStr" || c.Element(ns+"v") != null)))
                        throw new InvalidDataException("Ambiguous workbook cell.");
                    string v=c.Element(ns+"v")?.Value??"";
                    cells.Add(col,Clean((string?)c.Attribute("t") switch
                    {
                        "s" when int.TryParse(v,NumberStyles.None,Invariant,out int pos) && pos<strings.Length=>strings[pos],
                        "inlineStr" when c.Element(ns+"v")==null=>Runs(c),
                        null or "n" or "str" or "d"=>v,
                        _=>throw new InvalidDataException("Unsupported workbook cell.")
                    }));
                }
                string At(string k)=>cells.GetValueOrDefault(k,"");
                if(index==4)
                {
                    header=At("A")=="תאריך עסקה" && At("B")=="שם בית העסק" &&
                        At("F")=="סכום חיוב" && At("G")=="מטבע חיוב" && At("J")=="תאריך חיוב";
                    if(!header) throw new InvalidDataException("Unknown card layout.");
                    continue;
                }
                if(!header) throw new InvalidDataException("Missing card header.");
                if(At("F")=="" && At("B")=="" && At("J")=="")
                {
                    if (At("A").EndsWith('₪'))
                    {
                        if (totalSeen || Money(At("A"))!=sum)
                            throw new InvalidDataException("Check worksheet total.");
                        totalSeen=true;
                        continue;
                    }
                    if (!Regex.IsMatch(At("A"),@"^\d") && At("H")=="" && At("G")=="") continue;
                }
                if(totalSeen) throw new InvalidDataException("Unexpected data after total.");
                if(At("B")=="" || At("G") is not ("₪" or "ILS" or "ש\"ח" or "ש״ח"))
                    throw new InvalidDataException("Check merchant or settlement currency.");
                long billed=Money(At("F"));
                sum=checked(sum+billed);
                entries.Add(new(sheet,index,SpreadsheetDate(At("A"),from1904),
                    SpreadsheetDate(At("J"),from1904),At("B"),checked(-billed),"ILS",At("E"))
                {
                    OriginalAmount=At("H")=="" ? null : decimal.Parse(At("H"),NumberStyles.Number,Invariant),
                    OriginalCurrency=At("I")=="" ? null : At("I")
                });
            }
            if(!header) throw new InvalidDataException("No card header.");
            if(!totalSeen) throw new InvalidDataException("Missing card total.");
        }
        return entries;
    }

    static List<Entry> Bank(Stream file)
    {
        if(file.Length>4000000) throw new InvalidDataException("HTML file too large.");
        using var reader=new StreamReader(file,Utf8,false,4096,true);
        var doc=new HtmlDocument { OptionMaxNestedChildNodes=100 };
        doc.LoadHtml(reader.ReadToEnd());
        if (doc.DocumentNode.SelectSingleNode("//script|//object|//embed|//iframe|//input") != null)
            throw new InvalidDataException("Unsupported active HTML content.");
        List<Entry> entries=[];
        bool found=false;
        long? previousBalance=null;
        long previousMovement=0;
        bool forward=true,reverse=true;
        int row=0;
        foreach(var tr in doc.DocumentNode.Descendants("tr"))
        {
            row++;
            var c=tr.ChildNodes.Where(n=>n.Name is "td" or "th")
                .Select(n=>Clean(HtmlEntity.DeEntitize(n.InnerText))).ToArray();
            if(c.Length>=6 && c[0]=="תאריך" && c[1]=="תאריך ערך" && c[2]=="תיאור" &&
                c[4]=="בחובה" && c[5]=="בזכות" && c.Length==9 && c[6].StartsWith("היתרה בש"))
            {
                found=true;
                continue;
            }
            if(!found || c.All(string.IsNullOrEmpty)) continue;
            if(c.Length!=9 || c[2]=="") throw new InvalidDataException("Unexpected bank row.");
            long debit=c[4]==""?0:Money(c[4]),credit=c[5]==""?0:Money(c[5]);
            if((debit==0)==(credit==0)) throw new InvalidDataException("Ambiguous debit or credit.");
            var movement=credit!=0?Math.Abs(credit):-Math.Abs(debit);
            var balance=Money(c[6]);
            if(previousBalance is long last)
            {
                forward &= checked(last+movement)==balance;
                reverse &= checked(balance+previousMovement)==last;
                if(!forward && !reverse) throw new InvalidDataException("Check bank running balances.");
            }
            previousBalance=balance;
            previousMovement=movement;
            entries.Add(new(1,row,Date(c[0]),Date(c[1]),c[2],movement,"ILS","Bank"){ IsBank=true });
        }
        return entries;
    }
}
