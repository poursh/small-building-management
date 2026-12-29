using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// The forward arrow of the designs points left. U+2039 is mirrored in right-to-left text, where it points
// right, so it is written in one place only, which draws it left to right.
public class ForwardArrowTests
{
    public const string Arrow = "<span aria-hidden=\"true\" dir=\"ltr\">‹</span>";

    private const string Shared = "Components/Shared/ForwardArrow.razor";

    private static readonly string Source = Path.Combine(RepositoryFolder.Root, "src", "BuildingApp");

    [Fact]
    public void The_mirrored_arrow_is_written_only_in_the_shared_component()
    {
        var files = Directory.EnumerateFiles(Source, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Source, file).Replace('\\', '/'))
            .Where(file => !file.StartsWith("bin/") && !file.StartsWith("obj/"))
            .Where(file => Path.GetExtension(file) is ".razor" or ".cs" or ".css" or ".js" or ".html" or ".svg")
            .ToList();
        Assert.Contains("Components/Pages/Manager/Units.razor", files);

        var found = files.Where(file => Regex.IsMatch(
            File.ReadAllText(Path.Combine(Source, file)),
            @"‹|&lsaquo;|&#8249;|&#x2039;|\\u2039|\\2039", RegexOptions.IgnoreCase));

        Assert.Equal([Shared], found);
        Assert.Equal(Arrow, File.ReadAllLines(Path.Combine(Source, Shared))[^1].Trim());
    }
}
