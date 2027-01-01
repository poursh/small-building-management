using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// Payments and the changes of holder, and the balances on their screens:
// docs/design/issue-15/notes.md. All names, numbers and amounts are invented.
public class PaymentHolderTests
{
    private const string Impossible = "برگرداندن ممکن نیست.";

    private static string Units(int unit) => $"/manager/units/{unit}";

    private static string Refused(string name) =>
        $"{name} برای حساب ماهانه پرداخت ثبت‌شده دارد و با این تاریخ دوره‌ای برایش نمی‌ماند.";

    [Fact]
    public async Task A_tenant_cannot_take_the_owners_period_that_has_a_payment()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await Pay(world, unit, date: "1405/09/05");
        var newest = await Pay(world, unit, date: "1405/09/20");
        var holdings = await Periods(world);

        var html = WebUtility.HtmlDecode(
            await world.Review($"{Units(unit)}/tenant", "1405/09/01", TenantName, Tenant));

        Assert.Contains(
            $"{Refused(OwnerName)} تاریخ باید پس از ۱۴۰۵/۰۹/۰۱ باشد، یا اول آن پرداخت را لغو کنید.", html);
        Assert.Contains($"href=\"{List}/{newest}\">دیدن پرداخت ۱۴۰۵/۰۹/۲۰</a>", html);
        Assert.DoesNotContain(">ثبت مستأجر</button>", html);
        Assert.Equal(holdings, await Periods(world));
    }

    [Fact]
    public async Task A_payment_added_after_the_confirmation_still_blocks_the_save()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var confirm = await world.Review($"{Units(unit)}/tenant", "1405/09/01", TenantName, Tenant);
        await Pay(world, unit);

        var response = await world.Save($"{Units(unit)}/tenant", confirm);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(Refused(OwnerName), await TestApp.Read(response));
        Assert.Equal(2, (await Periods(world)).Count);
    }

    [Fact]
    public async Task A_date_that_keeps_the_period_is_allowed_and_the_payment_stays()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await Pay(world, unit, date: "1405/10/05");
        var owners = (await Stored(world))[0].HoldingId;

        await world.Change($"{Units(unit)}/tenant", "1405/10/02", TenantName, Tenant);

        var tenant = await Person(world, Tenant);
        Assert.Contains(await Periods(world), period => (period.Item2, period.Item3) == (tenant, Day(10, 2)));
        Assert.Equal(owners, (await Stored(world))[0].HoldingId);
    }

    [Fact]
    public async Task A_correction_of_the_date_cannot_remove_a_period_with_a_payment()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        await Pay(world, unit, date: "1405/09/10");
        var holdings = await Periods(world);

        var html = WebUtility.HtmlDecode(
            await world.Review($"{Units(unit)}/correct-tenant", "1405/09/01"));

        Assert.Contains(
            $"{Refused(OwnerName)} تاریخ باید پس از ۱۴۰۵/۰۹/۰۱ باشد، یا اول آن پرداخت را لغو کنید.", html);
        Assert.Contains("دیدن پرداخت ۱۴۰۵/۰۹/۱۰", html);
        Assert.DoesNotContain(">ثبت اصلاح</button>", html);
        Assert.Equal(holdings, await Periods(world));
    }

    [Fact]
    public async Task A_tenant_with_a_payment_cannot_be_undone()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        var id = await Pay(world, unit);
        var holdings = await Periods(world);

        var html = WebUtility.HtmlDecode(await world.ReviewUndo($"{Units(unit)}/correct-tenant"));

        Assert.Contains(Impossible, html);
        Assert.Contains(
            $"برای حساب ماهانه واحد ۳ به نام <bdi>{TenantName}</bdi> پرداخت ثبت شده است. اول آن پرداخت را لغو کنید، سپس دوباره برگردانید.",
            html);
        Assert.Contains($"href=\"{List}/{id}\">دیدن پرداخت ۱۴۰۵/۱۰/۰۶</a>", html);
        Assert.DoesNotContain(">برگرداندن</button>", html);
        Assert.Equal(holdings, await Periods(world));
    }

    [Fact]
    public async Task A_new_owner_with_a_project_payment_cannot_be_undone()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Change($"{Units(unit)}/change-owner", "1405/10/02", NextName, Next);
        await Pay(world, unit, kind: "project");

        var html = WebUtility.HtmlDecode(await world.ReviewUndo($"{Units(unit)}/correct-owner"));

        Assert.Contains(Impossible, html);
        Assert.Contains($"برای حساب عمرانی واحد ۳ به نام <bdi>{NextName}</bdi> پرداخت ثبت شده است.", html);
    }

    [Fact]
    public async Task An_owner_date_moved_past_a_period_with_a_payment_names_the_day_it_must_come_before()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Change($"{Units(unit)}/change-owner", "1405/10/01", NextName, Next);
        await world.Change($"{Units(unit)}/tenant", "1405/10/03", TenantName, Tenant);
        await Pay(world, unit, date: "1405/10/01");
        var holdings = await Periods(world);

        var html = WebUtility.HtmlDecode(await world.Review($"{Units(unit)}/correct-owner", "1405/10/04"));

        Assert.Contains(
            $"{Refused(NextName)} تاریخ باید پیش از ۱۴۰۵/۱۰/۰۳ باشد، یا اول آن پرداخت را لغو کنید.</p>", html);
        Assert.Contains("دیدن پرداخت ۱۴۰۵/۱۰/۰۱", html);
        Assert.Equal(holdings, await Periods(world));
    }

    [Fact]
    public async Task A_departure_date_moved_past_a_period_with_a_payment_names_the_day_it_must_come_before()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        await world.Change($"{Units(unit)}/change-tenant", "1405/10/03", noNew: true);
        await world.Change($"{Units(unit)}/change-owner", "1405/10/05", NextName, Next);
        await Pay(world, unit, date: "1405/10/04", phone: Owner);
        var holdings = await Periods(world);

        var html = WebUtility.HtmlDecode(await world.Review($"{Units(unit)}/correct-tenant", "1405/10/06"));

        Assert.Contains(
            $"{Refused(OwnerName)} تاریخ باید پیش از ۱۴۰۵/۱۰/۰۵ باشد، یا اول آن پرداخت را لغو کنید.</p>", html);
        Assert.Equal(holdings, await Periods(world));
    }

    [Fact]
    public async Task With_no_new_tenant_the_confirmation_says_who_has_the_account()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        await Pay(world, unit);
        var address = $"{Units(unit)}/change-tenant";

        var confirm = WebUtility.HtmlDecode(await world.Review(address, "1405/10/06", noNew: true));
        var other = WebUtility.HtmlDecode(await world.Review(address, "1405/10/06", NextName, Next));

        var line = $"<li>حساب ماهانه واحد ۳ از این تاریخ به نام <bdi>{OwnerName}</bdi> (مالک) است.</li>";
        Assert.Contains(line, confirm);
        Assert.True(confirm.IndexOf("نزد خودش می‌ماند.", StringComparison.Ordinal)
            < confirm.IndexOf(line, StringComparison.Ordinal));
        Assert.DoesNotContain("(مالک) است.", other);
    }

    [Fact]
    public async Task A_cancelled_payment_does_not_block_and_keeps_its_payer()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        var id = await Pay(world, unit);
        await Cancel(world, id);
        var address = $"{Units(unit)}/correct-tenant";

        var response = await world.Save(address, await world.ReviewUndo(address));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(2, (await Periods(world)).Count);
        Assert.Contains($"واحد ۳ · <bdi>{TenantName}</bdi>", await world.Page(List));
        Assert.Contains($"واحد ۳ · <bdi>{TenantName}</bdi> (مستأجر)", await world.Page($"{List}/{id}"));
    }

    [Fact]
    public async Task A_corrected_person_takes_the_payments_with_them()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        await Pay(world, unit);
        var address = $"{Units(unit)}/correct-tenant";

        await world.Change(address, "1405/10/02", NextName, Next);

        Assert.Contains($"واحد ۳ · <bdi>{NextName}</bdi>", await world.Page(List));
    }

    [Theory]
    [InlineData("1405/10/06", "مالک")]
    [InlineData("1405/10/04", "مالک")]
    [InlineData("1405/10/03", "مستأجر")]
    public async Task A_tenant_who_bought_the_unit_is_named_by_the_role_on_the_payment_date(string date, string role)
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        await SellToTenant(world, unit, "1405/10/04");

        var form = WebUtility.HtmlDecode(await Show(world, Fields(unit, date: date)));
        var id = await Pay(world, unit, date: date);
        var detail = await world.Page($"{List}/{id}");
        var cancel = await world.Page($"{List}/{id}/cancel");
        var correct = await world.Page($"{List}/{id}/correct");

        Assert.Contains($">{TenantName} ({role})</option>", form);
        Assert.Contains($"<bdi>{TenantName}</bdi> ({role})", detail);
        Assert.Contains($"<bdi>{TenantName}</bdi> ({role})", cancel);
        Assert.Contains($">{TenantName} ({role})</option>", correct);
    }

    // The period began as a tenancy and ended as the owner's own; after the sale it is named as that.
    [Fact]
    public async Task A_tenant_who_bought_and_sold_again_is_a_former_owner()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        await SellToTenant(world, unit, "1405/10/03");
        await world.Change($"{Units(unit)}/change-owner", "1405/10/05", NextName, Next);

        var form = WebUtility.HtmlDecode(await Show(world, Fields(unit)));
        var id = await Pay(world, unit, phone: Tenant);

        Assert.Contains($">{TenantName} (مالک پیشین)</option>", form);
        Assert.Contains($"<bdi>{TenantName}</bdi> (مالک)", await world.Page($"{List}/{id}"));
    }

    [Fact]
    public async Task The_unit_page_shows_the_balances_of_a_rented_unit()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.SaveBalances("0",
            (await world.Holding(unit, AccountKind.Monthly), "400", "owes"),
            (await world.Holding(unit, AccountKind.Project), "70", "credit"));
        await world.Change($"{Units(unit)}/tenant", "1405/10/02", TenantName, Tenant);
        await Pay(world, unit, "250");

        var html = await world.Page(Units(unit));

        var owner = Card(html, "owner");
        Assert.Matches("مانده عمرانی</dt>\\s*<dd[^>]*><span class=\"whole\">۷۰ ریال بستانکار</span></dd>", owner);
        Assert.Matches("مانده ماهانه قبلی</dt>\\s*<dd[^>]*><span class=\"whole\">۴۰۰ ریال بدهکار</span></dd>", owner);
        Assert.Matches("مانده ماهانه</dt>\\s*<dd[^>]*><span class=\"whole\">۲۵۰ ریال بستانکار</span></dd>", Card(html, "tenant"));
    }

    [Fact]
    public async Task The_owner_of_an_occupied_unit_has_both_balances_and_no_old_one()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");

        var owner = Card(await world.Page(Units(unit)), "owner");

        Assert.Matches("مانده ماهانه</dt>\\s*<dd[^>]*><span class=\"whole\">۰ ریال تسویه</span></dd>", owner);
        Assert.Matches("مانده عمرانی</dt>\\s*<dd[^>]*><span class=\"whole\">۰ ریال تسویه</span></dd>", owner);
        Assert.DoesNotContain("قبلی", owner);
    }

    [Fact]
    public async Task Former_holders_have_a_row_for_each_account_with_their_balance()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        await Pay(world, unit, "30");
        await world.Change($"{Units(unit)}/change-tenant", "1405/10/06", NextName, Next);
        await world.Change($"{Units(unit)}/change-owner", "1405/10/06", "امید فرضی", "09120000014");

        var html = await world.Page(Units(unit));

        var former = html[html.IndexOf("پیشین‌ها</h2>", StringComparison.Ordinal)..];
        Assert.Matches(
            $"<bdi>{TenantName}</bdi></strong>\\s*<span class=\"detail\">مستأجر تا ۱۴۰۵/۱۰/۰۵</span>\\s*</span>\\s*"
                + "<span class=\"amount\">\\s*<strong>۳۰ ریال</strong>\\s*<span class=\"detail[^\"]*\">بستانکار</span>",
            former);
        Assert.Contains("مالک تا ۱۴۰۵/۱۰/۰۵ · ماهانه", former);
        Assert.Contains("مالک تا ۱۴۰۵/۱۰/۰۵ · عمرانی", former);
    }

    [Fact]
    public async Task A_change_of_tenant_shows_the_balances_as_they_will_be()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields(amount: "500", date: "1405/10/05"));
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields(amount: "200", date: "1405/10/03"));
        var address = $"{Units(unit)}/change-tenant";

        var form = await world.Page(address);
        var confirm = WebUtility.HtmlDecode(await world.Review(address, "1405/10/04", NextName, Next));

        Assert.Matches("مانده ماهانه</dt>\\s*<dd[^>]*><span class=\"whole\">۷۰۰ ریال بدهکار</span></dd>", form);
        var card = Card(confirm, "after");
        Assert.Contains("مانده ماهانه پس از ثبت", card);
        Assert.Matches($"<bdi>{TenantName}</bdi></dt>\\s*<dd[^>]*><span class=\"whole\">۲۰۰ ریال بدهکار</span></dd>", card);
        Assert.Matches($"<bdi>{NextName}</bdi></dt>\\s*<dd[^>]*><span class=\"whole\">۵۰۰ ریال بدهکار</span></dd>", card);
        Assert.Contains($"بدهی <bdi>{TenantName}</bdi> نزد خودش می‌ماند.", confirm);
        Assert.DoesNotContain("با مانده صفر", confirm);
        Assert.True(confirm.IndexOf("می‌رود", StringComparison.Ordinal)
            < confirm.IndexOf("پس از ثبت", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("100", "بستانکاری")]
    [InlineData("", null)]
    public async Task The_first_line_follows_the_balance_that_stays(string paid, string? word)
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        if (paid.Length > 0)
        {
            await Pay(world, unit, paid);
        }

        var confirm = WebUtility.HtmlDecode(
            await world.Review($"{Units(unit)}/change-tenant", "1405/10/06", noNew: true));

        Assert.Matches($"<bdi>{OwnerName}</bdi></dt>\\s*<dd[^>]*><span class=\"whole\">۰ ریال تسویه</span></dd>", Card(confirm, "after"));
        Assert.Equal(word is not null, confirm.Contains("نزد خودش می‌ماند."));
        if (word is not null)
        {
            Assert.Contains($"{word} <bdi>{TenantName}</bdi> نزد خودش می‌ماند.", confirm);
        }
    }

    [Fact]
    public async Task A_change_of_owner_shows_the_project_balance_and_the_monthly_one_when_held()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await Pay(world, unit, "40", kind: "project");
        var address = $"{Units(unit)}/change-owner";

        var form = await world.Page(address);
        var confirm = WebUtility.HtmlDecode(await world.Review(address, "1405/10/06", NextName, Next));

        Assert.Matches("مانده عمرانی</dt>\\s*<dd[^>]*><span class=\"whole\">۴۰ ریال بستانکار</span></dd>", form);
        Assert.Matches("مانده ماهانه</dt>\\s*<dd[^>]*><span class=\"whole\">۰ ریال تسویه</span></dd>", form);
        Assert.Contains("مانده عمرانی پس از ثبت", confirm);
        Assert.Contains("مانده ماهانه پس از ثبت", confirm);
        Assert.Contains($"بستانکاری <bdi>{OwnerName}</bdi> نزد خودش می‌ماند.", confirm);
    }

    [Fact]
    public async Task Adding_a_tenant_shows_what_stays_with_the_owner()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.SaveBalances("0", (await world.Holding(unit, AccountKind.Monthly), "400", "owes"));

        var confirm = WebUtility.HtmlDecode(
            await world.Review($"{Units(unit)}/tenant", "1405/10/02", TenantName, Tenant));

        var card = Card(confirm, "after");
        Assert.Matches($"<bdi>{OwnerName}</bdi></dt>\\s*<dd[^>]*><span class=\"whole\">۴۰۰ ریال بدهکار</span></dd>", card);
        Assert.Matches($"<bdi>{TenantName}</bdi></dt>\\s*<dd[^>]*><span class=\"whole\">۰ ریال تسویه</span></dd>", card);
        Assert.Contains($"بدهی قبلی نزد <bdi>{OwnerName}</bdi> می‌ماند.", confirm);
        Assert.DoesNotContain("با مانده صفر", confirm);
    }

    // The tenant has an account, so the form takes no first password for them.
    private static async Task SellToTenant(SettingsWorld world, int unit, string date)
    {
        var address = $"{Units(unit)}/change-owner";
        var review = await TestApp.Submit(world.Manager, address, new()
        {
            ["Input.Date"] = date, ["Input.Name"] = TenantName, ["Input.Phone"] = Tenant, ["Input.Password"] = "",
        });
        var confirm = await review.Content.ReadAsStringAsync();
        Assert.Contains(">ثبت تغییر</button>", WebUtility.HtmlDecode(confirm));
        Assert.Equal(HttpStatusCode.Redirect, (await world.Save(address, confirm)).StatusCode);
    }

    private static string Card(string html, string name) => Regex.Match(
        WebUtility.HtmlDecode(html), $"<section class=\"[^\"]*\" aria-labelledby=\"{name}[\\w-]*\">.*?</section>",
        RegexOptions.Singleline).Value;

    private static Task<List<(int, string, DateOnly, DateOnly?)>> Periods(SettingsWorld world) =>
        world.InDatabase(async database => (await database.Holdings.OrderBy(h => h.Id).ToListAsync())
            .Select(h => (h.Id, h.PersonId, h.From, h.Until)).ToList());
}
