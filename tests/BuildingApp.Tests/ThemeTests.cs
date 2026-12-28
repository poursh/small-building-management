using System.Net;
using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// The light and dark switch of docs/design/issue-33/notes.md.
public class ThemeTests
{
    private const string DeviceAsksDark = "screen and (prefers-color-scheme: dark)";
    private const string Changed = "/account?changed=appearance";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("system")]
    [InlineData("Dark")]
    [InlineData("LIGHT")]
    [InlineData("light dark")]
    [InlineData("\"><script>")]
    public async Task With_no_known_choice_the_page_follows_the_device(string? cookie)
    {
        await using var app = new TestApp();

        var html = await Get(app.Client(), "/sign-in", cookie);

        AssertFollowsTheDevice(html);
        Assert.DoesNotContain("<script>\"", html);
    }

    [Fact]
    public async Task The_light_choice_names_only_light_and_links_no_dark_values()
    {
        await using var app = new TestApp();

        var html = await Get(app.Client(), "/sign-in", "light");

        AssertLight(html);
    }

    [Fact]
    public async Task The_dark_choice_links_the_dark_values_for_every_screen_but_not_for_print()
    {
        await using var app = new TestApp();

        var html = await Get(app.Client(), "/sign-in", "dark");

        AssertDark(html);
    }

    [Fact]
    public async Task The_linked_dark_values_are_served_to_a_visitor()
    {
        await using var app = new TestApp();
        var client = app.Client();

        var link = DarkLink(await Get(client, "/sign-in", "dark"));
        var response = await client.GetAsync("/" + Regex.Match(link, "href=\"([^\"]+)\"").Groups[1].Value);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/css", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("color-scheme: dark;", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(TestApp.Both, "/")]
    [InlineData(TestApp.Both, "/my-account")]
    [InlineData(TestApp.Both, "/building")]
    [InlineData(TestApp.Both, "/account")]
    [InlineData(TestApp.Both, "/account/password")]
    [InlineData(TestApp.Both, "/manager")]
    [InlineData(TestApp.Both, "/manager/expenses")]
    [InlineData(TestApp.Both, "/manager/payments")]
    [InlineData(TestApp.Both, "/manager/units")]
    [InlineData(TestApp.Both, "/manager/units/new")]
    [InlineData(TestApp.Both, "/manager/units/1")]
    [InlineData(TestApp.Both, "/manager/settings")]
    [InlineData(TestApp.Both, "/manager/settings/categories")]
    [InlineData(TestApp.Both, "/manager/settings/categories/1")]
    [InlineData(TestApp.Both, "/not-found")]
    [InlineData(TestApp.Both, "/Error")]
    [InlineData(TestApp.Both, "/no-such-page")]
    [InlineData(TestApp.Resident, "/manager")]
    public async Task The_choice_applies_to_every_screen(string visitor, string address)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(visitor);
        await UnitScreenTests.Seed(app, ("1", 1m));
        await Choose(client, "dark");

        AssertDark(await TestApp.Read(await client.GetAsync(address)));
    }

    [Fact]
    public async Task The_page_of_a_refused_form_uses_the_choice()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        await Choose(client, "dark");

        var response = await PostWithoutToken(client, "light");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertDark(await TestApp.Read(response));
    }

    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task A_choice_is_kept_in_a_cookie_for_400_days(string choice)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var response = await Choose(client, choice);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(Changed, TestApp.PathOf(response.Headers.Location));
        var cookie = ThemeCookie(response);
        Assert.StartsWith($"theme={choice};", cookie);
        var flags = cookie.Split("; ").Skip(1).Select(flag => flag.ToLowerInvariant()).ToList();
        Assert.Equal(["httponly", "max-age=34560000", "path=/", "samesite=lax"], flags.Order());
    }

    [Fact]
    public async Task Over_HTTPS_the_cookie_is_secure()
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");
        var client = app.Client("https://localhost");
        await TestApp.SignIn(client, TestApp.Resident, TestApp.Password);

        var response = await Choose(client, "dark");

        Assert.Contains("; secure", ThemeCookie(response));
    }

    [Theory]
    [InlineData("system")]
    [InlineData("blue")]
    [InlineData("")]
    public async Task Any_other_choice_removes_the_cookie(string choice)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        await Choose(client, "dark");

        var response = await Choose(client, choice);

        Assert.StartsWith("theme=; expires=Thu, 01 Jan 1970", ThemeCookie(response));
        AssertFollowsTheDevice(await TestApp.Read(await client.GetAsync("/account")));
    }

    [Fact]
    public async Task The_choice_stays_after_sign_out_and_sign_in()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        await Choose(client, "dark");

        var signOut = await TestApp.Submit(client, "/account", new());

        Assert.Equal("/sign-in", TestApp.PathOf(signOut.Headers.Location));
        AssertDark(await TestApp.Read(await client.GetAsync("/sign-in")));
        await TestApp.SignIn(client, TestApp.Resident, TestApp.Password);
        AssertDark(await TestApp.Read(await client.GetAsync("/")));
    }

    [Theory]
    [InlineData(TestApp.Both, "/account?view=resident", "/account?view=resident&changed=appearance")]
    [InlineData(TestApp.Both, "/account?view=resident&changed=appearance", "/account?view=resident&changed=appearance")]
    [InlineData(TestApp.Both, "/account", Changed)]
    [InlineData(TestApp.Resident, "/account?view=//elsewhere.example&changed=//elsewhere.example", Changed)]
    [InlineData(TestApp.Resident, "/account?returnUrl=https://elsewhere.example", Changed)]
    public async Task The_way_back_is_the_account_menu_of_the_same_view(string visitor, string from, string to)
    {
        await using var app = new TestApp();

        var response = await Choose(await app.SignedIn(visitor), "dark", from);

        Assert.Equal(to, TestApp.PathOf(response.Headers.Location));
    }

    [Fact]
    public async Task A_choice_without_the_antiforgery_token_changes_nothing()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var response = await PostWithoutToken(client, "dark");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("درخواست انجام نشد", await TestApp.Read(response));
        Assert.DoesNotContain(SetCookies(response), cookie => cookie.StartsWith("theme="));
    }

    [Fact]
    public async Task A_choice_sent_after_signing_out_changes_nothing()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        var menu = await client.GetStringAsync("/account");
        await TestApp.Submit(client, "/account", new());

        var response = await TestApp.Post(client, "/account", AppearanceForm(menu), Fields("dark"));

        Assert.StartsWith("/sign-in", TestApp.PathOf(response.Headers.Location));
        Assert.DoesNotContain(SetCookies(response), cookie => cookie.StartsWith("theme="));
    }

    [Theory]
    [InlineData("")]
    [InlineData(TestApp.Resident)]
    [InlineData(TestApp.Manager)]
    [InlineData(TestApp.Both)]
    public async Task The_page_after_a_choice_is_reached_like_the_account_menu(string visitor)
    {
        await using var app = new TestApp();
        var client = visitor == "" ? app.Client() : await app.SignedIn(visitor);

        var response = await client.GetAsync(Changed);

        if (visitor == "")
        {
            Assert.StartsWith("/sign-in", TestApp.PathOf(response.Headers.Location));
        }
        else
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Theory]
    [InlineData(null, "system")]
    [InlineData("light", "light")]
    [InlineData("dark", "dark")]
    public async Task The_menu_marks_the_active_choice_by_word_sign_and_state(string? choice, string active)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        if (choice is not null)
        {
            await Choose(client, choice);
        }

        var html = await TestApp.Read(await client.GetAsync("/account"));

        Assert.Contains("<fieldset aria-describedby=\"theme-help\">", html);
        Assert.Contains("<legend>ظاهر برنامه</legend>", html);
        Assert.Contains("<p id=\"theme-help\" class=\"field-help\">این انتخاب فقط روی همین دستگاه ذخیره می‌شود.</p>", html);
        var options = new[] { ("system", "مثل گوشی"), ("light", "روشن"), ("dark", "تیره") };
        Assert.Equal(
            options.Select(option => option.Item1 == active
                ? $"{option.Item1} true <span aria-hidden=\"true\">✓ </span>{option.Item2}"
                : $"{option.Item1} false {option.Item2}"),
            Options(html).Select(button => $"{button.Value} {button.Pressed} {button.Content}"));
        Assert.DoesNotMatch("data-enhance(?!-nav)", html); // No enhanced form; the skip link has data-enhance-nav.
        Assert.DoesNotContain(" autofocus", html); // The attribute, not the router's selector.
    }

    [Fact]
    public async Task After_a_choice_the_focus_goes_to_the_chosen_option()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        await Choose(client, "light");

        var html = await TestApp.Read(await client.GetAsync(Changed));

        Assert.Equal(["light"], Options(html).Where(button => button.Focused).Select(button => button.Value));
        Assert.Single(Regex.Matches(html, " autofocus"));
        // With a tabindex of its own, the router, which gives -1 to what it focuses, leaves every
        // option in the Tab order.
        Assert.Equal(3, Regex.Matches(html, "<button type=\"submit\" name=\"theme\"[^>]*tabindex=\"0\"").Count);
    }

    private static IEnumerable<(string Value, string Pressed, string Content, bool Focused)> Options(string html) =>
        Regex.Matches(html, "<button type=\"submit\" name=\"theme\"([^>]*)>(.*?)</button>", RegexOptions.Singleline)
            .Select(button =>
            {
                var attributes = button.Groups[1].Value;
                return (
                    Regex.Match(attributes, "value=\"([^\"]*)\"").Groups[1].Value,
                    Regex.Match(attributes, "aria-pressed=\"([^\"]*)\"").Groups[1].Value,
                    button.Groups[2].Value.Trim(),
                    attributes.Contains("autofocus"));
            });

    private static Dictionary<string, string> Fields(string choice) =>
        new() { ["_handler"] = "appearance", ["theme"] = choice };

    private static async Task<HttpResponseMessage> Choose(
        HttpClient client, string choice, string address = "/account") =>
        await TestApp.Post(client, address, AppearanceForm(await client.GetStringAsync(address)), Fields(choice));

    /// <summary>The account menu has two forms; only the hidden fields of this one are sent.</summary>
    private static string AppearanceForm(string page) =>
        Assert.Single(Regex.Matches(page, "<form[^>]*>.*?</form>", RegexOptions.Singleline),
            form => form.Value.Contains("name=\"theme\"")).Value;

    private static Task<HttpResponseMessage> PostWithoutToken(HttpClient client, string choice) =>
        client.PostAsync("/account", new FormUrlEncodedContent(Fields(choice)));

    private static async Task<string> Get(HttpClient client, string address, string? cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", $"theme={cookie}");
        }

        return await TestApp.Read(await client.SendAsync(request));
    }

    private static IEnumerable<string> SetCookies(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [];

    private static string ThemeCookie(HttpResponseMessage response) =>
        Assert.Single(SetCookies(response), cookie => cookie.StartsWith("theme="));

    private static string Scheme(string html) =>
        Regex.Match(html, "<meta name=\"color-scheme\" content=\"([^\"]*)\"").Groups[1].Value;

    /// <summary>The link to the dark values, which comes after the one to app.css.</summary>
    private static string DarkLink(string html)
    {
        var link = Assert.Single(Regex.Matches(html, "<link[^>]*href=\"dark[\\w.]*\\.css\"[^>]*>")).Value;
        var app = Regex.Match(html, "<link[^>]*href=\"app[\\w.]*\\.css\"");
        Assert.True(app.Success);
        Assert.True(app.Index < html.IndexOf(link, StringComparison.Ordinal));
        return link;
    }

    private static void AssertFollowsTheDevice(string html)
    {
        Assert.Equal("light dark", Scheme(html));
        Assert.Contains($"media=\"{DeviceAsksDark}\"", DarkLink(html));
    }

    private static void AssertLight(string html)
    {
        Assert.Equal("light", Scheme(html));
        Assert.DoesNotMatch("href=\"dark[\\w.]*\\.css\"", html);
    }

    private static void AssertDark(string html)
    {
        Assert.Equal("dark", Scheme(html));
        Assert.Contains("media=\"screen\"", DarkLink(html));
    }
}
