using System.Data.Common;
using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.ReportWorld;
using static BuildingApp.Tests.ResidentHomeTests;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// The page of the monthly report: docs/design/issue-78/notes.md. All names and amounts are invented.
// The clock of these tests starts at 1405/10/06.
public class ReportPageTests
{
    private const string Page = "/report";
    private const string None = "هنوز گزارشی نیست";

    [Fact]
    public async Task The_worked_example_of_Azar_for_the_owner_who_lives_there()
    {
        await using var world = await SettingsWorld.Create();
        var (three, _, _) = await Azar(world);
        var client = await Resident(world, Owner);

        var html = await Get(client, Page);

        Assert.Contains("<h1>گزارش آذر ۱۴۰۵</h1>", html);
        Assert.Contains("<a href=\"/\">→ بازگشت</a>", html);
        Assert.Contains("<span class=\"unit-name\">واحد ۳</span>", html);
        Assert.Contains("آماده شد: ۱۴۰۵/۱۰/۰۶", Text(html));
        Assert.Contains("<p class=\"print-only\">خصوصی: مانده حساب واحد ۳ در این برگه است.</p>", html);
        Assert.Equal(
        [
            "حساب ماهانه مانده در پایان آبان ۱۴۰۵ مانده اول دوره ۱٬۱۵۰٬۰۰۰ ریال بدهکار "
            + "سهم شما از هزینه‌ها ۶ هزینه · به بدهی اضافه شد ۲٬۲۱۰٬۰۰۰ ریال "
            + "پرداخت‌های شما ۲ پرداخت · از بدهی کم شد ۲٬۵۰۰٬۰۰۰ ریال "
            + "مانده در پایان آذر ۱۴۰۵ ۸۶۰٬۰۰۰ ریال بدهکار",
            "حساب عمرانی مانده در پایان آبان ۱۴۰۵ مانده اول دوره ۲٬۰۰۰٬۰۰۰ ریال بستانکار "
            + "سهم شما از هزینه‌ها ۱ هزینه · از بستانکاری کم شد ۱٬۵۰۰٬۰۰۰ ریال "
            + "پرداخت‌های شما ۰ ریال مانده در پایان آذر ۱۴۰۵ ۵۰۰٬۰۰۰ ریال بستانکار",
        ], Cards(html));
        Assert.Contains("هزینه‌ها و پرداخت‌های پس از ۱۴۰۵/۰۹/۳۰ در این مانده‌ها نیست.", Text(html));
        Assert.Contains("href=\"/my-account\"><span>همه ردیف‌ها در «حساب من»", html);
        Assert.Contains("<h2 class=\"section\">هزینه‌های ساختمان در آذر ۱۴۰۵</h2>", html);
        Assert.Contains("«پرداخت‌شده» و «پرداخت‌نشده» درباره پرداخت ساختمان تا امروز است، نه سهم شما.", html);
        Assert.Equal("جمع این هزینه‌ها ۳۷٬۴۸۰٬۰۰۰ ریال", Total(html));
        Assert.Equal(
        [
            "بیمه و سرویس آسانسور ۴٬۲۰۰٬۰۰۰ ریال ۱۴۰۵/۰۹/۲۸ · ماهانه · پرداخت‌شده بدون قبض سهم شما: ۳۵۰٬۰۰۰ ریال",
            "سایر · تعمیر شیر آب · فقط واحد شما ۶۴۰٬۰۰۰ ریال ۱۴۰۵/۰۹/۲۱ · ماهانه · پرداخت‌نشده بدون قبض سهم شما: ۶۴۰٬۰۰۰ ریال",
            "آب ۳٬۲۴۰٬۰۰۰ ریال ۱۴۰۵/۰۹/۱۹ · ماهانه · پرداخت‌شده بدون قبض سهم شما: ۲۷۰٬۰۰۰ ریال",
            "برق مشاعات ۲٬۵۲۰٬۰۰۰ ریال ۱۴۰۵/۰۹/۱۷ · ماهانه · پرداخت‌نشده بدون قبض سهم شما: ۲۱۰٬۰۰۰ ریال",
            "لابی و محوطه ۱۸٬۰۰۰٬۰۰۰ ریال ۱۴۰۵/۰۹/۱۲ · عمرانی · پرداخت‌نشده بدون قبض سهم شما: ۱٬۵۰۰٬۰۰۰ ریال",
            "نظافت ۶٬۰۰۰٬۰۰۰ ریال ۱۴۰۵/۰۹/۱۰ · ماهانه · پرداخت‌شده بدون قبض سهم شما: ۵۰۰٬۰۰۰ ریال",
            "گاز ۲٬۸۸۰٬۰۰۰ ریال ۱۴۰۵/۰۹/۰۵ · ماهانه · پرداخت‌شده بدون قبض سهم شما: ۲۴۰٬۰۰۰ ریال",
        ], Rows(html));
        // 3,500,000 paid in by the two units, 16,320,000 of paid expenses. No total of the payments.
        Assert.Equal("موجودی صندوق، جمع امروز (۱۴۰۵/۱۰/۰۶) ۱۲٬۸۲۰٬۰۰۰ ریال کسری "
            + "جمع پایان آذر نیست؛ ثبت‌های پس از آن هم حساب شده است.", Fund(html));
        Assert.DoesNotContain("۳٬۵۰۰٬۰۰۰", html);
        Assert.Contains("href=\"/building\"><span>جزئیات صندوق در «ساختمان»", html);
        // One report: no other month to choose. No tabs.
        Assert.DoesNotContain("<select", html);
        Assert.DoesNotContain("<nav", html);

        // The same end on "My account", after the last entry of the month; everything there is of Azar.
        Assert.Contains("۸۶۰٬۰۰۰ ریال", await Get(client, "/my-account"));
        Assert.Contains("۵۰۰٬۰۰۰ ریال", await Get(client, "/my-account?account=project"));
        Assert.Equal(Text(html), Text(await Get(client, $"{Page}?month=1405-09")));
        Assert.Contains($"<a href=\"/?unit={three}\">→ بازگشت</a>", await Get(client, $"{Page}?unit={three}"));
    }

