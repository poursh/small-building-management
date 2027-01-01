using System.Net;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// The opening balances once Azar 1405 is closed: docs/design/issue-77/notes.md. All names and amounts are
// invented. The clock of these tests stands at 1405/10/06.
public class ClosedMonthOpeningTests
{
    private const string Closed = "<p>آذر ۱۴۰۵ بسته است و این مانده‌ها تغییر نمی‌کند. برای تغییر، اول ماه‌ها را تا آذر ۱۴۰۵ بازگشایی کنید.</p>";

    [Fact]
    public async Task They_are_shown_without_fields()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.SaveBalances("12000", (await world.Holding(unit, AccountKind.Monthly), "150", "owes"),
            (await world.Holding(unit, AccountKind.Project), "70", "credit"));
        await ClosedWorld.Close(world);

        var html = await world.Page(Balances);

        Assert.Contains(Closed, html);
        Assert.Contains("<a href=\"/manager/settings/months\">رفتن به «بستن ماه‌ها»</a>", html);
        Assert.Contains("مانده هر واحد در پایان آبان ۱۴۰۵، به نام کسی که آن روز حساب را داشته است.", html);
        Assert.Contains("<dt>موجودی اول صندوق</dt>", html);
        Assert.Contains("<dd>۱۲٬۰۰۰ ریال</dd>", html);
        Assert.Contains($"<dt>ماهانه · <bdi>{OwnerName}</bdi> (مالک)</dt>", html);
        Assert.Contains("<dd class=\"owes\"><span class=\"whole\">۱۵۰ ریال بدهکار</span></dd>", html);
        Assert.Contains("<dd class=\"credit\"><span class=\"whole\">۷۰ ریال بستانکار</span></dd>", html);
        Assert.DoesNotContain("<form", html);
        Assert.DoesNotContain("<input", html);
    }

    [Fact]
    public async Task A_form_opened_before_closing_is_refused_and_keeps_what_is_typed()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var monthly = await world.Holding(unit, AccountKind.Monthly);
        var form = await world.Manager.GetStringAsync(Balances);
        await ClosedWorld.Close(world);

        var response = await TestApp.Post(world.Manager, Balances, form, BalanceFields("900", (monthly, "150", "owes")));
        var html = await TestApp.Read(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Matches("role=\"alert\" tabindex=\"-1\" autofocus>\\s*<p>مانده‌ها ذخیره نشد. آذر ۱۴۰۵ بسته است.</p>\\s*"
            + "<p>اول ماه‌ها را تا آذر ۱۴۰۵ در «بستن ماه‌ها» بازگشایی کنید، سپس دوباره ذخیره کنید.</p>", html);
        Assert.Contains("value=\"900\"", html);
        Assert.Contains("value=\"150\"", html);
        Assert.Contains(">ذخیره مانده‌ها</button>", html);
        Assert.Empty(await world.Stored());
        Assert.Null(await world.InDatabase(database =>
            Task.FromResult(database.Value(BuildingSettings.OpeningFundKey))));

        await ClosedWorld.Reopen(world);
        await TestApp.Post(world.Manager, Balances, form, BalanceFields("900", (monthly, "150", "owes")));
        Assert.Equal([(monthly, -150L)], await world.Stored());
    }

    [Fact]
    public async Task A_month_closed_while_they_are_being_saved_still_refuses_them()
    {
        await using var world = await SettingsWorld.Create();
        var monthly = await world.Holding(await world.Unit("3"), AccountKind.Monthly);
        var form = await world.Manager.GetStringAsync(Balances);

        var response = await ClosedWorld.CloseDuring(world,
            () => TestApp.Post(world.Manager, Balances, form, BalanceFields("900", (monthly, "150", "owes"))));

        Assert.Contains("مانده‌ها ذخیره نشد. آذر ۱۴۰۵ بسته است.", await TestApp.Read(response));
        Assert.Empty(await world.Stored());
    }

    [Fact]
    public async Task The_same_form_saved_before_closing_is_saved()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var monthly = await world.Holding(unit, AccountKind.Monthly);
        var form = await world.Manager.GetStringAsync(Balances);
        var fields = BalanceFields("900", (monthly, "150", "owes"));
        await TestApp.Post(world.Manager, Balances, form, new(fields));
        await ClosedWorld.Close(world);

        var same = await TestApp.Post(world.Manager, Balances, form, new(fields));
        fields["Input.Fund"] = "901";
        var other = await TestApp.Post(world.Manager, Balances, form, fields);

        Assert.Equal($"{Balances}?saved=true", TestApp.PathOf(same.Headers.Location));
        Assert.Contains("مانده‌ها ذخیره نشد.", await TestApp.Read(other));
    }

    [Fact]
    public async Task Settings_say_that_they_were_never_saved_and_no_longer_ask_for_them()
    {
        await using var world = await SettingsWorld.Create();
        Assert.Contains("دو مورد هنوز کامل نشده است.", await world.Page("/manager/settings"));
        await ClosedWorld.Close(world);

        var html = await world.Page("/manager/settings");

        Assert.Contains("ثبت نشده · آذر ۱۴۰۵ بسته است", html);
        Assert.Contains("یک مورد هنوز کامل نشده است.", html);
    }
}
