using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.ResidentHomeTests;

namespace BuildingApp.Tests;

// "My account" of a resident: docs/design/issue-17/notes.md. All names and amounts are invented.
// The clock of these tests stands at 1405/10/06.
public class MyAccountTests
{
    private const string Page = "/my-account";
    private const string Monthly = "مانده حساب ماهانه";
    private const string Project = "مانده حساب عمرانی";
    private const string Old = "مانده حساب ماهانه قبلی";
    private const string Order = "تازه‌ترین در بالا. «مانده» وضعیت حساب پس از همان ردیف است. مبلغ‌ها به ریال است.";
    private const string NoRows = "هنوز ردیفی نیست";
    private const string NoRowsHint = "سهم‌ها و پرداخت‌های شما اینجا فهرست می‌شود.";
    private const string Failed = "حساب شما دریافت نشد. دوباره تلاش کنید.";
    private const string Opening = "مانده اول دوره";
    private const string Before = "تا پایان آبان ۱۴۰۵";

    [Fact]
    public async Task The_rows_are_newest_first_with_the_balance_after_each_and_the_opening_balance_last()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("5");
        await world.SaveBalances("",
            (await world.Holding(unit, AccountKind.Monthly), "800000", "owes"),
            (await world.Holding(unit, AccountKind.Project), "1000000", "credit"));
        var cleaning = await Category(world, "نظافت");
        var phone = await Category(world, "تلفن");
        var other = await Category(world, "سایر");
        // The payment is entered before the share of the same day, and still counts after it.
        await Pay(world, unit, "1300000", "1405/09/25", "کارت‌به‌کارت");
        await Expense(world, cleaning, "500000", "1405/09/25");
        await Expense(world, other, "70000", "1405/10/03", unit: unit, description: "عایق بام");
        await Expense(world, phone, "150000", "1405/10/05", unit: unit);
        await Expense(world, cleaning, "900000", "1405/10/05");
        await Pay(world, unit, "200000", "1405/10/06");
        await Expense(world, cleaning, "400000", "1405/10/02", kind: "project");
        var client = await Resident(world, SettingsWorld.Owner);

        var html = await Get(client, Page);

        Assert.Contains("<h1>حساب من</h1>", html);
        Assert.Contains("aria-current=\"page\">حساب من</a>", html);
        Assert.Contains("<span class=\"unit-name\">واحد ۵</span>", html);
        Assert.Equal((Monthly, "۹۲۰٬۰۰۰ ریال", "بدهکار"), Card(html));
        Assert.Contains(Order, html);
        Assert.Equal(
        [
            "پرداخت شما ۲۰۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۶ مانده ۹۲۰٬۰۰۰ بدهکار",
            "سهم نظافت ۹۰۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۵ از ۹۰۰٬۰۰۰ ریال کل هزینه مانده ۱٬۱۲۰٬۰۰۰ بدهکار",
            "سهم تلفن · فقط واحد شما ۱۵۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۵ از ۱۵۰٬۰۰۰ ریال کل هزینه مانده ۲۲۰٬۰۰۰ بدهکار",
            "سهم سایر · عایق بام · فقط واحد شما ۷۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۳ از ۷۰٬۰۰۰ ریال کل هزینه مانده ۷۰٬۰۰۰ بدهکار",
            "پرداخت شما · کارت‌به‌کارت ۱٬۳۰۰٬۰۰۰ ریال ۱۴۰۵/۰۹/۲۵ مانده ۰ تسویه",
            "سهم نظافت ۵۰۰٬۰۰۰ ریال ۱۴۰۵/۰۹/۲۵ از ۵۰۰٬۰۰۰ ریال کل هزینه مانده ۱٬۳۰۰٬۰۰۰ بدهکار",
            $"{Opening} ۸۰۰٬۰۰۰ ریال {Before} مانده ۸۰۰٬۰۰۰ بدهکار",
        ], Rows(html));

