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
        Assert.Contains("min-height: 2.75rem;", link);
        Assert.Contains("min-width: 2.75rem;", link);
    }

    // A long title, also a name without spaces, breaks and so fits at 320 and 360px.
    [Fact]
    public void A_long_title_can_break_anywhere()
    {
        Assert.Contains("overflow-wrap: anywhere;", Rule("body"));
    }

    private static string Rule(string selector)
    {
        var rule = Regex.Match(Css, $@"(?m)^[ \t]*{Regex.Escape(selector)} \{{([^}}]*)\}}");
        Assert.True(rule.Success, $"app.css has no rule for {selector}");
        return rule.Groups[1].Value;
    }
}
