using System.Globalization;
using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// The colours of docs/superpowers/specs/2026-12-30-astryx-look-design.md. The light values are in
// app.css; the dark ones in dark.css, which the page links as docs/design/issue-33/notes.md says.
public class ColourTests
{
    private static readonly string Source = Path.Combine(RepositoryFolder.Root, "src", "BuildingApp");

    private static readonly string Css = Stylesheet("app.css");

    private static readonly string DarkCss = Stylesheet("dark.css");

    [Theory]
    [InlineData("color-background-body", "#F1F4F7", "#111112")]
    [InlineData("color-background-card", "#FFFFFF", "#1F1F22")]
    [InlineData("color-text-primary", "#0A1317", "#DFE2E5")]
    [InlineData("color-text-secondary", "#445564", "#B0B5BB")]
    [InlineData("color-border", "#DAE1E8", "#343437")]
    [InlineData("color-border-control", "#878D95", "#6F747C")]
    [InlineData("color-neutral", "#D9E1E7", "#3A3B3C")]
    [InlineData("color-accent", "#0064E0", "#0171E3")]
    [InlineData("color-on-accent", "#FFFFFF", "#FFFFFF")]
    [InlineData("color-text-accent", "#0064E0", "#3E9EFB")]
    [InlineData("color-accent-muted", "#E0F0FF", "#173758")]
    [InlineData("color-on-accent-muted", "#0064E0", "#6CB6FF")]
    [InlineData("color-text-error", "#C40F2C", "#FFB2B8")]
    [InlineData("color-error-muted", "#F9D1D8", "#54252D")]
    [InlineData("color-on-error-muted", "#7B0210", "#FFB2B8")]
    [InlineData("color-text-success", "#0B7421", "#A5F690")]
    [InlineData("color-success-muted", "#CEEBD2", "#1A3D21")]
    [InlineData("color-on-success-muted", "#09441F", "#A5F690")]
    [InlineData("color-text-warning", "#753F07", "#FBCE03")]
    [InlineData("color-warning-muted", "#F9EDCC", "#4F401A")]
    [InlineData("color-on-warning-muted", "#753F07", "#FBCE03")]
    [InlineData("focus-outline-color", "#0064E0", "#3E9EFB")]
    [InlineData("color-accent-hover", "#0057C4", "#0064E0")]
    [InlineData("image-bg", "transparent", "#FFFFFF")]
    public void A_colour_has_the_light_and_dark_value_of_the_design(string name, string light, string dark)
    {
        Assert.Equal(light, Light()[name]);
        Assert.Equal(dark, Dark()[name]);
    }

    [Theory]
    [InlineData("spacing-1", "0.25rem")]
    [InlineData("spacing-2", "0.5rem")]
    [InlineData("spacing-3", "0.75rem")]
    [InlineData("spacing-4", "1rem")]
    [InlineData("spacing-6", "1.5rem")]
    [InlineData("spacing-8", "2rem")]
    [InlineData("radius-inner", "4px")]
    [InlineData("radius-element", "8px")]
    [InlineData("radius-container", "12px")]
    [InlineData("radius-full", "9999px")]
    [InlineData("size-element", "3rem")]
    [InlineData("size-touch", "2.75rem")]
    [InlineData("text-heading-1-size", "1.25rem")]
    [InlineData("text-heading-2-size", "1.0625rem")]
    [InlineData("text-body-size", "0.875rem")]
    [InlineData("text-label-size", "0.875rem")]
    [InlineData("text-supporting-size", "0.75rem")]
    [InlineData("text-amount-size", "1.5rem")]
    public void Every_size_token_has_the_value_of_the_design(string name, string value)
    {
        Assert.Equal(value, Sizes()[name]);
    }

    [Fact]
    public void Every_colour_has_a_dark_value_and_every_used_colour_is_defined()
    {
        Assert.Equal(Light().Keys.Order(), Dark().Keys.Order());

        var used = Regex.Matches(Css + DarkCss, @"var\(--([\w-]+)").Select(match => match.Groups[1].Value);
        Assert.Empty(used.Except(Light().Keys).Except(Sizes().Keys));
    }

