using System.Globalization;
using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// The colours of docs/design/issue-22/notes.md and docs/design/issue-29/notes.md.
public class ColourTests
{
    private const string DarkQuery = "@media screen and (prefers-color-scheme: dark)";

    private static readonly string Source = Path.Combine(RepositoryFolder.Root, "src", "BuildingApp");

    private static readonly string Css =
        WithoutComments(File.ReadAllText(Path.Combine(Source, "wwwroot", "app.css")));

    [Theory]
    [InlineData("bg", "#F4F6F5", "#111615")]
    [InlineData("surface", "#FFFFFF", "#1A2120")]
    [InlineData("text", "#17211F", "#E6EDEB")]
    [InlineData("muted", "#55615E", "#A7B5B1")]
    [InlineData("border", "#7F8C89", "#71817D")]
    [InlineData("divider", "#DDE3E1", "#2F3A38")]
    [InlineData("primary", "#0F6B66", "#5CC4BB")]
    [InlineData("primary-soft", "#E3F2F0", "#173532")]
    [InlineData("danger", "#B3261E", "#FF9E94")]
    [InlineData("danger-soft", "#FCEBEA", "#3B1F1D")]
    [InlineData("success", "#1B6B37", "#7FD195")]
    [InlineData("success-soft", "#E7F4EA", "#17301F")]
    [InlineData("warn", "#7A5200", "#EBC15C")]
    [InlineData("warn-soft", "#FFF3D6", "#33290F")]
    [InlineData("focus", "#1F5FD0", "#8AB4FF")]
    [InlineData("image-bg", "transparent", "#FFFFFF")]
    public void A_colour_has_the_light_and_dark_value_of_the_design(string name, string light, string dark)
    {
        Assert.Equal(light, Light()[name]);
        Assert.Equal(dark, Dark()[name]);
    }

    [Fact]
    public void Every_colour_has_a_dark_value_and_every_used_colour_is_defined()
    {
        Assert.Equal(Light().Keys.Order(), Dark().Keys.Order());

        var used = Regex.Matches(Css, @"var\(--([\w-]+)").Select(match => match.Groups[1].Value);
        Assert.Empty(used.Except(Light().Keys));
    }

    [Fact]
    public void The_dark_values_follow_the_device_on_screen_only()
    {
        // "screen" keeps printing light; one block is the only place for the dark values.
        Assert.Equal(DarkQuery, Assert.Single(Regex.Matches(Css, @"@media[^{]*")).Value.Trim());
        Assert.Contains("color-scheme: light;", LightBlock());
        Assert.Contains("color-scheme: dark;", DarkBlock());
        Assert.Contains("accent-color: var(--primary);", DarkBlock());
        Assert.DoesNotContain("accent-color", Css.Replace(DarkBlock(), ""));
    }

    [Fact]
    public async Task The_page_names_both_colour_schemes_before_the_stylesheet()
    {
        await using var app = new TestApp();

        var html = await TestApp.Read(await app.Client().GetAsync("/sign-in"));

        var meta = html.IndexOf("<meta name=\"color-scheme\" content=\"light dark\"", StringComparison.Ordinal);
        Assert.NotEqual(-1, meta);
        Assert.True(meta < html.IndexOf("rel=\"stylesheet\"", StringComparison.Ordinal));
    }

    // Text needs 4.5:1.
    [Theory]
    [InlineData("text", "surface")]
    [InlineData("text", "bg")]
    [InlineData("text", "primary-soft")]
    [InlineData("muted", "surface")]
    [InlineData("muted", "bg")]
    [InlineData("muted", "divider")]
    [InlineData("primary", "surface")]
    [InlineData("primary", "bg")]
    [InlineData("primary", "primary-soft")]
    [InlineData("surface", "primary")]
    [InlineData("danger", "surface")]
    [InlineData("danger", "bg")]
    [InlineData("danger", "danger-soft")]
    [InlineData("success", "surface")]
    [InlineData("success", "bg")]
    [InlineData("success", "success-soft")]
    [InlineData("warn", "surface")]
    [InlineData("warn", "bg")]
    [InlineData("warn", "warn-soft")]
    public void Text_has_enough_contrast(string text, string background) => AssertContrast(4.5, text, background);

