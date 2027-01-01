using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace BuildingApp.Excel;

/// <summary>
/// Writes a sheet as an .xlsx file, a zip archive of XML parts (ECMA-376), in memory only. It has no
/// formulas and no document properties, so it holds nothing but what the sheet has.
/// </summary>
public static partial class XlsxWriter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private const string Office = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string Package = "http://schemas.openxmlformats.org/package/2006/";
    private const string PartType = "application/vnd.openxmlformats-officedocument.spreadsheetml.";
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    /// <summary>A digit of the normal font in pixels.</summary>
    internal const int DigitWidth = 7;

    // The numbers below it are formats that Excel knows by itself.
    private const int FirstFormat = 164;

    public static byte[] Write(Sheet sheet)
    {
        // First, because what is taken out decides what a text begins with and how many lines it has.
        sheet = sheet with
        {
            Rows = [.. sheet.Rows.Select(row => row.Select(cell =>
                cell.Text is { } text ? cell with { Text = Clean(text) } : cell).ToList())],
        };
        var styles = new List<WrittenStyle>();
        // In a part of their own, as Excel has them: not every application reads texts written in the cells.
        var texts = new List<string>();
        var content = SheetPart(sheet, styles, texts);

        using var file = new MemoryStream();
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(zip, "[Content_Types].xml", ContentTypes());
            Add(zip, "_rels/.rels", Relations("officeDocument", "xl/workbook.xml"));
            Add(zip, "xl/workbook.xml", new(Main + "workbook",
                new XElement(Main + "sheets", new XElement(Main + "sheet",
                    new XAttribute("name", sheet.Name), new XAttribute("sheetId", 1),
                    new XAttribute(XName.Get("id", Office), "rId1")))));
            Add(zip, "xl/_rels/workbook.xml.rels", Relations(
                "worksheet", "worksheets/sheet1.xml", "styles", "styles.xml", "sharedStrings", "sharedStrings.xml"));
            Add(zip, "xl/worksheets/sheet1.xml", content);
            Add(zip, "xl/styles.xml", StylesPart(styles));
            Add(zip, "xl/sharedStrings.xml", new(Main + "sst", texts.Select(text => new XElement(Main + "si",
                new XElement(Main + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text)))));
        }

        return file.ToArray();
    }

    private static void Add(ZipArchive zip, string name, XElement root)
    {
        using var stream = zip.CreateEntry(name).Open();
        // A line break in a text stays what it is.
        using var writer = XmlWriter.Create(stream,
            new() { Encoding = new UTF8Encoding(false), NewLineHandling = NewLineHandling.None });
        root.Save(writer);
    }

    private static XElement ContentTypes()
    {
        XNamespace types = Package + "content-types";
        XElement Part(string name, string type) =>
            new(types + "Override", new XAttribute("PartName", name), new XAttribute("ContentType", PartType + type));

        return new(types + "Types",
            new XElement(types + "Default", new XAttribute("Extension", "rels"),
                new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
            Part("/xl/workbook.xml", "sheet.main+xml"),
            Part("/xl/worksheets/sheet1.xml", "worksheet+xml"),
            Part("/xl/styles.xml", "styles+xml"),
            Part("/xl/sharedStrings.xml", "sharedStrings+xml"));
    }

    /// <param name="parts">The kind and the place of each part, by turns.</param>
    private static XElement Relations(params string[] parts)
    {
        XNamespace relations = Package + "relationships";
        return new(relations + "Relationships", parts.Chunk(2).Select((part, index) => new XElement(relations + "Relationship",
            new XAttribute("Id", $"rId{index + 1}"), new XAttribute("Type", $"{Office}/{part[0]}"),
            new XAttribute("Target", part[1]))));
    }

    // The order of the elements is fixed by the format.
    private static XElement SheetPart(Sheet sheet, List<WrittenStyle> styles, List<string> texts) => new(Main + "worksheet",
        new XElement(Main + "sheetPr", new XElement(Main + "pageSetUpPr", new XAttribute("fitToPage", 1))),
        new XElement(Main + "sheetViews", new XElement(Main + "sheetView",
            new XAttribute("showGridLines", 0), new XAttribute("rightToLeft", 1), new XAttribute("workbookViewId", 0),
            sheet.FixedColumns == 0 ? null : new XElement(Main + "pane",
                new XAttribute("xSplit", sheet.FixedColumns), new XAttribute("topLeftCell", $"{Letters(sheet.FixedColumns)}1"),
                new XAttribute("activePane", "topRight"), new XAttribute("state", "frozen")))),
        new XElement(Main + "cols", sheet.Widths.Select((width, column) => new XElement(Main + "col",
            new XAttribute("min", column + 1), new XAttribute("max", column + 1),
            // Each column has 5 pixels more for its edges.
            new XAttribute("width", Math.Truncate((width * DigitWidth + 5) / (decimal)DigitWidth * 256) / 256), new XAttribute("customWidth", 1)))),
        new XElement(Main + "sheetData", sheet.Rows.Select((row, index) => new XElement(Main + "row",
            new XAttribute("r", index + 1),
            new XAttribute("ht", RowHeight.Of(row, sheet.Widths)), new XAttribute("customHeight", 1),
            row.Select((cell, column) => CellPart(cell, $"{Letters(column)}{index + 1}", styles, texts))))),
        // In inches: 10 mm, with the footer inside it.
        new XElement(Main + "pageMargins",
            new[] { "left", "right", "top", "bottom" }.Select(side => new XAttribute(side, 0.3937m)),
            new XAttribute("header", 0.15m), new XAttribute("footer", 0.15m)),
        // A4, as many pages high as it takes.
        new XElement(Main + "pageSetup", new XAttribute("paperSize", 9), new XAttribute("orientation", "landscape"),
            new XAttribute("fitToHeight", 0)),
        new XElement(Main + "headerFooter", new XElement(Main + "oddFooter", "&Lصفحه &P از &N&R&A")),
        // After the row before it, over all columns.
        sheet.NewPageAt is not { } row ? null : new XElement(Main + "rowBreaks",
            new XAttribute("count", 1), new XAttribute("manualBreakCount", 1),
            new XElement(Main + "brk", new XAttribute("id", row), new XAttribute("max", 16383), new XAttribute("man", 1))));

    private static XElement CellPart(
        Cell cell, string place, List<WrittenStyle> styles, List<string> texts)
    {
        var style = new WrittenStyle(cell.Style, Number: cell.Number is not null,
            Quoted: cell.Text is [var first, ..] && "=+-@".Contains(first));
        return new(Main + "c",
            new XAttribute("r", place), new XAttribute("s", IndexOf(styles, style) + 1),
            // Excel reads _x000D_ as the character with that number, so its first sign is written that way itself.
            cell.Text is { } text
                ? [new XAttribute("t", "s"), new XElement(Main + "v", IndexOf(texts, Escape().Replace(text, "_x005F_")))]
            : cell.Number is { } number ? [new XElement(Main + "v", number)]
            : Array.Empty<object>());
    }

    private static XElement StylesPart(List<WrittenStyle> styles)
    {
        var formats = styles.Select(style => style.Look.Format).OfType<string>().Distinct().ToList();
        // The first of each is for the cells that are not written. Its font measures the columns, and Excel
        // does not follow its alignment.
        var fonts = new List<XElement> { Font(new()) };
        // The format keeps the first two fills for itself.
        var fills = new List<XElement> { Fill("none"), Fill("gray125") };
        var edges = new List<XElement> { Edges(null) };
        var cells = styles.Select(Style).Prepend(new(Main + "xf")).ToList();

        return new(Main + "styleSheet",
            formats.Count == 0 ? null : new XElement(Main + "numFmts", formats.Select((format, index) =>
                new XElement(Main + "numFmt", new XAttribute("numFmtId", FirstFormat + index), new XAttribute("formatCode", format)))),
            new XElement(Main + "fonts", fonts),
            new XElement(Main + "fills", fills),
            new XElement(Main + "borders", edges),
            new XElement(Main + "cellStyleXfs", new XElement(Main + "xf")),
            new XElement(Main + "cellXfs", cells));

        XElement Style(WrittenStyle style) => new(Main + "xf",
            new XAttribute("numFmtId", style.Look.Format is { } format ? FirstFormat + formats.IndexOf(format) : 0),
            new XAttribute("fontId", IndexOf(fonts, Font(style.Look))),
            new XAttribute("fillId", style.Look.Fill is { } fill ? IndexOf(fills, Fill("solid", fill)) : 0),
            new XAttribute("borderId", IndexOf(edges, Edges(style.Look.Edge))),
            new XAttribute("applyNumberFormat", 1), new XAttribute("applyFont", 1), new XAttribute("applyFill", 1),
            new XAttribute("applyBorder", 1), new XAttribute("applyAlignment", 1),
            style.Quoted ? new XAttribute("quotePrefix", 1) : null,
            new XElement(Main + "alignment",
                // A number is at the right by itself. Excel turns a written side of it round in this sheet.
                style.Number ? null : new XAttribute("horizontal", "right"), new XAttribute("vertical", "center"),
                style.Look.Wrap ? new XAttribute("wrapText", 1) : null,
                new XAttribute("readingOrder", style.Look.LeftToRight ? 1 : 2)));

        static XElement Font(CellStyle look) => new(Main + "font",
            look.Bold ? new XElement(Main + "b") : null,
            new XElement(Main + "sz", new XAttribute("val", look.Size)),
            Colour("color", look.Colour),
            new XElement(Main + "name", new XAttribute("val", "Tahoma")));

        static XElement Edges(CellEdge? edge) => new(Main + "border",
            new XElement(Main + "left"), new XElement(Main + "right"),
            Edge("top", edge is { Above: true } ? edge : null), Edge("bottom", edge is { Above: false } ? edge : null));

        static XElement Fill(string pattern, string? colour = null) => new(Main + "fill",
            new XElement(Main + "patternFill", new XAttribute("patternType", pattern),
                colour is null ? null : Colour("fgColor", colour)));

        static XElement Edge(string side, CellEdge? edge) => new(Main + side,
            edge is null ? [] : [new XAttribute("style", edge.Weight), Colour("color", edge.Colour)]);

        static XElement Colour(string name, string colour) => new(Main + name, new XAttribute("rgb", $"FF{colour}"));
    }

    /// <param name="Quoted">A text that looks like a formula, and stays a text when someone edits it.</param>
    private sealed record WrittenStyle(CellStyle Look, bool Number, bool Quoted);

    private static int IndexOf<T>(List<T> known, T wanted)
    {
        var index = wanted is XElement element
            ? known.FindIndex(other => XNode.DeepEquals(other as XElement, element))
            : known.IndexOf(wanted);
        if (index < 0)
        {
            index = known.Count;
            known.Add(wanted);
        }

        return index;
    }

    // A, B, … Z, AA, AB, …
    private static string Letters(int column) =>
        (column < 26 ? "" : Letters(column / 26 - 1)) + (char)('A' + column % 26);

    /// <summary>A text as the file can hold it: without the characters that XML does not allow.</summary>
    private static string Clean(string text)
    {
        var kept = new StringBuilder(text.Length);
        // By rune, which turns half a surrogate pair into the replacement character.
        foreach (var rune in text.ReplaceLineEndings("\n").EnumerateRunes())
        {
            if (!rune.IsBmp || XmlConvert.IsXmlChar((char)rune.Value))
            {
                kept.Append(rune.ToString());
            }
        }

        return kept.ToString();
    }

    [GeneratedRegex("_(?=x[0-9A-Fa-f]{4}_)")]
    private static partial Regex Escape();
}
