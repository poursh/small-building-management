using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.ResidentHomeTests;

namespace BuildingApp.Tests;

// The building screen and bill page of a resident: docs/design/issue-18/notes.md. All names, amounts and
// files are invented. The clock of these tests stands at 1405/10/06.
public class BuildingScreenTests
{
    private const string Page = "/building";
    private const string Empty = "هزینه‌ای در این ماه نیست";
    private const string EmptyHint = "ماه دیگری را انتخاب کنید یا بعداً سر بزنید.";
    private const string Failed = "اطلاعات ساختمان دریافت نشد. دوباره تلاش کنید.";

    [Fact]
    public async Task The_months_expenses_are_listed_newest_first_with_date_kind_state_bill_and_total()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        var other = await world.Unit("2", SettingsWorld.NextName, SettingsWorld.Next);
        var cleaning = await Category(world, "نظافت");
        var water = await Category(world, "آب");
        var phone = await Category(world, "تلفن");
        var misc = await Category(world, "سایر");
        await Expense(world, cleaning, "900000", "1405/09/30");
        await Expense(world, cleaning, "800000", "1405/10/01");
        await CancelExpense(world, 2);
        await Expense(world, misc, "24000000", "1405/10/03", kind: "project", description: "عایق بام");
        await Expense(world, water, "4800000", "1405/10/04");
        await Expense(world, cleaning, "6000000", "1405/10/05", paid: true);
        await Expense(world, phone, "150000", "1405/10/05", unit: unit);
        // The other unit's own expense is not listed here.
        await Expense(world, phone, "70000", "1405/10/06", unit: other);
        await Bill(world, 5);
        var client = await Resident(world, SettingsWorld.Owner);

        var html = await Get(client, Page);

        Assert.Contains("<h1>ساختمان</h1>", html);
        Assert.Contains("<span class=\"unit-name\">واحد ۱</span>", html);
        Assert.Contains(">حساب</a>", html);
        Assert.Contains("aria-current=\"page\">ساختمان</a>", html);
        Assert.Equal(
        [
            "تلفن · فقط واحد شما ۱۵۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۵ · ماهانه · پرداخت‌نشده بدون قبض",
            "نظافت ۶٬۰۰۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۵ · ماهانه · پرداخت‌شده دیدن قبض ‹",
            "آب ۴٬۸۰۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۴ · ماهانه · پرداخت‌نشده بدون قبض",
            "سایر · عایق بام ۲۴٬۰۰۰٬۰۰۰ ریال ۱۴۰۵/۱۰/۰۳ · عمرانی · پرداخت‌نشده بدون قبض",
        ], Rows(html));
        Assert.Equal("جمع هزینه‌های دی ۱۴۰۵ ۳۴٬۹۵۰٬۰۰۰ ریال", Total(html));
        // Only a row with a bill is a link.
        Assert.Equal("/building/bill/5", Assert.Single(Links(html)));
        Assert.Contains(ForwardArrowTests.Arrow, html);
        // The months with an expense, the newest first, the current one chosen.
        Assert.Equal([("1405-10", true, "دی ۱۴۰۵"), ("1405-09", false, "آذر ۱۴۰۵")], Months(html));
        Assert.Contains("<label for=\"month\">ماه</label>", html);
        Assert.Contains(">نمایش این ماه</button>", html);

        var before = await Get(client, $"{Page}?month=1405-09");
        Assert.Equal(["نظافت ۹۰۰٬۰۰۰ ریال ۱۴۰۵/۰۹/۳۰ · ماهانه · پرداخت‌نشده بدون قبض"], Rows(before));
        Assert.Equal("جمع هزینه‌های آذر ۱۴۰۵ ۹۰۰٬۰۰۰ ریال", Total(before));

