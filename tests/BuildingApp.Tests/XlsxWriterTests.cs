using BuildingApp.Excel;

namespace BuildingApp.Tests;

public class XlsxWriterTests
{
    private static readonly CellStyle Plain = new();

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+98")]
    [InlineData("-5")]
    [InlineData("@SUM(A1)")]
    [InlineData("a & b < c > \"d\" 'e'")]
    [InlineData("  space around  ")]
    [InlineData("two\nlines")]
    [InlineData("🔧 ابزار")]
    [InlineData("_x000D_ _x0041_ _xyz_ _")]
    public void A_text_is_kept_as_typed(string text)
    {
        var file = Read([new(Plain, text)]);

        Assert.Equal(text, file.Rows[0][0]);
        Assert.Equal("=+-@".Contains(text[0]), file.Format(0, 0).QuotePrefix?.Value ?? false);
    }

    [Theory]
    [InlineData("a\0b\u0001c\u001Fd\uFFFEe\uFFFF", "abcde")]
    [InlineData("half \\uD83D", "half \uFFFD")] // Half a pair does not survive an attribute.
    [InlineData("a\r\nb\rc\fd", "a\nb\nc\nd")]
    public void What_a_file_cannot_hold_is_taken_out(string text, string kept)
    {
        Assert.Equal(kept, Read([new(Plain, text.Replace("\\uD83D", "\uD83D"))]).Rows[0][0]);
    }

    [Theory]
    [InlineData("\u0001=1+1", "=1+1")]
    [InlineData("\uFFFF-5", "-5")]
    public void A_text_that_looks_like_a_formula_once_it_is_cleaned_stays_a_text(string text, string kept)
    {
        var file = Read([new(Plain, text)]);

        Assert.Equal(kept, file.Rows[0][0]);
        Assert.True(file.Format(0, 0).QuotePrefix!.Value);
    }

    // The least number of lines is what the automatic height of Excel gave on a screen, so that none is lost.
    [Theory]
    [InlineData("آب", 16, 1, 1)]
    [InlineData("مشترک", 14, 1, 1)]
    [InlineData("بیمه و سرویس آسانسور", 16, 2, 2)]
    [InlineData("one\ntwo\n\nfour", 16, 4, 4)]
    [InlineData("one\r\ntwo\u2028three", 16, 3, 3)]
    [InlineData("WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW", 16, 6, 8)]
    [InlineData("سسسس سسسس سسسس سسسس سسسس سسسس سسسس سسسس سسسس سسسس", 24, 5, 6)]
    [InlineData("🔧🔧🔧🔧🔧🔧🔧🔧🔧🔧🔧🔧🔧🔧🔧🔧🔧🔧🔧🔧", 16, 4, 6)]
    [InlineData("قفلWWWpu\nmp-roomWWWMMMMHVACب", 16, 4, 4)]
    public void A_row_is_high_enough_for_every_line(string text, int width, int least, int most)
    {
        var sheet = new SheetFile(XlsxWriter.Write(new("برگه", [width], [[new(Plain with { Wrap = true }, text)], [new(Plain, text)], []])));

        var heights = sheet.Sheet.Descendants<DocumentFormat.OpenXml.Spreadsheet.Row>().Select(row => row.Height!.Value).ToList();
        Assert.InRange((heights[0] - 18) / 16.5 + 1, least - 0.01, most + 0.01);
        // A text that does not wrap has one line, and an empty row is as high.
        Assert.Equal([18d, 18d], heights[1..]);
    }

    // Excel has no higher row. The whole text is in the cell.
    [Fact]
    public void A_row_has_at_most_the_height_Excel_allows()
    {
        var text = string.Join('\n', Enumerable.Range(1, 90));
        var file = Read([new(Plain with { Wrap = true }, text)]);

        Assert.Equal(409, file.Sheet.Descendants<DocumentFormat.OpenXml.Spreadsheet.Row>().Single().Height!.Value);
        Assert.Equal(text, file.Rows[0][0]);
    }

    [Fact]
    public void Numbers_are_numbers_and_an_empty_cell_is_empty()
    {
        var file = Read(
        [
            new(Plain with { Format = "#,##0.0" }, Number: -123456.7m), new(Plain), new(Plain with { Format = "0" }, Number: 0),
        ]);

        Assert.Equal([-123456.7m, null, 0m], file.Rows[0]);
        Assert.Equal(["#,##0.0", "", "0"], Enumerable.Range(0, 3).Select(column => file.NumberFormat(0, column)));
    }

    // A building can have more categories than there are letters.
    [Fact]
    public void Columns_after_Z_have_two_letters()
    {
        var row = Enumerable.Range(1, 30).Select(number => new Cell(Plain, Number: number)).ToList();

        var cells = Read(row).Sheet.Descendants<DocumentFormat.OpenXml.Spreadsheet.Cell>()
            .Select(cell => cell.CellReference!.Value!).ToList();

        Assert.Equal(["A1", "Z1", "AA1", "AD1"], new[] { cells[0], cells[25], cells[26], cells[29] });
    }

    [Fact]
    public void A_sheet_has_fixed_columns_and_a_page_break_only_when_it_asks_for_them()
    {
        var sheet = new Sheet("برگه", [8], [[new(Plain, "a")], [new(Plain, "b")], [new(Plain, "c")]]);

        var plain = new SheetFile(XlsxWriter.Write(sheet)).Sheet;
        var broken = new SheetFile(XlsxWriter.Write(sheet with { FixedColumns = 1, NewPageAt = 2 })).Sheet;

        Assert.Empty(plain.Descendants<DocumentFormat.OpenXml.Spreadsheet.Pane>());
        Assert.Empty(plain.Descendants<DocumentFormat.OpenXml.Spreadsheet.RowBreaks>());
        Assert.Equal("B1", broken.Descendants<DocumentFormat.OpenXml.Spreadsheet.Pane>().Single().TopLeftCell!.Value);
        // After the second row.
        Assert.Equal(2u, broken.Descendants<DocumentFormat.OpenXml.Spreadsheet.Break>().Single().Id!.Value);
    }

    private static SheetFile Read(List<Cell> row) => new(XlsxWriter.Write(new("برگه", [8], [row])));
}
