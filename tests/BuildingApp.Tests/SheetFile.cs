using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Validation;

namespace BuildingApp.Tests;

/// <summary>An Excel file read back by a library that the application does not use.</summary>
internal sealed class SheetFile
{
    private readonly List<List<CellFormat>> formats = [];
    private readonly Stylesheet styles;

    public SheetFile(byte[] content)
    {
        using var stream = new MemoryStream(content);
        using var document = SpreadsheetDocument.Open(stream, isEditable: false);
        Assert.Empty(new OpenXmlValidator(FileFormatVersions.Microsoft365).Validate(document)
            .Select(error => $"{error.Part?.Uri} {error.Path?.XPath}: {error.Description}"));

        var book = document.WorkbookPart!;
        Name = Assert.Single(book.Workbook!.Descendants<Sheet>()).Name!;
        Sheet = Assert.Single(book.WorksheetParts).Worksheet!;
        styles = book.WorkbookStylesPart!.Stylesheet!;
        var texts = book.SharedStringTablePart!.SharedStringTable!.Elements<SharedStringItem>().ToList();
        foreach (var row in Sheet.Descendants<Row>())
        {
            var cells = row.Elements<Cell>().ToList();
            Assert.Equal((uint)Rows.Count + 1, row.RowIndex!.Value);
            Rows.Add([.. cells.Select(cell => cell.DataType?.Value == CellValues.SharedString
                ? Decoded(texts[int.Parse(cell.CellValue!.Text, CultureInfo.InvariantCulture)].Text!.Text)
                : cell.CellValue is { } value ? (object)decimal.Parse(value.Text, CultureInfo.InvariantCulture)
                : null)]);
            formats.Add([.. cells.Select(cell =>
                styles.CellFormats!.Elements<CellFormat>().ElementAt((int)cell.StyleIndex!.Value))]);
        }
    }

    public string Name { get; }

    public Worksheet Sheet { get; }

    /// <summary>A text, a number or null for each cell.</summary>
    public List<List<object?>> Rows { get; } = [];

    /// <summary>The rows with something in them, without the empty cells at their end.</summary>
    public List<object?[]> Filled =>
        [.. Rows.Select(row => row.Take(row.FindLastIndex(cell => cell is not null) + 1).ToArray()).Where(row => row.Length > 0)];

    public List<double> Widths => [.. Sheet.Descendants<Column>().Select(column => column.Width!.Value)];

    /// <summary>The rows below the row that starts with this text, up to the next empty row.</summary>
    public List<List<object?>> Part(string heading) =>
        [.. Rows.SkipWhile(row => row is not [string text, ..] || text != heading).Skip(1).TakeWhile(row => row.Count > 0)];

    public CellFormat Format(int row, int column) => formats[row][column];

    public string NumberFormat(int row, int column) => styles.NumberingFormats!.Elements<NumberingFormat>()
        .SingleOrDefault(format => format.NumberFormatId! == Format(row, column).NumberFormatId!)?.FormatCode?.Value ?? "";

    public string Colour(int row, int column) =>
        styles.Fonts!.Elements<Font>().ElementAt((int)Format(row, column).FontId!.Value).Color!.Rgb!.Value![2..];

    /// <summary>Every part of the file as it is in the archive.</summary>
    public static Dictionary<string, string> Parts(byte[] content)
    {
        using var zip = new ZipArchive(new MemoryStream(content));
        return zip.Entries.ToDictionary(entry => entry.FullName, entry =>
        {
            using var reader = new StreamReader(entry.Open());
            return reader.ReadToEnd();
        });
    }

    // Excel reads _x000D_ in a text as the character with this number.
    private static string Decoded(string text) => Regex.Replace(text, "_x([0-9A-Fa-f]{4})_",
        match => ((char)int.Parse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToString());
}
