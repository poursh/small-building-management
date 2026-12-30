using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// Large amounts at large text: docs/design/issue-71/notes.md, the recommended option. The widths
// themselves were checked in a browser; these tests keep the rules that give them.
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
        Assert.Contains("font-size: min(var(--text-amount-size), 9.5vw);", Declarations(selector));
    }

    [Theory]
    [InlineData(".card.balance .whole")]
    [InlineData(".card.fund .total .whole")]
    [InlineData(".card.fund .facts dd .whole")]
    [InlineData(".month-total .facts .whole")]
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
    [InlineData(".month-total .facts dd:has(> .whole)")]
    [InlineData(".card.fund .facts dd:has(> .whole)")]
    public void A_sum_moves_below_its_label_before_it_parts_from_its_word(string selector)
    {
        Assert.Contains("flex-basis: auto;", Declarations(selector));
    }

    [Fact]
    public void The_sum_in_a_heading_moves_to_the_next_line_before_it_parts_from_its_word()
    {
        Assert.Contains("display: inline-block;", Declarations(".overview h2.section .whole"));
    }

    // Everything the block declares for one selector, alone or in a list.
    private static string Declarations(string selector)
    {
        var code = Regex.Replace(Block, @"/\*.*?\*/", "", RegexOptions.Singleline);
        var found = Regex.Matches(code, @"([^{}]+)\{([^{}]*)\}")
            .Where(rule => rule.Groups[1].Value.Split(',').Any(part => part.Trim() == selector))
            .Select(rule => rule.Groups[2].Value)
            .ToList();
        Assert.True(found.Count > 0, $"app.css has no rule for {selector} among those for large amounts");
        return string.Concat(found);
    }
}