    // Control edges and graphics need 3:1.
    [Theory]
    [InlineData("border", "surface")]
    [InlineData("border", "bg")]
    [InlineData("primary", "surface")]
    [InlineData("primary", "bg")]
    [InlineData("danger", "surface")]
    [InlineData("danger", "bg")]
    [InlineData("primary", "divider")]
    [InlineData("focus", "surface")]
    [InlineData("focus", "bg")]
    [InlineData("focus", "primary-soft")]
    public void An_edge_has_enough_contrast(string edge, string background) => AssertContrast(3, edge, background);

    // A screen takes its colours from the properties of app.css, so that it has a dark value.
    [Fact]
    public void No_colour_is_written_outside_the_property_blocks()
    {
        var files = Directory.EnumerateFiles(Source, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Source, file).Replace('\\', '/'))
            .Where(file => !file.StartsWith("bin/") && !file.StartsWith("obj/"))
            .Where(file => file.EndsWith(".css") || file.EndsWith(".razor"))
            .ToList();
        Assert.Contains("wwwroot/app.css", files);
        Assert.Contains("Components/App.razor", files);

        var found = files.SelectMany(file =>
        {
            var text = WithoutComments(File.ReadAllText(Path.Combine(Source, file)));
            if (file == "wwwroot/app.css")
            {
                text = Regex.Replace(text, @":root\s*\{[^}]*\}", "");
            }

            return WrittenColours(file, text).Select(colour => $"{file}: {colour}");
        });

