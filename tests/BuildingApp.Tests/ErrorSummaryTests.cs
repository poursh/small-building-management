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
}
