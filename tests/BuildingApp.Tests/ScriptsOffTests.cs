using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// What a page shows when the browser runs no scripts (#61). Enhanced navigation reads the next page with
// scripting off, so what a <noscript> block holds becomes real elements of the page on screen. They are not
// shown, but a style there applies, with scripts on. Such a style belongs in app.css.
public class ScriptsOffTests
{
    private static readonly string Source = Path.Combine(RepositoryFolder.Root, "src", "BuildingApp");

    [Fact]
    public void No_noscript_block_holds_a_style()
    {
        var files = Directory.EnumerateFiles(Path.Combine(Source, "Components"), "*.razor", SearchOption.AllDirectories)
            .ToList();
        Assert.Contains(files, file => file.EndsWith("BillField.razor"));

        var found = files.Where(file => Regex
            .Matches(WithoutComments(File.ReadAllText(file)), @"<noscript\b.*?</noscript>", RegexOptions.Singleline)
            .Any(block => Regex.IsMatch(block.Value, @"<(style|link)\b")));

        Assert.Empty(found);
    }

    // The bill field hides itself behind its second label, which needs scripts to show the chosen name.
    [Fact]
    public void The_bill_field_shows_itself_without_scripts()
    {
        var css = WithoutComments(File.ReadAllText(Path.Combine(Source, "wwwroot", "app.css")));

        var block = Regex.Match(css, @"@media \(scripting: none\)\s*\{(?<rules>(?:[^{}]*\{[^{}]*\})*)\s*\}");

        Assert.True(block.Success);
        var rules = block.Groups["rules"].Value;
        Assert.Matches(@"\.file-field input\s*\{[^}]*position: static;[^}]*opacity: 1;", rules);
        Assert.Matches(@"\.file-field \.file-choose\s*\{\s*display: none;", rules);
        // After the rules it takes back, which are as specific.
        Assert.True(block.Index > css.LastIndexOf(".file-field input[aria-invalid", StringComparison.Ordinal));
    }

    private static string WithoutComments(string text) =>
        Regex.Replace(text, @"/\*.*?\*/|@\*.*?\*@|<!--.*?-->", "", RegexOptions.Singleline);
}
