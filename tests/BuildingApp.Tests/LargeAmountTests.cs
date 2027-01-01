using System.Globalization;
using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// Large amounts at large text: docs/design/issue-71/notes.md, the recommended option, with the sizes of
// docs/design/issue-83/notes.md, where tomans have the widest numbers. The widths themselves were checked in a browser; these tests keep the
// rules that give them.
public class LargeAmountTests
{
    private static readonly string Css = File.ReadAllText(
        Path.Combine(RepositoryFolder.Root, "src", "BuildingApp", "wwwroot", "app.css"));

    // The block comes last, so that it wins over the rules above it.
    private static readonly string Block = Css[Math.Max(0, Css.IndexOf("/* Large amounts at large text", StringComparison.Ordinal))..];

    [Theory]
    [InlineData("main")]
    [InlineData(".card")]
    [InlineData(".list-row")]
    public void The_side_padding_does_not_grow_past_a_part_of_a_narrow_screen(string selector)
    {
        Assert.Contains("padding-inline: min(1rem, 5vw);", Declarations(selector));
    }

    [Theory]
    [InlineData(".balance .amount")]
    [InlineData(".card.fund .total")]
    public void A_large_amount_has_an_upper_size_tied_to_the_screen_width(string selector)
    {
        Assert.Contains("font-size: min(var(--text-amount-size), 8.3vw);", Declarations(selector));
    }

    // Vazirmatn at weight 600, measured: the width of each number as a multiple of the font size. The widest
    // digit is ۳ and not ۴.
    private const double Toman = 9.34;    // ۳۳٬۳۳۳٬۳۳۳٬۳۳۳٫۳
    private const double Widest = 8.91;   // ۳۳۳٬۳۳۳٬۳۳۳٬۳۳۳
    private const double Reported = 8.47; // ۵۳۳٬۳۳۱٬۳۳۳٬۳۳۳

    // At 200% text the page and the card each have a side padding of 5vw on both sides, and the card a border.
    [Theory]
    [InlineData(".balance .amount", Toman, 320)]
    [InlineData(".balance .amount", Toman, 360)]
    [InlineData(".balance .amount", Widest, 320)]
    [InlineData(".balance .amount", Widest, 360)]
    [InlineData(".balance .amount", Reported, 320)]
    [InlineData(".balance .amount", Reported, 360)]
    [InlineData(".card.fund .total", Toman, 320)]
    [InlineData(".card.fund .total", Toman, 360)]
    [InlineData(".card.fund .total", Widest, 320)]
    [InlineData(".card.fund .total", Widest, 360)]
    public void The_widest_number_fits_in_a_card_on_one_line(string selector, double number, int screen)
    {
        Assert.True(number * SizeIn(selector) * screen < 0.8 * screen - 2);
    }

    // Every other place of an amount in a card, a row or a message, which had no upper size before tomans.
    [Theory]
    [InlineData(".card dd.amount")]
    [InlineData(".card .facts dd > .whole")]
    [InlineData(".card dd:is(.owes, .credit, .settled) > .whole")]
    [InlineData(".month-total .facts dd")]
    [InlineData(".unit-balance .facts dd")]
    [InlineData(".card.uploading [data-row=\"amount\"]")]
    [InlineData(".card.shares li > span:last-child")]
    [InlineData(".list-row > .amount > strong")]
    [InlineData(".list-row > .amount > .whole")]
    [InlineData(".unit-card .pair > .whole")]
    [InlineData(".entry .pair strong.whole")]
    [InlineData(".entry .after .whole")]
    [InlineData(".alert .amount")]
    public void The_widest_number_fits_in_every_row_on_one_line(string selector)
    {
        Assert.Contains("font-size: min(1em, 8.3vw);", Declarations(selector));
        Assert.True(Toman * SizeIn(selector) * 320 < 0.8 * 320 - 2);
        Assert.True(Toman * SizeIn(selector) * 360 < 0.8 * 360 - 2);
    }