        Assert.Empty(found);
    }

    [Theory]
    [InlineData("a.css", "p { color: #fff; }")]
    [InlineData("a.css", "p { background: rgb(0 0 0 / 50%) }")]
    [InlineData("a.css", "p { border: 1px solid white; }")]
    [InlineData("a.razor.css", ".x {\n    color: Red\n}")]
    [InlineData("a.razor", "<p style=\"color: black\">x</p>")]
    [InlineData("a.razor", "<path fill=\"white\" />")]
    [InlineData("a.razor", "<path stroke=\"#0F6B66\" />")]
    [InlineData("a.razor", "<style>p { color: navy; }</style>")]
    public void A_written_colour_is_found(string file, string text) => Assert.NotEmpty(WrittenColours(file, text));

    [Theory]
    [InlineData("a.css", "p { color: var(--text); white-space: nowrap; background: transparent; }")]
    [InlineData("a.css", ".red:hover { fill: currentColor; }")]
    [InlineData("a.razor", "<a href=\"#content\">Paid in green &#8594;</a>")]
    [InlineData("a.razor", "<path style=\"fill: var(--primary)\" stroke=\"currentColor\" />")]
    public void A_shared_colour_is_accepted(string file, string text) => Assert.Empty(WrittenColours(file, text));

    private const string Names =
        "aliceblue|antiquewhite|aqua|aquamarine|azure|beige|bisque|black|blanchedalmond|blue|blueviolet|brown|" +
        "burlywood|cadetblue|chartreuse|chocolate|coral|cornflowerblue|cornsilk|crimson|cyan|darkblue|darkcyan|" +
        "darkgoldenrod|darkgray|darkgreen|darkgrey|darkkhaki|darkmagenta|darkolivegreen|darkorange|darkorchid|" +
        "darkred|darksalmon|darkseagreen|darkslateblue|darkslategray|darkslategrey|darkturquoise|darkviolet|" +
        "deeppink|deepskyblue|dimgray|dimgrey|dodgerblue|firebrick|floralwhite|forestgreen|fuchsia|gainsboro|" +
        "ghostwhite|gold|goldenrod|gray|green|greenyellow|grey|honeydew|hotpink|indianred|indigo|ivory|khaki|" +
        "lavender|lavenderblush|lawngreen|lemonchiffon|lightblue|lightcoral|lightcyan|lightgoldenrodyellow|" +
        "lightgray|lightgreen|lightgrey|lightpink|lightsalmon|lightseagreen|lightskyblue|lightslategray|" +
        "lightslategrey|lightsteelblue|lightyellow|lime|limegreen|linen|magenta|maroon|mediumaquamarine|" +
        "mediumblue|mediumorchid|mediumpurple|mediumseagreen|mediumslateblue|mediumspringgreen|mediumturquoise|" +
        "mediumvioletred|midnightblue|mintcream|mistyrose|moccasin|navajowhite|navy|oldlace|olive|olivedrab|" +
        "orange|orangered|orchid|palegoldenrod|palegreen|paleturquoise|palevioletred|papayawhip|peachpuff|peru|" +
        "pink|plum|powderblue|purple|rebeccapurple|red|rosybrown|royalblue|saddlebrown|salmon|sandybrown|" +
        "seagreen|seashell|sienna|silver|skyblue|slateblue|slategray|slategrey|snow|springgreen|steelblue|tan|" +
        "teal|thistle|tomato|turquoise|violet|wheat|white|whitesmoke|yellow|yellowgreen";

    // Hex and colour functions anywhere; colour names only where a style is written.
    private static IEnumerable<string> WrittenColours(string file, string text)
    {
        var literals = Regex.Matches(text,
            @"(?<![&\w])#(?:[0-9a-f]{8}|[0-9a-f]{6}|[0-9a-f]{3,4})(?![\w-])|\b(?:rgba?|hsla?|hwb|lab|lch|oklab|oklch|color)\(",
            RegexOptions.IgnoreCase);

        const string declaration = @"(?<=(?:[;{]|^)\s*)[\w-]+\s*:\s*(?<value>[^;{}]+)";
        var styles = file.EndsWith(".css")
            ? Values(text, declaration)
            : Values(text, @"<style[^>]*>(?<value>.*?)</style>").SelectMany(block => Values(block, declaration))
                .Concat(Values(text, @"\sstyle\s*=\s*""(?<value>[^""]*)""")
                    .SelectMany(style => Values(style, declaration)))
                .Concat(Values(text, @"\s(?:fill|stroke|color|bgcolor|stop-color)\s*=\s*""(?<value>[^""]*)"""));

        var named = styles.SelectMany(value =>
            Regex.Matches(value, $@"(?<![\w-])(?:{Names})(?![\w-])", RegexOptions.IgnoreCase));

        return literals.Concat(named).Select(match => match.Value);
    }

    private static IEnumerable<string> Values(string text, string pattern) =>
        Regex.Matches(text, pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline)
            .Select(match => match.Groups["value"].Value);

    private static string WithoutComments(string text) =>
        Regex.Replace(text, @"/\*.*?\*/|@\*.*?\*@|<!--.*?-->", "", RegexOptions.Singleline);

    private static string LightBlock() => Regex.Match(Css, @":root\s*\{[^}]*\}").Value;

    private static string DarkBlock() =>
        Regex.Match(Css, Regex.Escape(DarkQuery) + @"\s*\{\s*:root\s*\{[^}]*\}\s*\}").Value;

    private static Dictionary<string, string> Light() => Properties(LightBlock());

    private static Dictionary<string, string> Dark() => Properties(DarkBlock());

    private static Dictionary<string, string> Properties(string block) =>
        Regex.Matches(block, @"--([\w-]+):\s*([^;]+);")
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value.Trim());

    private static void AssertContrast(double minimum, string front, string back)
    {
        foreach (var (mode, colours) in new[] { ("light", Light()), ("dark", Dark()) })
        {
            var a = Luminance(colours[front]);
            var b = Luminance(colours[back]);
            var ratio = (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);

            Assert.True(ratio >= minimum, $"{mode}: {front} on {back} is {ratio:F2}:1, needs {minimum}:1");
        }
    }

    // WCAG 2.x relative luminance of #RRGGBB.
    private static double Luminance(string hex)
    {
        double Channel(int at)
        {
            var value = int.Parse(hex.AsSpan(at, 2), NumberStyles.HexNumber) / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
    }
}