    [Fact]
    public async Task The_worked_example_of_Azar_for_a_new_tenant_and_for_a_later_buyer()
    {
        await using var world = await SettingsWorld.Create();
        await Azar(world);

        var tenant = await Get(await Resident(world, Tenant), Page);
        var buyer = await Get(await Resident(world, Next), Page);

        Assert.Equal(
        [
            "حساب ماهانه شروع حساب شما در ۱۴۰۵/۰۹/۱۵ ۰ ریال تسویه "
            + "سهم شما از هزینه‌ها ۳ هزینه · به بدهی اضافه شد ۸۳۰٬۰۰۰ ریال "
            + "پرداخت‌های شما ۱۴۰۵/۰۹/۲۰ · از بدهی کم شد ۱٬۰۰۰٬۰۰۰ ریال "
            + "مانده در پایان آذر ۱۴۰۵ ۱۷۰٬۰۰۰ ریال بستانکار پرداخت‌ها از بدهی بیشتر بود.",
        ], Cards(tenant));
        Assert.Equal("جمع این هزینه‌ها ۳۶٬۸۴۰٬۰۰۰ ریال", Total(tenant));
        Assert.Equal(["۳۵۰٬۰۰۰ ریال", "۲۷۰٬۰۰۰ ریال", "۲۱۰٬۰۰۰ ریال", "ندارد", "ندارد", "ندارد"],
            Rows(tenant).Select(row => row.Split("سهم شما: ")[1]));

        Assert.Empty(Cards(buyer));
        Assert.Contains("<div class=\"alert info\">در آذر ۱۴۰۵ واحد ۷ به نام شما نبود. برای همین مانده و سهمی از این ماه ندارید. "
            + "هزینه‌های ساختمان را در زیر ببینید.</div>", buyer);
        Assert.Equal("جمع این هزینه‌ها ۳۶٬۸۴۰٬۰۰۰ ریال", Total(buyer));
        Assert.Equal(6, Rows(buyer).Count);
        foreach (var gone in new[] { "سهم شما:", "خصوصی", "حساب من", "در این مانده‌ها نیست" })
        {
            Assert.DoesNotContain(gone, buyer);
        }

        // The one-unit expense of unit 3 is nowhere in the page, and no figure of another unit.
        foreach (var html in new[] { tenant, buyer })
        {
            foreach (var secret in new[] { "تعمیر شیر آب", "۶۴۰٬۰۰۰", "۳۷٬۴۸۰٬۰۰۰", "فقط واحد شما", "۸۶۰٬۰۰۰ ریال بدهکار" })
            {
                Assert.DoesNotContain(secret, html);
            }
        }
    }

