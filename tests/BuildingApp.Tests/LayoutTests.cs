namespace BuildingApp.Tests;

public class LayoutTests
{
    [Theory]
    [InlineData(TestApp.Resident, "/")]
    [InlineData(TestApp.Resident, "/building")]
    [InlineData(TestApp.Manager, "/manager")]
    public async Task A_page_is_Persian_with_one_current_tab(string visitor, string address)
    {
        await using var app = new TestApp();

        var html = await TestApp.Read(await (await app.SignedIn(visitor)).GetAsync(address));

        Assert.Contains("<html lang=\"fa\" dir=\"rtl\">", html);
        Assert.Contains("#content\"", html);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "aria-current=\"page\""));
    }

    // Enhanced navigation only scrolls to a fragment. The browser's own navigation also moves the focus
    // there, so the skip link is left to the browser.
    [Fact]
    public async Task The_skip_link_is_left_to_the_browser()
    {
        await using var app = new TestApp();

        var html = await TestApp.Read(await (await app.SignedIn(TestApp.Manager)).GetAsync("/manager"));

        Assert.Matches("<a class=\"skip-link\" data-enhance-nav=\"false\" href=\"[^\"]*/manager#content\">", html);
    }

    [Fact]
    public async Task The_tabs_follow_the_view()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Both);

        var manager = await TestApp.Read(await client.GetAsync("/manager"));
        var resident = await TestApp.Read(await client.GetAsync("/"));

        foreach (var tab in new[] { "نمای کلی", "هزینه‌ها", "پرداخت‌ها", "واحدها", "تنظیمات" })
        {
            Assert.Contains(tab, manager);
        }

        foreach (var tab in new[] { "خانه", "حساب من", "ساختمان" })
        {
            Assert.Contains(tab, resident);
        }

        Assert.DoesNotContain("تنظیمات", resident);
    }

    [Theory]
    [InlineData("/account", "/account/password", "/", "رفتن به نمای واحد من")]
    [InlineData("/account?view=resident", "/account/password?view=resident", "/manager", "رفتن به نمای مدیر")]
    public async Task The_account_menu_is_in_the_order_and_styles_of_the_board(
        string menu, string password, string other, string label)
    {
        // A manager who holds a unit: the way to it is only offered then.
        await using var world = await SettingsWorld.Create();
        await world.Unit("1", "مدیر نمونه", TestApp.Manager);
        var client = world.App.Client();
        await TestApp.SignIn(client, TestApp.Manager, TestApp.Password);

        var html = await TestApp.Read(await client.GetAsync(menu));

        var parts = new[]
        {
            "<dl class=\"card\">",
            $"<a class=\"button primary\" href=\"{other}\">{label}</a>",
            $"<a class=\"button secondary\" href=\"{password}\">تغییر رمز عبور</a>",
            "<legend>ظاهر برنامه</legend>",
            "<button type=\"submit\" class=\"button danger\">خروج از حساب</button>",
        };
        var places = parts.Select(part => html.IndexOf(part, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, places);
        Assert.Equal(places.Order(), places);
    }

    [Theory]
    [InlineData(TestApp.Resident, "/account?view=resident")]
    [InlineData(TestApp.Resident, "/account/password?view=resident")]
    [InlineData(TestApp.Manager, "/account")]
    [InlineData(TestApp.Manager, "/account/password")]
    public async Task The_account_pages_have_a_way_back_and_no_bottom_navigation(string visitor, string address)
    {
        await using var app = new TestApp();

        var html = await TestApp.Read(await (await app.SignedIn(visitor)).GetAsync(address));

        Assert.Contains(">→ بازگشت</a>", html);
        Assert.DoesNotContain("<nav", html);
    }

    [Theory]
    [InlineData(TestApp.Resident, "ساکن")]
    [InlineData(TestApp.Manager, "مدیر")]
    public async Task The_account_menu_shows_the_phone_and_role_and_no_way_to_another_view(string visitor, string role)
    {
        await using var app = new TestApp();

        // The resident asks for no view; a manager who asks for the resident view does not get it.
        var html = await TestApp.Read(await (await app.SignedIn(visitor)).GetAsync("/account?view=resident"));

        Assert.Contains(role, html);
        Assert.Contains(Domain.Digits.ToPersian(visitor), html);
        Assert.Contains("<h1>حساب کاربری</h1>", html);
        Assert.Contains("<dt>شماره موبایل</dt>", html);
        Assert.Contains("<dt>نقش</dt>", html);
        Assert.Contains(">خروج از حساب</button>", html);
        Assert.DoesNotContain("رفتن به نمای", html);
    }
}
