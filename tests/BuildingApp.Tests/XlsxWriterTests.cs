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

    private static SheetFile Read(List<Cell> row) => new(XlsxWriter.Write(new("برگه", [8], [row])));
}
