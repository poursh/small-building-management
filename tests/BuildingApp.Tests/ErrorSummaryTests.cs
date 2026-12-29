using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

public class ErrorSummaryTests
{
    // Enhanced navigation only scrolls to a fragment. The browser's own navigation also moves the focus
    // there, so the link in a summary is left to the browser.
    [Fact]
    public void A_link_in_an_error_summary_is_left_to_the_browser()
    {
        var links = Directory
            .GetFiles(Path.Combine(RepositoryFolder.Root, "src"), "*.razor", SearchOption.AllDirectories)
            .SelectMany(file => Regex
                .Matches(File.ReadAllText(file), "<div class=\"alert error\".*?</div>", RegexOptions.Singleline)
                .SelectMany(summary => Regex.Matches(summary.Value, "<a\\s[^>]*>"))
                .Select(link => $"{Path.GetFileName(file)}: {link.Value}"))
            .ToList();

        Assert.NotEmpty(links);
        Assert.All(links, link => Assert.Contains("data-enhance-nav=\"false\"", link));
    }

    // Back from such a link fires popstate, and enhanced navigation answers it by fetching the page again,
    // which empties a refused form. Only a browser shows that; this holds the page to what stops it: a
    // listener that keeps the event from Blazor's. On the window, listeners can run in the order they were
    // added whatever their phase, so the script has to come first.
    [Fact]
    public async Task Back_within_a_page_is_kept_from_enhanced_navigation()
    {
        await using var app = new TestApp();

        var page = await TestApp.Read(await app.Client().GetAsync("/sign-in"));
        var script = await TestApp.Read(await app.Client().GetAsync("/app.js"));

        Assert.Matches(@"<script src=""app(\.\w+)?\.js""></script>\s*<script src=""_framework/blazor\.web", page);
        Assert.Matches(@"addEventListener\('popstate',[\s\S]*?stopImmediatePropagation\(\)", script);
    }

    // Back while a bill file is sent cancels the upload, and with the event stopped nothing replaces the
    // page, so the script ends the send itself. Stopping it first matters where the browser would go on
    // (WebKit): buttons that work again must not allow a second post. A followed fragment link is not Back
    // and leaves the send alone. Only a browser shows the behaviour; this holds the script to its parts.
    [Fact]
    public async Task Back_during_a_send_stops_it_and_frees_the_form()
    {
        await using var app = new TestApp();

        var script = await TestApp.Read(await app.Client().GetAsync("/app.js"));

        var popstate = Regex.Match(script, @"addEventListener\('popstate',[\s\S]*?\n\}\);").Value;
        Assert.Contains("location.href !== followed", popstate);
        Assert.Matches(@"window\.stop\(\);\s*showAsNotSent\(\);", popstate);
    }
}