        // A month that is not offered is the current one.
        Assert.Equal(Rows(html), Rows(await Get(client, $"{Page}?month=1300-01")));
    }

    [Fact]
    public async Task The_fund_is_the_managers_figure_explained_by_three_totals()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        var other = await world.Unit("2", SettingsWorld.NextName, SettingsWorld.Next);
        await world.SaveBalances("10000000", (await world.Holding(other, AccountKind.Monthly), "777000", "owes"));
        var cleaning = await Category(world, "نظافت");
        await Expense(world, cleaning, "41000000", "1405/09/10", paid: true);
        await Expense(world, cleaning, "500000", "1405/10/01", kind: "project");
        await Expense(world, cleaning, "600000", "1405/10/02", paid: true);
        await CancelExpense(world, 3);
        await PaymentWorld.Pay(world, unit, "7000000", "1405/09/10");
        await PaymentWorld.Pay(world, other, "20800000", "1405/10/02", kind: "project");
        await PaymentWorld.Cancel(world, await PaymentWorld.Pay(world, unit, "55000", "1405/10/03"));

        var html = await Get(await Resident(world, SettingsWorld.Owner), Page);

        Assert.Equal(
            "موجودی صندوق ساختمان ۳٬۲۰۰٬۰۰۰ ریال کسری مانده اول دوره ۱۰٬۰۰۰٬۰۰۰ ریال همه پرداخت‌ها ۲۷٬۸۰۰٬۰۰۰ ریال "
            + "همه هزینه‌های پرداخت‌شده ۴۱٬۰۰۰٬۰۰۰ ریال", Fund(html));
        Assert.Contains("<p class=\"deficit\">کسری</p>", html);
        Assert.Contains("<dl class=\"facts\">", html);
        Assert.Contains(
            "<p class=\"total\"><span class=\"whole\">۳٬۲۰۰٬۰۰۰ ریال</span></p>",
            await world.Page("/manager"));
        // No payment or balance of the other unit.
        Assert.DoesNotContain("۲۰٬۸۰۰٬۰۰۰", html);
        Assert.DoesNotContain("۷۷۷", html);
        Assert.DoesNotContain("واحد ۲", html);
        Assert.DoesNotContain(SettingsWorld.NextName, html);
    }

    [Fact]
    public async Task A_fund_of_zero_or_more_has_no_word_and_an_empty_month_keeps_the_card()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");

        var html = await Get(await Resident(world, SettingsWorld.Owner), Page);

        Assert.Equal(
            "موجودی صندوق ساختمان ۰ ریال مانده اول دوره ۰ ریال همه پرداخت‌ها ۰ ریال همه هزینه‌های پرداخت‌شده ۰ ریال", Fund(html));
        Assert.DoesNotContain("کسری", html);
        Assert.Contains(Empty, html);
        Assert.Contains(EmptyHint, html);
        Assert.DoesNotContain("جمع هزینه‌های", html);
        Assert.Equal([("1405-10", true, "دی ۱۴۰۵")], Months(html));
    }

    [Fact]
    public async Task A_tenant_and_the_owner_see_monthly_and_project_expenses_and_one_unit_ones_of_their_time()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("9");
        var cleaning = await Category(world, "نظافت");
        await Expense(world, cleaning, "100000", "1405/10/01", unit: unit);
        await world.Change($"/manager/units/{unit}/tenant", "1405/10/03",
            SettingsWorld.TenantName, SettingsWorld.Tenant);
        await Expense(world, cleaning, "200000", "1405/10/04", unit: unit);
        await Expense(world, cleaning, "300000", "1405/10/01");
        await Expense(world, cleaning, "400000", "1405/10/02", kind: "project");

        var tenant = await Get(await Resident(world, SettingsWorld.Tenant), Page);
        var owner = await Get(await Resident(world, SettingsWorld.Owner), Page);

        Assert.Equal(["۲۰۰٬۰۰۰", "۴۰۰٬۰۰۰", "۳۰۰٬۰۰۰"], Amounts(tenant));
        Assert.Equal("جمع هزینه‌های دی ۱۴۰۵ ۹۰۰٬۰۰۰ ریال", Total(tenant));
        // The owner holds the unit all along, the project account at the least.
        Assert.Equal(["۲۰۰٬۰۰۰", "۴۰۰٬۰۰۰", "۳۰۰٬۰۰۰", "۱۰۰٬۰۰۰"], Amounts(owner));
    }

    [Fact]
    public async Task With_several_units_the_chosen_one_has_its_own_one_unit_expenses_and_is_kept()
    {
        await using var world = await SettingsWorld.Create();
        var five = await world.Unit("5");
        var nine = await world.Unit("9");
        var phone = await Category(world, "تلفن");
        await Expense(world, phone, "100000", "1405/10/01", unit: five);
        await Expense(world, phone, "200000", "1405/10/02", unit: nine);
        await Bill(world, 2);
        var client = await Resident(world, SettingsWorld.Owner);

        var first = await Get(client, Page);
        var chosen = await Get(client, $"{Page}?unit={nine}");

        Assert.Equal(["۱۰۰٬۰۰۰"], Amounts(first));
        Assert.Equal(["۲۰۰٬۰۰۰"], Amounts(chosen));
        Assert.Contains($"href=\"/units?unit={nine}\" aria-label=\"واحد ۹، تغییر واحد\"", chosen);
        Assert.Contains($"<input type=\"hidden\" name=\"unit\" value=\"{nine}\"", chosen);
        Assert.Equal($"/building/bill/2?unit={nine}", Assert.Single(Links(chosen)));

        var bill = await Get(client, $"/building/bill/2?unit={nine}");
        Assert.Contains($"<a href=\"/building?month=1405-10&unit={nine}\">→ بازگشت</a>", bill);
    }

    [Fact]
    public async Task The_building_screen_is_for_the_residents_of_the_unit_only()
    {
        await using var world = await SettingsWorld.Create();
        var mine = await world.Unit("1");
        var other = await world.Unit("7", SettingsWorld.NextName, SettingsWorld.Next);
        await Expense(world, await Category(world, "تلفن"), "150000", "1405/10/01", unit: mine);
        var client = await Resident(world, SettingsWorld.Owner);
        var neighbour = await Resident(world, SettingsWorld.Next);

        var visitor = await world.App.Client().GetAsync($"{Page}?unit={mine}");
        Assert.StartsWith("/sign-in", TestApp.PathOf(visitor.Headers.Location));
        Assert.Equal(["۱۵۰٬۰۰۰"], Amounts(await Get(client, $"{Page}?unit={mine}")));
        await NotFound(neighbour, $"{Page}?unit={mine}");
        Assert.Contains(Empty, await Get(neighbour, Page));
        foreach (var address in new[] { $"{Page}?unit={other}", $"{Page}?unit=999", $"{Page}?unit=", $"{Page}?unit=a" })
        {
            await NotFound(client, address);
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await world.Manager.GetAsync($"{Page}?unit={mine}")).StatusCode);
    }

    [Fact]
    public async Task The_bill_page_shows_the_amount_date_share_and_picture()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await world.Unit("2", SettingsWorld.NextName, SettingsWorld.Next);
        await Expense(world, await Category(world, "آب"), "4800000", "1405/10/04");
        await Bill(world, 1);
        var client = await Resident(world, SettingsWorld.Owner);

        var html = await Get(client, "/building/bill/1");

        Assert.Contains("<h1>قبض آب</h1>", html);
        Assert.Contains("<a href=\"/building?month=1405-10\">→ بازگشت</a>", html);
        Assert.Equal("مبلغ ۴٬۸۰۰٬۰۰۰ ریال تاریخ ۱۴۰۵/۱۰/۰۴ سهم واحد شما ۲٬۴۰۰٬۰۰۰ ریال", Facts(html));
        Assert.Contains("<img class=\"bill-image\" src=\"/expenses/1/bill\" alt=\"تصویر قبض آب، ۱۴۰۵/۱۰/۰۴\"", html);
        Assert.Matches("<a class=\"button primary\" href=\"/expenses/1/bill\" download[^>]*>دانلود فایل</a>", html);
        Assert.DoesNotContain("<nav", html);

        var visitor = await world.App.Client().GetAsync("/building/bill/1");
        Assert.StartsWith("/sign-in", TestApp.PathOf(visitor.Headers.Location));
        // A shared bill is for every resident, with their own share.
        Assert.Contains("۲٬۴۰۰٬۰۰۰ ریال", await Get(await Resident(world, SettingsWorld.Next), "/building/bill/1"));
        Assert.Equal(HttpStatusCode.Forbidden, (await world.Manager.GetAsync("/building/bill/1")).StatusCode);
        await NotFound(client, "/building/bill/999");
        await NotFound(client, "/building/bill/1?unit=999");
    }

    [Fact]
    public async Task A_pdf_has_no_picture_and_a_viewer_without_a_share_sees_no_share_row()
    {
        await using var world = await SettingsWorld.Create();
        await PaymentWorld.Rented(world);
        await Expense(world, await Category(world, "آب"), "4800000", "1405/10/04");
        await Bill(world, 1, ".pdf");

        var owner = await Get(await Resident(world, SettingsWorld.Owner), "/building/bill/1");
        var tenant = await Get(await Resident(world, SettingsWorld.Tenant), "/building/bill/1");

        Assert.Equal("مبلغ ۴٬۸۰۰٬۰۰۰ ریال تاریخ ۱۴۰۵/۱۰/۰۴", Facts(owner));
        Assert.Equal("مبلغ ۴٬۸۰۰٬۰۰۰ ریال تاریخ ۱۴۰۵/۱۰/۰۴ سهم واحد شما ۴٬۸۰۰٬۰۰۰ ریال", Facts(tenant));
        Assert.DoesNotContain("<img", owner);
        Assert.Contains(">دانلود فایل</a>", owner);
    }

    // The list, the bill page and the file answer by one rule.
    [Fact]
    public async Task A_one_unit_bill_and_a_cancelled_one_are_closed_to_others()
    {
        await using var world = await SettingsWorld.Create();
        var mine = await world.Unit("1");
        await world.Unit("2", SettingsWorld.NextName, SettingsWorld.Next);
        var phone = await Category(world, "تلفن");
        await Expense(world, phone, "150000", "1405/10/04", unit: mine);
        await Expense(world, phone, "160000", "1405/10/04");
        await Bill(world, 1);
        await Bill(world, 2);
        await CancelExpense(world, 2);
        var client = await Resident(world, SettingsWorld.Owner);
        var neighbour = await Resident(world, SettingsWorld.Next);

        Assert.Contains("سهم واحد شما", await Get(client, "/building/bill/1"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/expenses/1/bill")).StatusCode);
        await NotFound(neighbour, "/building/bill/1");
        Assert.Equal(HttpStatusCode.NotFound, (await neighbour.GetAsync("/expenses/1/bill")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await world.Manager.GetAsync("/expenses/1/bill")).StatusCode);
        await NotFound(client, "/building/bill/2");
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/expenses/2/bill")).StatusCode);
    }

    [Fact]
    public async Task A_bill_whose_file_is_gone_is_said_to_be_unavailable()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await Expense(world, await Category(world, "آب"), "4800000", "1405/10/04");
        await Bill(world, 1, stored: false);

        var html = await Get(await Resident(world, SettingsWorld.Owner), "/building/bill/1");

        Assert.Contains("<div class=\"alert error\" role=\"alert\">فایل قبض باز نشد.</div>", html);
        Assert.Contains("قبض در دسترس نیست", html);
        Assert.Contains("بعداً دوباره تلاش کنید یا به مدیر ساختمان خبر دهید.", html);
        Assert.Contains("<a class=\"button primary\" href=\"/building?month=1405-10\">بازگشت به ساختمان</a>", html);
        Assert.DoesNotContain("دانلود فایل", html);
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
        Assert.DoesNotContain("ریال", html);
        await NotFound(client, $"{Page}?unit={unit}");
    }

    [Fact]
    public async Task A_screen_whose_data_cannot_be_read_offers_to_try_again()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        var client = await Resident(world, SettingsWorld.Owner);
        await world.InDatabase(database => database.Database.ExecuteSqlRawAsync("DROP TABLE ExpenseCategories"));

        var html = await Get(client, $"{Page}?unit={unit}");

        Assert.Contains(Failed, html);
        Assert.Contains($"<a class=\"button primary\" href=\"{Page}?unit={unit}\">تلاش دوباره</a>", html);
        Assert.DoesNotContain("class=\"card fund\"", html);
    }

    // No browser here: the rules that keep amounts, dates and words whole on a narrow screen.
    [Fact]
    public void Amounts_and_dates_stay_whole()
    {
        var css = File.ReadAllText(
            Path.Combine(RepositoryFolder.Root, "src", "BuildingApp", "wwwroot", "app.css"));

        Assert.Matches(@"\.card\.fund \.whole[^{]*\{\s*white-space: nowrap;", css);
    }

    /// <summary>Gives a stored expense a bill, with or without its file in the data folder.</summary>
    private static async Task Bill(SettingsWorld world, int expense, string extension = ".jpg", bool stored = true)
    {
        var name = $"invented-{expense}{extension}";
        await world.InDatabase(database => database.Expenses.Where(entry => entry.Id == expense)
            .ExecuteUpdateAsync(set => set.SetProperty(entry => entry.Bill, name)));
        if (stored)
        {
            var folder = Path.Combine(world.App.DataFolder, "bills");
            Directory.CreateDirectory(folder);
            await File.WriteAllBytesAsync(Path.Combine(folder, name), [0xFF, 0xD8, 0xFF]);
        }
    }

    private static async Task<string> Get(HttpClient client, string address)
    {
        var response = await client.GetAsync(address);
        Assert.Equal((address, HttpStatusCode.OK), (address, response.StatusCode));
        return await TestApp.Read(response);
    }

    private static List<string> Rows(string html) =>
    [
        .. Regex.Matches(html, "(?s)<li>\\s*<(a|div) class=\"list-row entry\"[^>]*>(.*?)</\\1>\\s*</li>")
            .Select(row => Text(row.Groups[2].Value)),
    ];

    private static List<string> Amounts(string html) =>
        [.. Rows(html).Select(row => Regex.Match(row, "([۰-۹٬]+) ریال").Groups[1].Value)];

    private static List<string> Links(string html) =>
    [
        .. Regex.Matches(html, "<a class=\"list-row entry\" href=\"([^\"]*)\"").Select(link => link.Groups[1].Value),
    ];

    private static List<(string, bool, string)> Months(string html) =>
    [
        .. Regex.Matches(html, "<option value=\"([^\"]*)\"( selected[^>]*)?>(.*?)</option>")
            .Select(option => (option.Groups[1].Value, option.Groups[2].Success, option.Groups[3].Value)),
    ];

    private static string Part(string html, string pattern) => Text(Regex.Match(html, pattern).Value);

    private static string Fund(string html) => Part(html, "(?s)<section class=\"card fund\".*?</section>");

    private static string Total(string html) => Part(html, "(?s)<div class=\"card month-total\".*?</dl>");

    private static string Facts(string html) => Part(html, "(?s)<dl class=\"facts\">.*?</dl>");

    private static string Text(string html) =>
        Regex.Replace(Regex.Replace(html, "<[^>]*>", " "), @"\s+", " ").Trim();
}
