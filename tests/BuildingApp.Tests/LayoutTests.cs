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

    [Fact]
    public async Task The_tabs_follow_the_view()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Both);

        var manager = await TestApp.Read(await client.GetAsync("/account"));
        var resident = await TestApp.Read(await client.GetAsync("/account?view=resident"));

        foreach (var tab in new[] { "نمای کلی", "هزینه‌ها", "پرداخت‌ها", "واحدها", "تنظیمات", "رفتن به نمای واحد من" })
        {
            Assert.Contains(tab, manager);
        }

        foreach (var tab in new[] { "خانه", "حساب من", "ساختمان", "رفتن به نمای مدیر" })
        {
            Assert.Contains(tab, resident);
        }

        Assert.DoesNotContain("تنظیمات", resident);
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
