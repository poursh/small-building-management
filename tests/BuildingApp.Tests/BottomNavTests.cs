using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// At large text the tabs go to a second row and no label breaks inside a word
// (docs/design/issue-69/notes.md, option A). Positions are a matter for the browser; these check what it is given.
public class BottomNavTests
{
    private static readonly string Css = File.ReadAllText(
        Path.Combine(RepositoryFolder.Root, "src", "BuildingApp", "wwwroot", "app.css"));

    [Fact]
    public void The_tabs_wrap_to_a_second_row()
    {
        Assert.Contains("flex-wrap: wrap;", Rule(".bottom-nav"));
    }

    [Fact]
    public void A_tab_is_never_narrower_than_its_label_on_one_line()
    {
        var tab = Rule(".bottom-nav a");
        // The basis follows the label size, so the number of tabs in a row follows the text size.
        Assert.Contains("flex: 1 1 4.125em;", tab);
        Assert.Contains("min-width: auto;", tab);
        Assert.Contains("white-space: nowrap;", tab);
        // Neighbouring labels stay apart.
        Assert.Contains("padding: 0 4px;", tab);
    }

    // In px: the same as before at 100% text, and two rows are no higher than the one row was at 200%.
    [Fact]
    public void The_height_of_a_tab_does_not_grow_with_the_text()
    {
        Assert.Contains("min-height: 56px;", Rule(".bottom-nav a"));
    }

    private static string Rule(string selector)
    {
        var rule = Regex.Match(Css, $@"(?m)^[ \t]*{Regex.Escape(selector)} \{{([^}}]*)\}}");
        Assert.True(rule.Success, $"app.css has no rule for {selector}");
        return rule.Groups[1].Value;
    }
}