        // The same balance as on the home screen, for both accounts.
        var project = await Get(client, $"{Page}?account=project");
        Assert.Equal((Project, "۶۰۰٬۰۰۰ ریال", "بستانکار"), Card(project));
        Assert.Equal(
        [
            "سهم نظافت ۴۰۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۲ از ۴۰۰٬۰۰۰ ریال کل هزینه مانده ۶۰۰٬۰۰۰ بستانکار",
            $"{Opening} ۱٬۰۰۰٬۰۰۰ ریال {Before} مانده ۱٬۰۰۰٬۰۰۰ بستانکار",
        ], Rows(project));
        var home = await Get(client, "/");
        Assert.Contains("<p class=\"amount\">۹۲۰٬۰۰۰ ریال</p>", home);
        Assert.Contains("<p class=\"amount\">۶۰۰٬۰۰۰ ریال</p>", home);
    }

    [Fact]
    public async Task A_share_of_a_split_expense_shows_the_part_of_the_unit_and_the_total()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await world.Unit("2", SettingsWorld.NextName, SettingsWorld.Next);
        await Expense(world, await Category(world, "نظافت"), "6000000", "1405/10/05");

        var html = await Get(await Resident(world, SettingsWorld.Owner), Page);

        Assert.Equal(
            ["سهم نظافت ۳٬۰۰۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۵ از ۶٬۰۰۰٬۰۰۰ ریال کل هزینه مانده ۳٬۰۰۰٬۰۰۰ بدهکار"],
            Rows(html));
    }

    [Fact]
    public async Task Cancelled_entries_are_not_listed_and_do_not_count()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("5");
        var cleaning = await Category(world, "نظافت");
        await Expense(world, cleaning, "900000", "1405/10/01");
        await CancelExpense(world, 1);
        await Expense(world, cleaning, "200000", "1405/10/02");
        await PaymentWorld.Cancel(world, await PaymentWorld.Pay(world, unit, "55000", "1405/10/03"));

        var html = await Get(await Resident(world, SettingsWorld.Owner), Page);

        Assert.Equal((Monthly, "۲۰۰٬۰۰۰ ریال", "بدهکار"), Card(html));
        Assert.Equal(
            ["سهم نظافت ۲۰۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۲ از ۲۰۰٬۰۰۰ ریال کل هزینه مانده ۲۰۰٬۰۰۰ بدهکار"], Rows(html));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_tenant_sees_their_own_tenancy_and_the_owner_the_accounts_that_are_theirs(bool left)
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("9");
        await world.SaveBalances("", (await world.Holding(unit, AccountKind.Monthly), "300000", "owes"));
        var cleaning = await Category(world, "نظافت");
        await Expense(world, cleaning, "100000", "1405/10/01");
        // What the owner paid on the old account: all of it, or nothing.
        if (!left)
        {
            await Pay(world, unit, "400000", "1405/10/02");
        }

        await world.Change($"/manager/units/{unit}/tenant", "1405/10/03",
            SettingsWorld.TenantName, SettingsWorld.Tenant);
        await Expense(world, cleaning, "200000", "1405/10/04");
        await Expense(world, cleaning, "500000", "1405/10/05", kind: "project");
        var tenant = await Resident(world, SettingsWorld.Tenant);
        var owner = await Resident(world, SettingsWorld.Owner);

        var theirs = await Get(tenant, Page);
        var first = await Get(owner, Page);
        var old = await Get(owner, $"{Page}?account=monthly");

        Assert.Equal((Monthly, "۲۰۰٬۰۰۰ ریال", "بدهکار"), Card(theirs));
        Assert.Equal(
            ["سهم نظافت ۲۰۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۴ از ۲۰۰٬۰۰۰ ریال کل هزینه مانده ۲۰۰٬۰۰۰ بدهکار"], Rows(theirs));
        Assert.Empty(Choices(theirs));
        await NotFound(tenant, $"{Page}?account=project");

        // The owner of a rented unit starts on the project account. The old monthly one is offered
        // while it has entries, also when nothing is left on it.
        Assert.Equal((Project, "۵۰۰٬۰۰۰ ریال", "بدهکار"), Card(first));
        Assert.Equal([("monthly", "false", "ماهانه قبلی"), ("project", "true", "عمرانی")], Choices(first));
        Assert.Equal(
            left ? (Old, "۴۰۰٬۰۰۰ ریال", "بدهکار") : (Old, "۰ ریال", "تسویه"), Card(old));
        Assert.Equal(left ? 2 : 3, Rows(old).Count);
        Assert.DoesNotContain("۲۰۰٬۰۰۰ ریال کل هزینه", old);
    }

    [Fact]
    public async Task The_owner_of_a_rented_unit_without_old_entries_has_the_project_account_only()
    {
        await using var world = await SettingsWorld.Create();
        await PaymentWorld.Rented(world);
        var owner = await Resident(world, SettingsWorld.Owner);

        var html = await Get(owner, Page);

        Assert.Equal((Project, "۰ ریال", "تسویه"), Card(html));
        Assert.Empty(Choices(html));
        await NotFound(owner, $"{Page}?account=monthly");
    }

    [Fact]
    public async Task An_account_without_entries_says_so_and_the_choice_is_a_form_of_pressed_buttons()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("5");
        var nine = await world.Unit("9");
        var client = await Resident(world, SettingsWorld.Owner);

        var html = await Get(client, Page);

        Assert.Equal((Monthly, "۰ ریال", "تسویه"), Card(html));
        Assert.Contains(NoRows, html);
        Assert.Contains(NoRowsHint, html);
        Assert.DoesNotContain(Order, html);
        Assert.Equal([("monthly", "true", "ماهانه"), ("project", "false", "عمرانی")], Choices(html));
        Assert.Matches("<legend class=\"visually-hidden\">حساب</legend>", html);
        Assert.Contains("<form method=\"get\" action=\"/my-account\"", html);

        // The chosen unit stays through the choice, the tabs and the account menu.
        var chosen = await Get(client, $"{Page}?unit={nine}&account=project");
        Assert.Contains($"<input type=\"hidden\" name=\"unit\" value=\"{nine}\"", chosen);
        Assert.Contains($"<a href=\"/?unit={nine}\"", chosen);
        Assert.Contains($"<a href=\"/account?view=resident&unit={nine}\">حساب</a>", chosen);
        Assert.Contains($"href=\"/units?unit={nine}\" aria-label=\"واحد ۹، تغییر واحد\"", chosen);
    }

    [Fact]
    public async Task The_address_never_shows_another_unit_or_another_holder()
    {
        await using var world = await SettingsWorld.Create();
        var mine = await world.Unit("1");
        var other = await world.Unit("7", SettingsWorld.NextName, SettingsWorld.Next);
        await world.SaveBalances("", (await world.Holding(other, AccountKind.Monthly), "777000", "owes"));
        var client = await Resident(world, SettingsWorld.Owner);

        foreach (var address in new[]
        {
            $"{Page}?unit={other}", $"{Page}?unit={other}&account=monthly", $"{Page}?unit=999", $"{Page}?unit=abc",
            $"{Page}?unit=", $"{Page}?account=other", $"{Page}?account=", $"{Page}?unit={mine}&account=2",
        })
        {
            await NotFound(client, address);
        }

        await NotFound(await Resident(world, SettingsWorld.Next), $"{Page}?unit={mine}");
        var visitor = await world.App.Client().GetAsync($"{Page}?unit={mine}");
        Assert.StartsWith("/sign-in", TestApp.PathOf(visitor.Headers.Location));
        Assert.Equal(HttpStatusCode.Forbidden, (await world.Manager.GetAsync($"{Page}?unit={mine}")).StatusCode);
    }

    [Fact]
    public async Task A_manager_who_holds_no_unit_now_is_told_so()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("2", "مدیر نمونه", TestApp.Manager);
        await world.Change($"/manager/units/{unit}/change-owner", "1405/10/05",
            SettingsWorld.NextName, SettingsWorld.Next);
        var client = world.App.Client();
        await TestApp.SignIn(client, TestApp.Manager, TestApp.Password);

        var html = await Get(client, Page);

        Assert.Contains("<p>واحدی به نام شما ثبت نیست</p>", html);
        Assert.Contains("<p>اکنون مالک یا مستأجر هیچ واحدی نیستید.</p>", html);
        Assert.Contains("<a class=\"button primary\" href=\"/manager\">رفتن به نمای مدیر</a>", html);
        Assert.DoesNotContain("ریال", html);
        Assert.DoesNotContain(NoRows, html);
        await NotFound(client, $"{Page}?unit={unit}");
        await NotFound(client, $"{Page}?account=monthly");
    }

    [Fact]
    public async Task An_account_that_cannot_be_read_offers_to_try_again()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        var client = await Resident(world, SettingsWorld.Owner);
        await world.InDatabase(database => database.Database.ExecuteSqlRawAsync("DROP TABLE ExpenseCategories"));

        var html = await Get(client, $"{Page}?unit={unit}");

        Assert.Contains(Failed, html);
        Assert.Contains($"<a class=\"button primary\" href=\"{Page}?unit={unit}\">تلاش دوباره</a>", html);
        Assert.DoesNotContain("class=\"card balance\"", html);
    }

    // No browser here: the rule that lets the title of a row, which holds typed text, shrink below its
    // longest word, so that the word breaks. Amounts and dates stay whole.
    [Fact]
    public void A_long_unbroken_description_breaks_and_amounts_and_dates_stay_whole()
    {
        var css = File.ReadAllText(
            Path.Combine(RepositoryFolder.Root, "src", "BuildingApp", "wwwroot", "app.css"));

        Assert.Matches(@"\.entry \.pair > :first-child\s*\{\s*min-width: 0;\s*\}", css);
        Assert.Matches(@"\.list-row\.entry\s*\{[^}]*overflow-wrap: break-word;", css);
        Assert.Matches(@"\.entry \.whole, \.card\.balance \.whole\s*\{\s*white-space: nowrap;", css);
    }

    private static async Task<string> Get(HttpClient client, string address)
    {
        var response = await client.GetAsync(address);
        Assert.Equal((address, HttpStatusCode.OK), (address, response.StatusCode));
        return await TestApp.Read(response);
    }

    private static async Task Pay(
        SettingsWorld world, int unit, string amount, string date, string description = "")
    {
        var fields = PaymentWorld.Fields(unit, amount, date);
        fields["Input.Description"] = description;
        var response = await PaymentWorld.Save(world, fields);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static (string, string, string) Card(string html)
    {
        var card = Assert.Single(Regex.Matches(html,
            "(?s)<div class=\"card balance\"[^>]*>\\s*<h2[^>]*>(.*?)</h2>\\s*<p class=\"amount\">(.*?)</p>\\s*<p class=\"status [a-z]+\">(.*?)</p>"));
        return (card.Groups[1].Value, Text(card.Groups[2].Value), card.Groups[3].Value);
    }

    private static List<string> Rows(string html) =>
    [
        .. Regex.Matches(html, "(?s)<li class=\"list-row entry\">(.*?)</li>").Select(row => Text(row.Groups[1].Value)),
    ];

    private static List<(string, string, string)> Choices(string html) =>
    [
        .. Regex.Matches(html,
                "(?s)<button type=\"submit\" name=\"account\" value=\"([a-z]+)\" aria-pressed=\"([a-z]+)\"[^>]*>(.*?)</button>")
            .Select(button => (button.Groups[1].Value, button.Groups[2].Value, Text(button.Groups[3].Value))),
    ];

    private static string Text(string html) =>
        Regex.Replace(Regex.Replace(html, "<[^>]*>", " "), @"\s+", " ").Trim();
}