    [Fact]
    public async Task The_worked_example_of_Dey_with_several_months_and_the_old_account_last()
    {
        await using var world = await SettingsWorld.Create();
        var five = await Dey(world);
        var client = await Resident(world, Owner);

        var html = await Get(client, $"{Page}?unit={five}");

        Assert.Equal(
        [
            "حساب عمرانی مانده در پایان آذر ۱۴۰۵ ۵۰۰٬۰۰۰ ریال بستانکار "
            + "سهم شما از هزینه‌ها ۱ هزینه · از بستانکاری کم شد ۱٬۲۰۰٬۰۰۰ ریال پرداخت‌های شما ۰ ریال "
            + "مانده در پایان دی ۱۴۰۵ ۷۰۰٬۰۰۰ ریال بدهکار سهم‌ها از بستانکاری بیشتر بود.",
            "حساب ماهانه قبلی مانده از پیش از آمدن مستأجر. مانده در پایان آذر ۱۴۰۵ ۳۰۰٬۰۰۰ ریال بدهکار "
            + "سهم شما از هزینه‌ها ۰ ریال پرداخت‌های شما ۱۴۰۵/۱۰/۱۸ · از بدهی کم شد ۳۰۰٬۰۰۰ ریال "
            + "مانده در پایان دی ۱۴۰۵ ۰ ریال تسویه",
        ], Cards(html));
        Assert.Equal("جمع این هزینه‌ها ۲۳٬۵۲۰٬۰۰۰ ریال", Total(html));
        Assert.Equal(["ندارد", "ندارد", "۱٬۲۰۰٬۰۰۰ ریال"], Rows(html).Select(row => row.Split("سهم شما: ")[1]));
        Assert.Equal([("1405-10", true, "دی ۱۴۰۵"), ("1405-09", false, "آذر ۱۴۰۵")], Months(html));
        Assert.Contains("<label for=\"month\">گزارش ماه دیگر</label>", html);
        Assert.Contains(">نمایش این ماه</button>", html);
        Assert.Contains($"<input type=\"hidden\" name=\"unit\" value=\"{five}\"", html);
        Assert.Contains($"href=\"/my-account?unit={five}\">", html);
        Assert.Contains($"href=\"/building?unit={five}\">", html);

        var before = await Get(client, $"{Page}?month=1405-09&unit={five}");
        Assert.Contains("<h1>گزارش آذر ۱۴۰۵</h1>", before);
        Assert.Contains("۰ ریال تسویه", Text(Cards(await Get(await Resident(world, Tenant), $"{Page}?month=1405-09"))[0]));
        Assert.Equal([("1405-10", false, "دی ۱۴۰۵"), ("1405-09", true, "آذر ۱۴۰۵")], Months(before));
    }