    // The upload card of a saved expense is inside the card of its bill, so padding and border count twice.
    [Theory]
    [InlineData(Toman, 320)]
    [InlineData(Toman, 360)]
    [InlineData(Widest, 320)]
    [InlineData(Widest, 360)]
    [InlineData(Reported, 320)]
    [InlineData(Reported, 360)]
    public void The_widest_number_fits_in_a_card_inside_a_card_on_one_line(double number, int screen)
    {
        const string amount = ".card.bill .card.uploading [data-row=\"amount\"]";
        Assert.Contains("font-size: min(1em, 7.1vw);", Declarations(amount));
        Assert.True(number * SizeIn(amount) * screen < 0.7 * screen - 4);
    }

    // The heading is not in a card, so it has the width of the page.
    [Theory]
    [InlineData(320)]
    [InlineData(360)]
    public void The_widest_sum_fits_in_the_heading_on_one_line(int screen)
    {
        Assert.True(Toman * SizeIn(".overview h2.section .whole") * screen < 0.9 * screen);
    }

    [Fact]
    public void A_message_gives_its_amount_more_room_on_a_narrow_screen()
    {
        var alert = Regex.Match(Css, @"(?m)^\.alert \{([^}]*)\}").Groups[1].Value;
        var sides = alert.IndexOf("padding-inline: min(var(--spacing-3), 5vw);", StringComparison.Ordinal);
        // A padding for all sides after it would take its place.
        Assert.True(sides > alert.LastIndexOf("padding:", StringComparison.Ordinal), "The side padding is missing or not the last one");
    }

    [Theory]
    [InlineData(".card.balance .whole")]
    [InlineData(".card.fund .total .whole")]
    [InlineData(".card.fund .facts dd .whole")]
    [InlineData(".month-total .facts .whole")]
    [InlineData(".card.statement .facts dd .whole")]
    [InlineData(".report .entry .detail .whole")]
    [InlineData(".entry .pair strong.whole")]
    [InlineData(".entry .after .whole")]
    [InlineData(".overview .pair .whole")]
    [InlineData(".overview .list-row .amount .whole")]
    [InlineData(".overview h2.section .whole")]
    public void The_word_after_an_amount_may_move_to_the_next_line(string selector)
    {
        Assert.Contains("white-space: normal;", Declarations(selector));
    }

    [Theory]
    [InlineData(".entry .pair > :last-child")]
    [InlineData(".unit-card .pair > :last-child")]
    public void A_wrapped_amount_stays_at_the_far_end(string selector)
    {
        var declarations = Declarations(selector);
        Assert.Contains("max-width: 100%;", declarations);
        Assert.Contains("text-align: end;", declarations);
    }

    // As on one line: a sum that does not fit beside its label moves to the next line whole, and only
    // then parts from its word. A flex basis of 0 would part them beside the label, also at 100% text.
    // Sums that could always part from their word, as on the payments list, are left as they were.
    [Theory]
    [InlineData(".card .facts dd:has(> .whole)")]
    public void A_sum_moves_below_its_label_before_it_parts_from_its_word(string selector)
    {
        Assert.Contains("flex-basis: auto;", Declarations(selector));
    }

    [Fact]
    public void The_sum_in_a_heading_moves_to_the_next_line_before_it_parts_from_its_word()
    {
        Assert.Contains("display: inline-block;", Declarations(".overview h2.section .whole"));
    }

    // The upper size of a text, as a part of the screen width.
    private static double SizeIn(string selector)
    {
        var size = Regex.Match(Declarations(selector), @"font-size: min\([^;]*, ([\d.]+)vw\);");
        Assert.True(size.Success, $"{selector} has no upper size tied to the screen width");
        return double.Parse(size.Groups[1].Value, CultureInfo.InvariantCulture) / 100;
    }

    // Everything the block declares for one selector, alone or in a list.
    private static string Declarations(string selector)
    {
        var code = Regex.Replace(Block, @"/\*.*?\*/", "", RegexOptions.Singleline);
        var found = Regex.Matches(code, @"([^{}]+)\{([^{}]*)\}")
            .Where(rule => Regex.Split(rule.Groups[1].Value, @",(?![^(]*\))").Any(part => part.Trim() == selector))
            .Select(rule => rule.Groups[2].Value)
            .ToList();
        Assert.True(found.Count > 0, $"app.css has no rule for {selector} among those for large amounts");
        return string.Concat(found);
    }
}