    [Fact]
    public void The_dark_values_are_written_in_one_place()
    {
        // dark.css is one block and nothing else; app.css has nothing of the dark mode. Whether the
        // block applies is the page's choice of link, always for "screen", so that printing stays light.
        Assert.Equal(DarkBlock(), DarkCss.Trim());
        Assert.DoesNotContain("prefers-color-scheme", Css);
        Assert.DoesNotContain("color-scheme: dark", Css);
        Assert.Contains("color-scheme: light;", LightBlock());
        Assert.Contains("color-scheme: dark;", DarkBlock());
        Assert.Contains("accent-color: var(--color-text-accent);", DarkBlock());
        // A control may take a property as its accent; the light block sets none for the whole page.
        Assert.DoesNotContain("accent-color", LightBlock());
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
    [InlineData("color-text-primary", "color-background-body")]
    [InlineData("color-text-primary", "color-background-card")]
    [InlineData("color-text-secondary", "color-background-body")]
    [InlineData("color-text-secondary", "color-background-card")]
    [InlineData("color-text-accent", "color-background-body")]
    [InlineData("color-text-accent", "color-background-card")]
    [InlineData("color-text-error", "color-background-body")]
    [InlineData("color-text-error", "color-background-card")]
    [InlineData("color-text-success", "color-background-body")]
    [InlineData("color-text-success", "color-background-card")]
    [InlineData("color-text-warning", "color-background-body")]
    [InlineData("color-text-warning", "color-background-card")]
    [InlineData("color-text-primary", "color-neutral")]
    [InlineData("color-text-secondary", "color-neutral")]
    [InlineData("color-text-primary", "color-accent-muted")]
    [InlineData("color-on-accent", "color-accent")]
    [InlineData("color-on-accent", "color-accent-hover")]
    [InlineData("color-on-accent-muted", "color-accent-muted")]
    [InlineData("color-on-error-muted", "color-error-muted")]
    [InlineData("color-on-success-muted", "color-success-muted")]
    [InlineData("color-on-warning-muted", "color-warning-muted")]
    public void Text_has_enough_contrast(string text, string background) => AssertContrast(4.5, text, background);

    // Control edges and graphics need 3:1.
    [Theory]
    [InlineData("color-border-control", "color-background-body")]
    [InlineData("color-border-control", "color-background-card")]
    [InlineData("color-accent", "color-background-body")]
    [InlineData("color-accent", "color-background-card")]
    [InlineData("color-accent-hover", "color-background-body")]
    [InlineData("color-accent-hover", "color-background-card")]
    [InlineData("focus-outline-color", "color-background-body")]
    [InlineData("focus-outline-color", "color-background-card")]
    [InlineData("color-text-error", "color-background-body")]
    [InlineData("color-text-error", "color-background-card")]
    [InlineData("focus-outline-color", "color-accent-muted")]
    [InlineData("focus-outline-color", "color-neutral")]
    [InlineData("color-text-accent", "color-neutral")]
    public void An_edge_has_enough_contrast(string edge, string background) => AssertContrast(3, edge, background);

    // The disabled button of docs/design/issue-73 is secondary text on grey; fading it would lose contrast.
    [Fact]
    public void A_disabled_button_has_the_approved_colours_and_is_not_faded()
    {
        var rule = Assert.Single(Regex.Matches(Css, @"\.button:disabled\s*\{[^}]*\}")).Value;

        Assert.Contains("background: var(--color-neutral);", rule);
        Assert.Contains("color: var(--color-text-secondary);", rule);
        Assert.DoesNotContain("opacity", rule);
    }

    // A screen takes its colours from the properties of app.css, so that it has a dark value.
    [Fact]
    public void No_colour_is_written_outside_the_property_blocks()
    {
        var files = Directory.EnumerateFiles(Source, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Source, file).Replace('\\', '/'))
            .Where(file => !file.StartsWith("bin/") && !file.StartsWith("obj/"))
            .Where(file => Scanned.Contains(Path.GetExtension(file)))
            .ToList();
        Assert.Contains("wwwroot/app.css", files);
        Assert.Contains("wwwroot/dark.css", files);
        Assert.Contains("Components/App.razor", files);
        Assert.Contains("Program.cs", files);

        var found = files.SelectMany(file =>
            WrittenColours(file, File.ReadAllText(Path.Combine(Source, file)))
                .Select(colour => $"{file}: {colour}"));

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
    [InlineData("a.razor", "<p style='color: red'>x</p>")]
    [InlineData("a.razor", "<path fill='white' />")]
    [InlineData("a.razor", "<font color='red'>x</font>")]
    [InlineData("a.razor", "<p style=\"@(true ? \"color: red\" : \"\")\">x</p>")]
    [InlineData("a.razor", "<p style=\"color: @(\"red\")\">x</p>")]
    [InlineData("a.razor", "<path fill=\"@(paid ? \"green\" : \"none\")\" />")]
    [InlineData("a.razor", "@code { string Style = \"color: red\"; }")]
    [InlineData("wwwroot/app.css", ":root { --text: #000; }\n:root { color: red; }")]
    [InlineData("wwwroot/app.css", ":root { --text: #000; }\n:root { --late: #111; }")]
    [InlineData("wwwroot/app.css",
        ":root { --text: #000; }\n@media screen and (prefers-color-scheme: dark) { :root { --text: #fff; } }")]
    [InlineData("wwwroot/dark.css", ":root { --text: #fff; }\np { color: red }")]
    [InlineData("wwwroot/dark.css", ":root { --text: #fff; }\n:root { --late: #111; }")]
    [InlineData("a/dark.css", ":root { --text: #fff; }")]
    [InlineData("a.css", "p { background: Canvas; }")]
    [InlineData("a.css", "p { color: CanvasText }")]
    [InlineData("a.css", "p { border-color: ButtonBorder; }")]
    [InlineData("a.razor", "<p style=\"color: LinkText\">x</p>")]
    [InlineData("wwwroot/icon.svg", "<svg><path fill=\"#fff\" /></svg>")]
    [InlineData("wwwroot/icon.svg", "<svg><path stroke='black' /></svg>")]
    [InlineData("wwwroot/icon.svg", "<svg><style>path { fill: red }</style></svg>")]
    [InlineData("a.cs", "var style = \"color: red\";")]
    [InlineData("a.cs", "var html = \"<p style='margin: 0; background: navy'>\";")]
    [InlineData("a.cs", "const string Accent = \"#0F6B66\";")]
    [InlineData("a.razor", "<p style=\"color: hsl(@hue, 70%, 40%)\">x</p>")]
    [InlineData("a.cs", "var style = $\"background: rgb({r} {g} {b})\";")]
    [InlineData("a.css", "p { color: rgb(calc(10 * 2) 0 0) }")]
    [InlineData("a.css", "p { color: hsl(none 50% 50%) }")]
    [InlineData("a.css", "p { color: hsl(-90 50% 50%) }")]
    public void A_written_colour_is_found(string file, string text) => Assert.NotEmpty(WrittenColours(file, text));

    [Theory]
    [InlineData("a.css", "p { color: var(--text); white-space: nowrap; background: transparent; }")]
    [InlineData("a.css", ".red:hover { fill: currentColor; }")]
    [InlineData("a.razor", "<a href=\"#content\">Paid in green &#8594;</a>")]
    [InlineData("a.razor", "<path style=\"fill: var(--primary)\" stroke=\"currentColor\" />")]
    [InlineData("a.css", "p { transition: background 0.2s; grid-area: menu; background: url(\"red.png\"); }")]
    [InlineData("a.razor", "<p style=\"width: @(item.Tan)%; height: @field\">رنگ قرمز: #۱۲۳</p>")]
    [InlineData("a.razor", "<p style='color: @(\"var(--danger)\")'>x</p>")]
    [InlineData("wwwroot/icon.svg",
        "<svg fill=\"none\" stroke=\"currentColor\" color=\"inherit\"><path fill=\"transparent\" stroke=\"var(--primary)\" />" +
        "<path fill=\"url(#add)\" /><use href=\"#bad\" /></svg>")]
    [InlineData("a.cs", "#region Colours\n// see #123\nvar red = Color.Red; Paint(color: red, fill: tan);\n#endregion")]
    [InlineData("a.cs", "var message = \"The red unit: green light, بدهکار\";")]
    public void A_shared_colour_is_accepted(string file, string text) => Assert.Empty(WrittenColours(file, text));

    private static readonly string[] Scanned = [".css", ".razor", ".svg", ".cs"];

    // The CSS system colours, current and old.
    private const string SystemNames =
        "accentcolor|accentcolortext|activeborder|activecaption|activetext|appworkspace|background|buttonborder|" +
        "buttonface|buttonhighlight|buttonshadow|buttontext|canvas|canvastext|captiontext|field|fieldtext|" +
        "graytext|highlight|highlighttext|inactiveborder|inactivecaption|inactivecaptiontext|infobackground|" +
        "infotext|linktext|mark|marktext|menu|menutext|scrollbar|selecteditem|selecteditemtext|" +
        "threeddarkshadow|threedface|threedhighlight|threedlightshadow|threedshadow|visitedtext|window|" +
        "windowframe|windowtext";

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

    // A razor expression in brackets may hold quotes of the attribute's own kind.
    private const string Expression = @"@\((?>""[^""\n]*""|[^()""]|\((?<depth>)|\)(?<-depth>))*(?(depth)(?!))\)";

    private const string Quoted =
        @"(?:""(?<value>(?:" + Expression + @"|[^""])*)""|'(?<value>(?:" + Expression + @"|[^'])*)')";

    private const string Declaration =
        @"(?<=(?:[;{]|^)\s*)(?<property>-{0,2}[a-z][\w-]*)\s*:\s*(?<value>[^;{}]+)";

    // The properties that take a colour; a name elsewhere (a grid area, a transition) is not one.
    private const string ColourProperty =
        @"^(?:--[\w-]+|(?:-[a-z]+-)?(?:[a-z-]*color|[a-z-]*shadow|[a-z-]*stroke|fill|filter|" +
        @"(?:background|border|outline|column-rule|text-decoration|text-emphasis|mask)[a-z-]*))$";

    // Hex and colour functions anywhere; colour names only where a style is written. C# that names a colour
    // without a style declaration (Color.Red) is not checked: it cannot be told from ordinary code.
    private static IEnumerable<string> WrittenColours(string file, string text)
    {
        text = WithoutComments(text);
        if (file.EndsWith(".cs") || file.EndsWith(".razor"))
        {
            text = Regex.Replace(text, @"^[ \t]*//.*$", "", RegexOptions.Multiline);
        }

        if (file is "wwwroot/app.css" or "wwwroot/dark.css")
        {
            // Only the first property block of each of the two files may write colours.
            text = new Regex(RootPattern).Replace(text, "", 1);
        }

        // "#add" in a link or a reference is an id, not a colour.
        var literals = Regex.Matches(
                Regex.Replace(text, @"url\(\s*[""']?#[\w-]+[""']?\s*\)|href\s*=\s*[""']#[\w-]*[""']", ""),
                @"(?<![&\w])#(?:[0-9a-f]{8}|[0-9a-f]{6}|[0-9a-f]{3,4})(?![\w-])" +
                @"|(?<![\w.-])(?:rgba?|hsla?|hwb|lab|lch|oklab|oklch)\(\s*(?:[\d.+\-@{]|from\b|var\(|calc\(|none\b)" +
                @"|(?<![\w.-])color\(\s*(?:from\b|srgb|display-p3|rec2020|a98-rgb|prophoto-rgb|xyz)",
                RegexOptions.IgnoreCase)
            .Select(match => match.Value);

        return literals.Concat(StyleValues(file, text).SelectMany(NamedColours));
    }

    private static IEnumerable<string> StyleValues(string file, string text)
    {
        if (file.EndsWith(".css"))
        {
            return Declared(text);
        }

        var blocks = Values(text, @"<style[^>]*>(?<value>.*?)</style>").SelectMany(Declared);
        var styles = Values(text, @"(?<![\w-])style\s*=\s*" + Quoted).Select(Strings).SelectMany(Declared);
        var attributes = Values(text,
                @"(?<![\w-])(?:fill|stroke|color|bgcolor|stop-color|flood-color|lighting-color)\s*=\s*" + Quoted)
            .Select(Strings);
        var code = file.EndsWith(".svg")
            ? []
            : Values(text, @"""(?<value>(?:\\.|[^""\\\n])*)""").SelectMany(Declared);

        return blocks.Concat(styles).Concat(attributes).Concat(code);
    }

    // The values of the declarations that take a colour.
    private static IEnumerable<string> Declared(string style) =>
        Regex.Matches(style, Declaration, RegexOptions.IgnoreCase)
            .Where(match => Regex.IsMatch(match.Groups["property"].Value, ColourProperty, RegexOptions.IgnoreCase))
            .Select(match => match.Groups["value"].Value);

    // Of a razor expression only its strings are style; its names are C#.
    private static string Strings(string value)
    {
        value = Regex.Replace(value, Expression, expression =>
            string.Join(' ', Values(expression.Value, @"""(?<value>[^""\n]*)""")));

        return Regex.Replace(value, @"@[\w.]+", "");
    }

    private static IEnumerable<string> NamedColours(string value) =>
        Regex.Matches(Regex.Replace(value, @"url\([^)]*\)", ""),
                $@"(?<![\w.-])(?:{Names}|{SystemNames})(?![\w-])", RegexOptions.IgnoreCase)
            .Select(match => match.Value);

    private static IEnumerable<string> Values(string text, string pattern) =>
        Regex.Matches(text, pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline)
            .Select(match => match.Groups["value"].Value);

    private static string WithoutComments(string text) =>
        Regex.Replace(text, @"/\*.*?\*/|@\*.*?\*@|<!--.*?-->", "", RegexOptions.Singleline);

    private const string RootPattern = @":root\s*\{[^}]*\}";

    private static string LightBlock() => Regex.Match(Css, RootPattern).Value;

    private static string DarkBlock() => Regex.Match(DarkCss, RootPattern).Value;

    private static string Stylesheet(string name) =>
        WithoutComments(File.ReadAllText(Path.Combine(Source, "wwwroot", name)));

    private static Dictionary<string, string> Light() => Properties(LightBlock());

    // The sizes are the second block of app.css; they are the same in both modes.
    private static Dictionary<string, string> Sizes() =>
        Properties(Regex.Matches(Css, RootPattern).Skip(1).FirstOrDefault()?.Value ?? "");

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