    // Start and end, then what the shares and the payments did, then the sentence under the sum.
    [Theory]
    [InlineData(-10, 5, 7, "به بدهی اضافه شد", "از بدهی کم شد", null)]
    [InlineData(-10, 0, 7, "به بدهی اضافه شد", "از بدهی کم شد", null)]
    [InlineData(-10, 5, 15, "به بدهی اضافه شد", "از بدهی کم شد", null)]
    [InlineData(-10, 5, 20, "به بدهی اضافه شد", "از بدهی کم شد", "پرداخت‌ها از بدهی بیشتر بود.")]
    [InlineData(0, 5, 3, "به بدهی اضافه شد", "از بدهی کم شد", null)]
    [InlineData(0, 5, 7, "به بدهی اضافه شد", "از بدهی کم شد", "پرداخت‌ها از بدهی بیشتر بود.")]
    [InlineData(0, 0, 7, "از بستانکاری کم شد", "به بستانکاری اضافه شد", null)]
    [InlineData(10, 5, 7, "از بستانکاری کم شد", "به بستانکاری اضافه شد", null)]
    [InlineData(10, 20, 10, "از بستانکاری کم شد", "به بستانکاری اضافه شد", null)]
    [InlineData(10, 20, 7, "از بستانکاری کم شد", "به بستانکاری اضافه شد", "سهم‌ها از بستانکاری بیشتر بود.")]
    public void The_words_follow_the_balance_the_month_began_with(
        long start, long shares, long payments, string shared, string paid, string? crossing)
    {
        static LedgerEntry Entry(long amount) => new(null, null, amount, 0);
        var account = new Residents.ReportAccount(new(AccountKind.Monthly, 0, false), true, null, start,
            [Entry(shares)], [Entry(payments)], start - shares + payments) { Owner = true };

        Assert.Equal((shared, paid, crossing), (Components.Shared.ReportText.SharesDid(account),
            Components.Shared.ReportText.PaymentsDid(account), Components.Shared.ReportText.Crossing(account)));
    }

    [Fact]
    public async Task An_empty_month_has_zeros_and_no_list()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await ClosedWorld.Close(world);

        var html = await Get(await Resident(world, Owner), Page);

