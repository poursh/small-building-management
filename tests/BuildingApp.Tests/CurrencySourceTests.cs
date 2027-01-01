using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// No amount is shown or read without a unit: the words of the units and the code that knows only rials
// each have one place. A page asks a Currency, which it cannot make itself.
public class CurrencySourceTests
{
    private static readonly string Source = Path.Combine(RepositoryFolder.Root, "src", "BuildingApp");

    [Fact]
    public void The_words_of_the_units_are_written_in_one_place()
    {
        Assert.Equal([Path.Combine("Domain", "Currency.cs")], Files("ریال|تومان|\\\\u0631\\\\u06cc\\\\u0627\\\\u0644|&#1585;"));
    }

    [Fact]
    public void Only_the_unit_asks_the_code_that_knows_only_rials()
    {
        Assert.Equal([Path.Combine("Domain", "Currency.cs")], Files(@"\bRials\.[A-Z]|using static .*\bRials;|= .*\bRials;"));
    }

    private static List<string> Files(string pattern) =>
    [
        .. Directory.EnumerateFiles(Source, "*", SearchOption.AllDirectories)
            .Where(file => Path.GetExtension(file) is ".cs" or ".razor" or ".js" or ".css" or ".json" or ".html" or ".svg")
            .Select(file => Path.GetRelativePath(Source, file))
            .Where(file => !Regex.IsMatch(file, @"^(bin|obj|data)[\\/]"))
            .Where(file => Regex.IsMatch(File.ReadAllText(Path.Combine(Source, file)), pattern))
            .Order(StringComparer.Ordinal),
    ];
}
