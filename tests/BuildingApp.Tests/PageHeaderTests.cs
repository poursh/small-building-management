using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// The title of a page with a back link is at the far end of the row, apart from the link
// (docs/design/issue-64/notes.md, option A). Positions are a matter for the browser; these check what it is given.
public class PageHeaderTests
{
    private static readonly string Css = File.ReadAllText(
        Path.Combine(RepositoryFolder.Root, "src", "BuildingApp", "wwwroot", "app.css"));

    [Theory]
    [InlineData("/account", "حساب کاربری")]
    [InlineData("/manager/settings/payment-instructions", "روش پرداخت")]
    [InlineData("/manager/units/new", "واحد تازه")]
    public async Task A_header_with_a_back_link_says_so(string address, string title)
    {
        await using var app = new TestApp();

        var html = await TestApp.Read(await (await app.SignedIn(TestApp.Manager)).GetAsync(address));

        Assert.Matches("<header class=\"page-header has-back\">\\s*<a href=\"[^\"]*\">→ بازگشت</a>\\s*<h1>" + title + "</h1>", html);
    }

    [Theory]
    [InlineData(TestApp.Manager, "/manager")]
    [InlineData(TestApp.Resident, "/building")]
    public async Task A_header_with_the_account_link_is_as_before(string visitor, string address)
    {
        await using var app = new TestApp();

        var html = await TestApp.Read(await (await app.SignedIn(visitor)).GetAsync(address));

        Assert.Contains("<header class=\"page-header\">", html);
    }

    [Fact]
    public void The_title_after_a_back_link_is_at_the_far_end_and_apart_from_it()
    {
        var header = Rule(".page-header.has-back");
        // The link stays beside the first line of a title that wraps.
        Assert.Contains("align-items: baseline;", header);
        // 24px also at a larger text size, where a gap in rem would narrow the title.
        Assert.Contains("gap: 24px;", header);
        Assert.Contains("text-align: end;", Rule(".page-header.has-back h1"));
    }

    [Fact]
    public void The_links_of_a_header_keep_a_touch_area_of_44px()
    {
        var link = Rule(".page-header a");
        Assert.Contains("min-height: var(--size-touch);", link);
        Assert.Contains("min-width: var(--size-touch);", link);
    }

    // A long title, also a name without spaces, breaks and so fits at 320 and 360px.
    [Fact]
    public void A_long_title_can_break_anywhere()
    {
        Assert.Contains("overflow-wrap: anywhere;", Rule("body"));
    }

    // Large text (docs/design/issue-67/notes.md, option A): the header wraps, and a title is not broken
    // inside a word to make room for its neighbours.
    [Fact]
    public void A_header_wraps_instead_of_breaking_a_word_of_its_title()
    {
        var header = Rule(".page-header");
        Assert.Contains("flex-wrap: wrap;", header);
        // After the gap, which would otherwise set the space between the rows too.
        Assert.Matches(@"gap: var\(--spacing-3\);\s*row-gap: var\(--spacing-1\);", header);
        Assert.Matches(@"gap: 24px;\s*row-gap: var\(--spacing-1\);", Rule(".page-header.has-back"));

        var title = Rule(".page-header h1");
        Assert.Contains("max-width: 100%;", title);
        // Unlike "anywhere" of the body, this keeps the longest word as the narrowest width.
        Assert.Contains("overflow-wrap: break-word;", title);
    }

    [Fact]
    public void Beside_the_account_link_the_title_stays_whole_and_the_link_goes_to_the_far_end()
    {
        Assert.Contains("flex: 1 0 auto;", Rule(".page-header:not(.has-back) h1"));
        Assert.Contains("margin-inline-start: auto;", Rule(".page-header:not(.has-back) > a:last-child"));
    }

    private static string Rule(string selector)
    {
        var rule = Regex.Match(Css, $@"(?m)^[ \t]*{Regex.Escape(selector)} \{{([^}}]*)\}}");
        Assert.True(rule.Success, $"app.css has no rule for {selector}");
        return rule.Groups[1].Value;
    }
}