        const string zeros = "مانده در پایان آبان ۱۴۰۵ مانده اول دوره ۰ ریال تسویه سهم شما از هزینه‌ها ۰ ریال "
            + "پرداخت‌های شما ۰ ریال مانده در پایان آذر ۱۴۰۵ ۰ ریال تسویه";
        Assert.Equal([$"حساب ماهانه {zeros}", $"حساب عمرانی {zeros}"], Cards(html));
        Assert.Contains("<p>هزینه‌ای در این ماه نیست</p>", html);
        Assert.DoesNotContain("جمع این هزینه‌ها", html);
        Assert.DoesNotContain("درباره پرداخت ساختمان", html);
    }

    [Fact]
    public async Task Without_a_closed_month_the_page_says_so_and_no_month_is_found()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        var client = await Resident(world, Owner);

        foreach (var address in new[] { Page, $"{Page}?unit={unit}" })
        {
            var html = await Get(client, address);
            Assert.Contains("<h1>گزارش ماهانه</h1>", html);
            Assert.Contains($"<p>{None}</p>", html);
            Assert.Contains("پس از پایان هر ماه و کامل شدن ثبت‌ها، گزارش آن اینجا می‌آید.", html);
        }

        await NotFound(client, $"{Page}?month=1405-09");
        await NotFound(client, $"{Page}?unit=999");
        Assert.DoesNotContain("گزارش", await Get(client, "/"));
    }

    [Theory]
    [InlineData("1405-10")] // open
    [InlineData("1406-01")]
    [InlineData("1405-08")] // before the records
    [InlineData("1405-13")]
    [InlineData("1405-9")]
    [InlineData("۱۴۰۵-۰۹")]
    [InlineData("azar")]
    [InlineData("")]
    public async Task A_month_without_a_report_is_not_found(string month)
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await ClosedWorld.Close(world);
        var client = await Resident(world, Owner);
        await Get(client, $"{Page}?month=1405-09");

        await NotFound(client, $"{Page}?month={Uri.EscapeDataString(month)}");
    }

    [Fact]
    public async Task The_report_is_for_the_residents_of_the_unit_only()
    {
        await using var world = await SettingsWorld.Create();
        var (three, four, _) = await Azar(world);
        var client = await Resident(world, Owner);

        foreach (var address in new[]
                 {
                     $"{Page}?unit={four}", $"{Page}?month=1405-09&unit={four}", $"{Page}?unit=999", $"{Page}?unit=", $"{Page}?unit=a",
                 })
        {
            await NotFound(client, address);
        }

        var visitor = await world.App.Client().GetAsync($"{Page}?unit={three}");
        Assert.StartsWith("/sign-in", TestApp.PathOf(visitor.Headers.Location));
        Assert.Equal(HttpStatusCode.Forbidden, (await world.Manager.GetAsync(Page)).StatusCode);
    }

    // The old tenant of a unit who still holds another one; without one they cannot sign in.
    [Fact]
    public async Task A_former_tenant_with_another_unit_gets_no_report_of_the_one_they_left()
    {
        await using var world = await SettingsWorld.Create();
        var left = await Rented(world, "1405/09/01");
        await Spend(world, "آب", "1000", "1405/09/10");
        await Spend(world, "سایر", "77", "1405/09/11", unit: left);
        await world.Change($"/manager/units/{left}/change-tenant", "1405/09/20", NextName, Next);
        var own = await world.Unit("8", TenantName, Tenant);
        await ClosedWorld.Close(world);
        var client = await Resident(world, Tenant);

        await NotFound(client, $"{Page}?unit={left}");
        var html = await Get(client, Page);

        Assert.Contains("واحد ۸", html);
        Assert.Equal(["آب ۱٬۰۰۰ ریال ۱۴۰۵/۰۹/۱۰ · ماهانه · پرداخت‌نشده بدون قبض سهم شما: ندارد"], Rows(html));
        // The new tenant starts at zero on the day of the handover and sees nothing from before.
        var after = await Get(await Resident(world, Next), Page);
        Assert.Contains("شروع حساب شما در ۱۴۰۵/۰۹/۲۰ ۰ ریال تسویه سهم شما از هزینه‌ها ۰ ریال پرداخت‌های شما ۰ ریال", Cards(after)[0]);
        Assert.DoesNotContain("۷۷", after);
        Assert.NotEqual(own, left);
    }

    [Fact]
    public async Task One_account_that_was_not_theirs_has_a_sentence_beside_the_other()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world, "1405/09/01");
        await Spend(world, "آب", "1000", "1405/09/10");
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/02", noNew: true);
        await ClosedWorld.Close(world);

        var html = await Get(await Resident(world, Owner), Page);

        Assert.Equal("حساب ماهانه در آذر ۱۴۰۵ این حساب به نام شما نبود.", Cards(html)[0]);
        Assert.StartsWith("حساب عمرانی مانده در پایان آبان ۱۴۰۵", Cards(html)[1]);
        Assert.Contains("سهم شما: ندارد", Assert.Single(Rows(html)));
    }

    [Fact]
    public async Task With_several_units_the_chosen_one_has_its_own_report()
    {
        await using var world = await SettingsWorld.Create();
        var five = await world.Unit("5");
        var nine = await world.Unit("9");
        await Spend(world, "تلفن", "100000", "1405/09/11", unit: five);
        await Spend(world, "تلفن", "200000", "1405/09/12", unit: nine);
        await ClosedWorld.Close(world);
        var client = await Resident(world, Owner);

        var first = await Get(client, Page);
        var chosen = await Get(client, $"{Page}?unit={nine}");

        Assert.Equal("جمع این هزینه‌ها ۱۰۰٬۰۰۰ ریال", Total(first));
        Assert.Equal("جمع این هزینه‌ها ۲۰۰٬۰۰۰ ریال", Total(chosen));
        Assert.Contains($"href=\"/units?unit={nine}\" aria-label=\"واحد ۹، تغییر واحد\"", chosen);
        Assert.DoesNotContain("۱۰۰٬۰۰۰", chosen);
    }

    [Fact]
    public async Task Later_entries_and_paying_an_old_bill_change_no_balance()
    {
        await using var world = await SettingsWorld.Create();
        var (three, _, _) = await Azar(world);
        var client = await Resident(world, Owner);
        var before = await Get(client, Page);

        await Spend(world, "آب", "1200000", "1405/10/02");
        await Pay(world, three, "90000", "1405/10/03");
        var later = await Get(client, Page);

        Assert.Equal(Cards(before), Cards(later));
        Assert.Equal(Rows(before), Rows(later));
        Assert.Contains("۱۲٬۷۳۰٬۰۰۰ ریال کسری", Fund(later));

        await world.InDatabase(database => database.Expenses.Where(expense => expense.Description == "تعمیر شیر آب")
            .ExecuteUpdateAsync(set => set.SetProperty(expense => expense.Paid, true)));
        var paid = await Get(client, Page);

        Assert.Equal(Cards(before), Cards(paid));
        Assert.Equal("سایر · تعمیر شیر آب · فقط واحد شما ۶۴۰٬۰۰۰ ریال ۱۴۰۵/۰۹/۲۱ · ماهانه · پرداخت‌شده بدون قبض سهم شما: ۶۴۰٬۰۰۰ ریال",
            Rows(paid)[1]);
        Assert.Equal(Rows(before).Where((_, index) => index != 1), Rows(paid).Where((_, index) => index != 1));
        Assert.Contains("۱۳٬۳۷۰٬۰۰۰ ریال کسری", Fund(paid));
        Assert.Contains("آماده شد: ۱۴۰۵/۱۰/۰۶", Text(paid));
    }

    [Fact]
    public async Task A_reopened_month_has_no_report_until_it_is_closed_again_with_the_corrected_figures()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        await Spend(world, "آب", "1000", "1405/09/10");
        await ClosedWorld.Close(world);
        var client = await Resident(world, Owner);
        Assert.Contains("مانده در پایان آذر ۱۴۰۵ ۱٬۰۰۰ ریال بدهکار", Cards(await Get(client, Page))[0]);

        await ClosedWorld.Reopen(world);
        await NotFound(client, $"{Page}?month=1405-09");
        Assert.Contains(None, await Get(client, Page));
        Assert.DoesNotContain("گزارش", await Get(client, "/"));

        await Pay(world, unit, "400", "1405/09/12");
        world.Clock.Advance(TimeSpan.FromHours(20));
        await ClosedWorld.Close(world);
        var html = await Get(await Resident(world, Owner), $"{Page}?month=1405-09");

        Assert.Contains("پرداخت‌های شما ۱۴۰۵/۰۹/۱۲ · از بدهی کم شد ۴۰۰ ریال مانده در پایان آذر ۱۴۰۵ ۶۰۰ ریال بدهکار", Cards(html)[0]);
        Assert.Contains("به‌روز شد: ۱۴۰۵/۱۰/۰۷", Text(html));
        Assert.DoesNotContain("آماده شد", html);
    }

    [Fact]
    public async Task A_bill_opened_from_the_report_leads_back_to_its_month_and_unit()
    {
        await using var world = await SettingsWorld.Create();
        var five = await world.Unit("5");
        await world.Unit("9");
        await Spend(world, "آب", "4800000", "1405/09/10");
        await Spend(world, "سایر", "77", "1405/09/11", unit: five);
        await world.InDatabase(database => database.Expenses.Where(expense => expense.Id == 1)
            .ExecuteUpdateAsync(set => set.SetProperty(expense => expense.Bill, "invented-1.pdf")));
        await ClosedWorld.Close(world);
        var client = await Resident(world, Owner);
        var bill = $"/building/bill/1?unit={five}&from=report";

        var html = await Get(client, $"{Page}?unit={five}");
        Assert.Contains($"<a class=\"list-row entry\" href=\"{bill}\">", html);
        Assert.Contains("دیدن قبض ‹ سهم شما: ۲٬۴۰۰٬۰۰۰ ریال", Rows(html)[1]);
        Assert.Contains("href=\"/building/bill/1?from=report\"", await Get(client, Page));

        // The file is missing, so the page has the button of its error too.
        var back = $"/report?month=1405-09&unit={five}";
        var page = await Get(client, bill);
        Assert.Contains($"<a href=\"{back}\">→ بازگشت</a>", page);
        Assert.Contains($"<a class=\"button primary\" href=\"{back}\">بازگشت به گزارش</a>", page);
        Assert.Contains("<a href=\"/report?month=1405-09\">→ بازگشت</a>", await Get(client, "/building/bill/1?from=report"));
        foreach (var other in new[] { $"/building/bill/1?unit={five}", $"/building/bill/1?unit={five}&from=elsewhere" })
        {
            Assert.Contains($"<a href=\"/building?month=1405-09&unit={five}\">→ بازگشت</a>", await Get(client, other));
        }

        // From where it was opened does not change who may see it.
        await NotFound(client, "/building/bill/1?unit=999&from=report");
        await NotFound(client, $"/building/bill/2?unit={five}&from=report");

        await ClosedWorld.Reopen(world);
        var open = await Get(client, bill);
        Assert.Contains($"<a href=\"/building?month=1405-09&unit={five}\">→ بازگشت</a>", open);
        Assert.Contains(">بازگشت به ساختمان</a>", open);
    }

    [Fact]
    public async Task Home_leads_to_the_newest_report_which_is_new_for_fourteen_days()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("5");
        var nine = await world.Unit("9");
        await ClosedWorld.Close(world);

        var html = await Get(await Resident(world, Owner), "/");
        Assert.Equal("گزارش تازه: آذر ۱۴۰۵ آماده شد: ۱۴۰۵/۱۰/۰۶ دیدن ‹", HomeRow(html, "/report"));
        // Between the balances and the way to pay.
        Assert.InRange(html.IndexOf("href=\"/report\"", StringComparison.Ordinal),
            html.LastIndexOf("class=\"card balance\"", StringComparison.Ordinal),
            html.IndexOf("class=\"card instructions\"", StringComparison.Ordinal));

        world.Clock.Advance(TimeSpan.FromDays(14));
        html = await Get(await Resident(world, Owner), $"/?unit={nine}");
        Assert.Equal("گزارش تازه: آذر ۱۴۰۵ آماده شد: ۱۴۰۵/۱۰/۰۶ دیدن ‹", HomeRow(html, $"/report?unit={nine}"));

        world.Clock.Advance(TimeSpan.FromDays(1));
        html = await Get(await Resident(world, Owner), "/");
        Assert.Equal("گزارش آذر ۱۴۰۵ آماده شد: ۱۴۰۵/۱۰/۰۶ دیدن ‹", HomeRow(html, "/report"));
    }

    [Fact]
    public async Task Home_follows_the_closing_and_reopening_of_months()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await Later(world, 30);
        await ClosedWorld.Close(world, 10);
        Assert.Equal("گزارش تازه: دی ۱۴۰۵ آماده شد: ۱۴۰۵/۱۱/۰۶ دیدن ‹", await Row());

        await ClosedWorld.Reopen(world);
        Assert.Equal("گزارش تازه: آذر ۱۴۰۵ آماده شد: ۱۴۰۵/۱۱/۰۶ دیدن ‹", await Row());

        world.Clock.Advance(TimeSpan.FromDays(3));
        await ClosedWorld.Close(world, 10);
        Assert.Equal("گزارش تازه: دی ۱۴۰۵ به‌روز شد: ۱۴۰۵/۱۱/۰۹ دیدن ‹", await Row());

        async Task<string> Row() => HomeRow(await Get(await Resident(world, Owner), "/"), "/report");
    }

    private static string HomeRow(string html, string address) => Text(Regex.Match(html,
        $"(?s)<a class=\"list-row\" href=\"{Regex.Escape(address)}\">.*?</a>").Value);

    [Fact]
    public async Task A_manager_who_holds_no_unit_now_is_told_so()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("2", "مدیر نمونه", TestApp.Manager);
        await world.Change($"/manager/units/{unit}/change-owner", "1405/10/05", NextName, Next);
        await ClosedWorld.Close(world);
        var client = world.App.Client();
        await TestApp.SignIn(client, TestApp.Manager, TestApp.Password);

        var html = await Get(client, Page);

        Assert.Contains("<h1>گزارش ماهانه</h1>", html);
        Assert.Contains("<p>واحدی به نام شما ثبت نیست</p>", html);
        Assert.DoesNotContain("ریال", html);
        await NotFound(client, $"{Page}?unit={unit}");
    }

    [Fact]
    public async Task A_report_that_cannot_be_read_offers_to_try_again()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        await ClosedWorld.Close(world);
        var client = await Resident(world, Owner);
        await world.InDatabase(database => database.Database.ExecuteSqlRawAsync("DROP TABLE ExpenseCategories"));

        var html = await Get(client, $"{Page}?unit={unit}");

        Assert.Contains("<h1>گزارش ماهانه</h1>", html);
        Assert.Contains("گزارش دریافت نشد. دوباره تلاش کنید.", html);
        Assert.Contains($"<a class=\"button primary\" href=\"{Page}?unit={unit}\">تلاش دوباره</a>", html);
        Assert.DoesNotContain("class=\"report\"", html);
    }

    // The month is reopened, corrected and closed again between any two reads of one page.
    [Fact]
    public async Task A_page_never_mixes_the_figures_from_before_and_after_a_correction()
    {
        var before = new BeforeRead();
        await using var world = await SettingsWorld.Create(before.AddTo);
        var unit = await world.Unit("1");
        await ClosedWorld.Close(world);
        var holding = await world.Holding(unit, AccountKind.Monthly);
        var client = await Resident(world, Owner);

        var corrections = 0;
        for (var read = 1; ; read++)
        {
            before.Make(read, async () =>
            {
                await ClosedWorld.Reopen(world);
                await world.InDatabase(async database =>
                {
                    database.Payments.Add(new()
                    {
                        UnitId = unit, HoldingId = holding, Date = Day(9, 10), Amount = 1, Token = Guid.NewGuid(),
                    });
                    return await database.SaveChangesAsync();
                });
                await ClosedWorld.Close(world);
            });
            var html = await Get(client, Page);
            if (!before.Made)
            {
                break;
            }

            corrections++;
            // Each correction adds one rial: the payments, the end balance and the fund are the same number.
            var paid = Regex.Match(Cards(html)[0], "([۰-۹]+) ریال مانده در پایان آذر ۱۴۰۵ ([۰-۹]+) ریال");
            var fund = Regex.Match(Fund(html), "\\) ([۰-۹]+) ریال").Groups[1].Value;
            Assert.Equal((read, fund, fund), (read, paid.Groups[1].Value, paid.Groups[2].Value));
            var all = Digits.ToPersian($"{corrections}");
            var none = Digits.ToPersian($"{corrections - 1}");
            Assert.True(fund == all || fund == none, $"{fund} before read {read}");
            Assert.Contains(fund == "۰" ? "آماده شد" : "به‌روز شد", html);
        }

        Assert.True(corrections > 10, $"Only {corrections} reads");
    }

    /// <summary>Makes a change just before the nth read of the next request.</summary>
    internal sealed class BeforeRead : DbCommandInterceptor
    {
        private Func<Task>? change;
        private int left;

        public bool Made { get; private set; }

        public void AddTo(IServiceCollection services) =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(this));

        public void Make(int read, Func<Task> next) => (left, change, Made) = (read, next, false);

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            if (change is { } next && --left == 0)
            {
                change = null;
                Task.Run(next).GetAwaiter().GetResult();
                Made = true;
            }

            return result;
        }
    }

    private static async Task<string> Get(HttpClient client, string address)
    {
        var response = await client.GetAsync(address);
        Assert.Equal((address, HttpStatusCode.OK), (address, response.StatusCode));
        return await TestApp.Read(response);
    }

    private static List<string> Cards(string html) =>
    [
        .. Regex.Matches(html, "(?s)<section class=\"card statement\".*?</section>").Select(card => Text(card.Value)),
    ];

    private static List<string> Rows(string html) =>
    [
        .. Regex.Matches(html, "(?s)<li>\\s*<(a|div) class=\"list-row entry\"[^>]*>(.*?)</\\1>\\s*</li>")
            .Select(row => Text(row.Groups[2].Value)),
    ];

    private static List<(string, bool, string)> Months(string html) =>
    [
        .. Regex.Matches(html, "<option value=\"([^\"]*)\"( selected[^>]*)?>(.*?)</option>")
            .Select(option => (option.Groups[1].Value, option.Groups[2].Success, option.Groups[3].Value)),
    ];

    private static string Fund(string html) =>
        Text(Regex.Match(html, "(?s)<section class=\"card fund\".*?</section>").Value);

    private static string Total(string html) =>
        Text(Regex.Match(html, "(?s)<div class=\"card month-total\".*?</dl>").Value);

    private static string Text(string html) =>
        Regex.Replace(Regex.Replace(html, "<[^>]*>", " "), @"\s+", " ").Trim();
}
