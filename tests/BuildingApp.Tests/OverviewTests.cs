using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// The manager's overview: docs/design/issue-19/notes.md. All names, numbers and amounts are invented.
// The clock of these tests stands at 1405/10/06.
public class OverviewTests
{
    private const string Address = "/manager";
    private const string First = "آرش نمونه";
    private const string Fourth = "مینا فرضی";

    [Fact]
    public async Task The_page_is_the_approved_one()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1", First, "09120000021");

        var html = await world.Page(Address);

        InOrder(html,
            "<h1>نمای کلی</h1>", "<a href=\"/account\">حساب</a>",
            "href=\"/manager/expenses/new\">ثبت هزینه</a>", "href=\"/manager/payments/new\">ثبت پرداخت</a>",
            "موجودی صندوق ساختمان", ">هزینه‌های پرداخت‌نشده</h2>", "هزینه پرداخت‌نشده‌ای نیست.",
            ">واحدها (مبلغ‌ها به ریال)</h2>", "<nav");
        Assert.Contains("class=\"button primary\" href=\"/manager/expenses/new\"", html);
        Assert.DoesNotContain("پیشین‌ها", html);
        Assert.DoesNotContain("کسری", html);
    }

    [Fact]
    public async Task All_units_are_listed_in_order_with_the_holders_and_balances()
    {
        await using var world = await SettingsWorld.Create();
        var units = await FourUnits(world);

        var cards = Cards(await world.Page(Address));

        Assert.Equal(
            [
                (units.First, $"واحد ۱ · {First} ماهانه ۴۰۰ بستانکار عمرانی ۲۰۰ بدهکار"),
                (units.Rented,
                    $"واحد ۳ · {TenantName} (مالک: {OwnerName}) ماهانه ۱۰۰ بدهکار عمرانی ۲۰۰ بدهکار ماهانه قبلی (مالک) ۳۰۰ بدهکار"),
                (units.Empty, $"واحد ۴ · خالی (مالک: {Fourth}) ماهانه ۱۰۰ بدهکار عمرانی ۲۰۰ بدهکار"),
                // The shares that wait for an owner.
                (units.Ownerless, "واحد ۱۰ · مالک ثبت نشده ماهانه ۱۰۰ بدهکار عمرانی ۲۰۰ بدهکار"),
            ],
            cards);
    }

    [Fact]
    public async Task A_settled_balance_has_its_word_and_no_old_monthly_line_is_shown()
    {
        await using var world = await SettingsWorld.Create();
        await Rented(world);

        var card = Assert.Single(Cards(await world.Page(Address))).Text;

        Assert.EndsWith("ماهانه ۰ تسویه عمرانی ۰ تسویه", card);
    }

    [Fact]
    public async Task The_balances_are_those_of_the_ledger_the_residents_see_and_of_the_unit_page()
    {
        await using var world = await SettingsWorld.Create();
        var units = await FourUnits(world);
        var tenant = await Person(world, Tenant);
        var owner = await Person(world, Owner);

        var card = Cards(await world.Page(Address)).Single(card => card.Unit == units.Rented).Text;
        var unitPage = Text(await world.Page($"/manager/units/{units.Rented}"));

        using var scope = world.App.Factory.Services.CreateScope();
        var ledger = new UnitLedger(scope.ServiceProvider.GetRequiredService<AppDbContext>(), units.Rented);
        foreach (var (label, person, kind) in new[]
        {
            ("ماهانه", tenant, AccountKind.Monthly), ("عمرانی", owner, AccountKind.Project),
            ("ماهانه قبلی (مالک)", owner, AccountKind.Monthly),
        })
        {
            var balance = Rials.Balance(ledger.Balance(person, kind));
            Assert.Contains($"{label} {balance}", card);
            Assert.Contains($"{balance.Amount} ریال {balance.Word}", unitPage);
        }
    }

    [Fact]
    public async Task Former_holders_with_a_balance_are_listed_and_marked()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        // 300 monthly and 500 project, while the first tenant and owner hold the accounts.
        await Expense(world, "300", "1405/10/03");
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/04", NextName, Next);
        var other = await world.Unit("2", First, "09120000021");
        await Expense(world, "1000", "1405/10/05", kind: "project");
        await world.Change($"/manager/units/{other}/change-owner", "1405/10/06", Fourth, "09120000022");

        var html = await world.Page(Address);

        InOrder(html, ">واحدها (مبلغ‌ها به ریال)</h2>", ">پیشین‌ها با مانده (مبلغ‌ها به ریال)</h2>");
        Assert.Equal(
            [
                (other, $"واحد ۲ · {First} مالک تا ۱۴۰۵/۱۰/۰۵ · عمرانی ۵۰۰ بدهکار"),
                (unit, $"واحد ۳ · {TenantName} مستأجر تا ۱۴۰۵/۱۰/۰۳ · ماهانه ۳۰۰ بدهکار"),
            ],
            Former(html));
    }

    [Fact]
    public async Task A_former_holder_with_nothing_left_is_not_listed()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/04", NextName, Next);

        var html = await world.Page(Address);

        Assert.DoesNotContain("پیشین‌ها", html);
    }

    [Fact]
    public async Task Unpaid_expenses_are_listed_newest_first_with_their_total()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var older = await Expense(world, "4800", "1405/09/20");
        var newer = await Expense(world, "24000", "1405/10/03", "عایق بام", "project");
        var oneUnit = await Expense(world, "100", "1405/10/01", unit: unit);
        await Expense(world, "7000", "1405/10/05", paid: true);
        var cancelled = await Expense(world, "9000", "1405/10/05");
        await TestApp.Submit(world.Manager, $"/manager/expenses/{cancelled}/cancel", []);

        var html = await world.Page(Address);

        Assert.Contains(">هزینه‌های پرداخت‌نشده · <span class=\"whole\">۲۸٬۹۰۰ ریال</span></h2>", html);
        Assert.DoesNotContain("هزینه پرداخت‌نشده‌ای نیست.", html);
        Assert.Equal(
            [
                (newer, "آب · عایق بام ۱۴۰۵/۱۰/۰۳ · عمرانی ۲۴٬۰۰۰ ریال پرداخت‌نشده ‹"),
                (oneUnit, "آب ۱۴۰۵/۱۰/۰۱ · ماهانه · واحد ۳ ۱۰۰ ریال پرداخت‌نشده ‹"),
                (older, "آب ۱۴۰۵/۰۹/۲۰ · ماهانه ۴٬۸۰۰ ریال پرداخت‌نشده ‹"),
            ],
            Rows(html, "/manager/expenses"));
        Assert.Contains($"پرداخت‌نشده {ForwardArrowTests.Arrow}", html);
    }

    [Fact]
    public async Task The_fund_is_the_opening_balance_and_payments_less_paid_expenses()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.SaveBalances("10000");
        await Pay(world, unit, "2000");
        var cancelled = await Pay(world, unit, "999");
        await Cancel(world, cancelled);
        await Expense(world, "1400", "1405/10/03", paid: true);
        await Expense(world, "5000", "1405/10/03");

        var fund = Fund(await world.Page(Address));

        Assert.Equal("موجودی صندوق ساختمان ۱۰٬۶۰۰ ریال", fund);
    }

    [Fact]
    public async Task A_negative_fund_is_shown_as_a_deficit_without_a_minus_sign()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("3");
        await Expense(world, "3200", "1405/10/03", paid: true);

        var fund = Fund(await world.Page(Address));

        Assert.Equal("موجودی صندوق ساختمان ۳٬۲۰۰ ریال کسری", fund);
    }

    [Fact]
    public async Task Without_units_the_setup_steps_are_shown()
    {
        await using var world = await SettingsWorld.Create();

        var html = await world.Page(Address);

        InOrder(html,
            "<h1>نمای کلی</h1>", "برای شروع: ۱) واحدها و ساکنان ۲) مانده‌های اول دوره ۳) اولین هزینه",
            "موجودی صندوق ساختمان", "۰ ریال", "هنوز واحدی تعریف نشده", "اول واحدها، مالکان و مستأجران را وارد کنید.",
            "href=\"/manager/units/new\">افزودن واحد</a>",
            "href=\"/manager/settings/opening-balances\">ورود مانده‌های اول دوره</a>");
        Assert.DoesNotContain("واحدها (مبلغ‌ها به ریال)", html);
        Assert.DoesNotContain("هزینه‌های پرداخت‌نشده", html);
    }

    [Fact]
    public async Task Units_that_cannot_be_read_are_said_so_with_a_way_to_try_again()
    {
        await using var world = await SettingsWorld.Create();
        await world.InDatabase(database => database.Database.ExecuteSqlRawAsync("ALTER TABLE Units RENAME TO Elsewhere"));

        var html = await world.Page(Address);

        InOrder(html, "<h1>نمای کلی</h1>", "فهرست واحدها دریافت نشد. دوباره تلاش کنید.", "href=\"/manager\">تلاش دوباره</a>");
        Assert.DoesNotContain("موجودی صندوق", html);
    }

    [Fact]
    public async Task A_resident_and_a_visitor_see_nothing_of_it()
    {
        await using var world = await SettingsWorld.Create();
        await Rented(world);
        await Expense(world, "300", "1405/10/03");
        var resident = world.App.Client();
        Assert.Equal(HttpStatusCode.Redirect, (await TestApp.SignIn(resident, Tenant, "first-pass-1")).StatusCode);

        var refused = await resident.GetAsync(Address);
        var visitor = await world.App.Client().GetAsync(Address);

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        var page = await TestApp.Read(refused);
        foreach (var secret in new[] { OwnerName, "موجودی صندوق", "پرداخت‌نشده", "واحد ۳" })
        {
            Assert.DoesNotContain(secret, page);
        }

        Assert.StartsWith("/sign-in", TestApp.PathOf(visitor.Headers.Location));
        Assert.DoesNotContain(OwnerName, await TestApp.Read(visitor));
    }

    /// <summary>
    /// Unit 1 with an owner who has 500 in credit, unit 3 rented whose owner owes 300 from before,
    /// unit 4 empty and unit 10 without an owner; then 400 monthly and 800 project on all four.
    /// </summary>
    private static async Task<(int First, int Rented, int Empty, int Ownerless)> FourUnits(SettingsWorld world)
    {
        await UnitScreenTests.Seed(world.App, ("10", 1m));
        var ownerless = await world.InDatabase(database => database.Units.Select(unit => unit.Id).SingleAsync());
        var rented = await Rented(world);
        var first = await world.Unit("1", First, "09120000021");
        var empty = await world.Unit("4", Fourth, "09120000022");
        await world.InDatabase(database => database.Units.Where(unit => unit.Id == empty)
            .ExecuteUpdateAsync(set => set.SetProperty(unit => unit.IsEmpty, true)));
        var saved = await world.SaveBalances(
            "",
            (await world.Holding(first, AccountKind.Monthly), "500", "credit"),
            (await world.Holding(rented, AccountKind.Monthly), "300", "owes"));
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        await Expense(world, "400", "1405/10/03");
        await Expense(world, "800", "1405/10/03", kind: "project");
        return (first, rented, empty, ownerless);
    }

    /// <summary>Records an expense of all units, or of one, and answers its id.</summary>
    private static async Task<int> Expense(
        SettingsWorld world, string amount, string date, string description = "", string kind = "monthly",
        bool paid = false, int? unit = null)
    {
        var fields = ExpenseScreenTests.Fields(amount, date, description, kind, paid);
        if (unit is not null)
        {
            fields["Input.Split"] = "one";
            fields["Input.Unit"] = unit.Value.ToString();
        }

        var response = await ExpenseScreenTests.Save(world, fields);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return await world.InDatabase(database => database.Expenses.MaxAsync(expense => expense.Id));
    }

    private static void InOrder(string html, params string[] parts)
    {
        var places = parts.Select(part => html.IndexOf(part, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, places);
        Assert.Equal(places.Order(), places);
    }

    private static string Text(string html) =>
        Regex.Replace(Regex.Replace(html.Replace("<bdi>", "").Replace("</bdi>", ""), "<[^>]*>", " "), @"\s+", " ").Trim();

    private static List<(int Id, string Text)> Rows(string html, string list) =>
        [.. Regex.Matches(html, $"<a class=\"list-row[^\"]*\" href=\"{list}/(\\d+)\">(.*?)</a>", RegexOptions.Singleline)
            .Select(match => (int.Parse(match.Groups[1].Value), Text(match.Groups[2].Value)))];

    // The former holders follow the unit cards and link to units too.
    private static List<(int Unit, string Text)> Cards(string html) =>
        Rows(Regex.Match(html, "<ul class=\"list units\">.*?</ul>", RegexOptions.Singleline).Value, "/manager/units");

    private static List<(int Unit, string Text)> Former(string html) =>
        Rows(Regex.Match(html, "<ul class=\"list former\">.*?</ul>", RegexOptions.Singleline).Value, "/manager/units");

    private static string Fund(string html) =>
        Text(Regex.Match(html, "<section class=\"card fund\">.*?</section>", RegexOptions.Singleline).Value);
}
