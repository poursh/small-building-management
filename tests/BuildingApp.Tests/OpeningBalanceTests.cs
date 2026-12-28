using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// Opening balances: docs/design/issue-11/notes.md.
public class OpeningBalanceTests
{
    private const string Summary = "ذخیره نشد. موارد زیر را درست کنید.";
    private const string Saved = "✓ مانده‌ها ذخیره شد.";
    private const string NotWhole = "فقط ریال کامل و بدون علامت منفی بنویسید.";
    private const string Minus = "بدون علامت منفی.";
    private const string NoDirection = "برای این مبلغ، بدهکار یا بستانکار را انتخاب کنید.";
    private const string NoAmount = "مبلغ را بنویسید یا «تسویه» را انتخاب کنید.";
    private const string Stale = "اطلاعات واحدها عوض شده است. صفحه را دوباره باز کنید.";
    private const AccountKind Monthly = AccountKind.Monthly;
    private const AccountKind Project = AccountKind.Project;

    [Fact]
    public async Task The_form_states_the_date_and_the_direction()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var (monthly, project) = (await world.Holding(unit, Monthly), await world.Holding(unit, Project));

        var html = await world.Page(Balances);

        foreach (var part in new[]
        {
            "<h1>مانده‌های اول دوره</h1>", "<a href=\"/manager/settings\">→ بازگشت</a>",
            "<p>مانده هر واحد در پایان آبان ۱۴۰۵، به نام کسی که آن روز حساب را داشته است.</p>",
            "<p>«بدهکار» یعنی واحد بدهی دارد (مانده منفی). «بستانکار» یعنی واحد طلب دارد. مبلغ را بدون علامت منفی بنویسید.</p>",
            ">موجودی اول صندوق (ریال)</label>", "پایان آبان ۱۴۰۵</p>", ">واحد ۳</legend>",
            $"ماهانه · به نام <bdi>{OwnerName}</bdi> (مالک)", $"عمرانی · به نام <bdi>{OwnerName}</bdi> (مالک)",
            ">ماهانه (ریال)</label>", ">عمرانی (ریال)</label>", ">وضعیت</label>", ">ذخیره مانده‌ها</button>",
            $"name=\"Input.Amounts[{monthly}]\"", $"name=\"Input.Amounts[{project}]\"",
            $"name=\"Input.Statuses[{monthly}]\"",
        })
        {
            Assert.Contains(part, html);
        }

        Assert.Matches(">تسویه</option>\\s*<option[^>]*>بدهکار</option>\\s*<option[^>]*>بستانکار</option>", html);
        Assert.Equal("", ValueOf(html, "Input.Fund"));
        Assert.Equal("", ValueOf(html, $"Input.Amounts[{monthly}]"));
        Assert.Equal("settled", Selected(html, monthly));
        Assert.DoesNotContain("<nav", html);
        Assert.DoesNotContain("aria-invalid", html);
        Assert.DoesNotContain("✓", html);
    }

    [Fact]
    public async Task Positive_and_negative_balances_and_the_fund_are_saved_and_corrected()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var (monthly, project) = (await world.Holding(unit, Monthly), await world.Holding(unit, Project));

        var response = await world.SaveBalances(
            "۱۲٬۰۰۰٬۰۰۰", (monthly, "1,250,000", "owes"), (project, "٥٠٠", "credit"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal([(monthly, -1_250_000L), (project, 500L)], await world.Stored());
        Assert.Equal(12_000_000, await Fund(world));
        var html = await world.Page(TestApp.PathOf(response.Headers.Location));
        Assert.Contains($"<div class=\"alert success\" role=\"status\">{Saved}</div>", html);
        Assert.Equal("۱۲٬۰۰۰٬۰۰۰", ValueOf(html, "Input.Fund"));
        Assert.Equal("۱٬۲۵۰٬۰۰۰", ValueOf(html, $"Input.Amounts[{monthly}]"));
        Assert.Equal("owes", Selected(html, monthly));
        Assert.Equal("۵۰۰", ValueOf(html, $"Input.Amounts[{project}]"));
        Assert.Equal("credit", Selected(html, project));

        // Entering again replaces; zero removes.
        await world.SaveBalances("۷", (monthly, "300", "credit"), (project, "۰", "settled"));

        Assert.Equal([(monthly, 300L)], await world.Stored());
        Assert.Equal(7, await Fund(world));

        await world.SaveBalances("", (monthly, "", "settled"), (project, "", "settled"));

        Assert.Empty(await world.Stored());
        Assert.Equal(0, await Fund(world));
    }

    [Fact]
    public async Task What_is_not_entered_counts_as_zero()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("3");

        Assert.Equal(0, await Fund(world));
        Assert.Empty(await world.Stored());

        var response = await world.SaveBalances("");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Empty(await world.Stored());
    }

    [Fact]
    public async Task A_balance_belongs_to_the_holder_of_the_first_of_Azar_also_after_they_left()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/01", TenantName, Tenant);
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/01", NextName, Next);
        var (monthly, project) = (await world.Holding(unit, Monthly), await world.Holding(unit, Project));

        var html = await world.Page(Balances);

        Assert.Contains($"ماهانه · به نام <bdi>{TenantName}</bdi> (مستأجر پیشین)", html);
        Assert.Contains($"عمرانی · به نام <bdi>{OwnerName}</bdi> (مالک)", html);
        Assert.DoesNotContain(NextName, html);

        await world.SaveBalances("", (monthly, "100", "owes"), (project, "200", "owes"));

        var held = await world.InDatabase(database => database.OpeningBalances
            .Join(database.Holdings, balance => balance.HoldingId, holding => holding.Id,
                (balance, holding) => new { balance.Amount, holding.PersonId })
            .Join(database.People, row => row.PersonId, person => person.Id,
                (row, person) => new { row.Amount, person.Name })
            .OrderByDescending(row => row.Amount).ToListAsync());
        Assert.Equal([(-100L, TenantName), (-200L, OwnerName)], held.Select(row => (row.Amount, row.Name)));
    }

    [Fact]
    public async Task A_former_owner_is_named_and_a_later_tenant_leaves_the_owner_as_owner()
    {
        await using var world = await SettingsWorld.Create();
        var rented = await world.Unit("3");
        var sold = await world.Unit("4");
        await world.Change($"/manager/units/{rented}/tenant", "1405/10/01", TenantName, Tenant);
        await world.Change($"/manager/units/{sold}/change-owner", "1405/10/01", NextName, Next);

        var html = await world.Page(Balances);

        // Still the owner of the unit, though the monthly account is the tenant's now.
        Assert.Matches($"(?s)واحد ۳</legend>.*?ماهانه · به نام <bdi>{OwnerName}</bdi> \\(مالک\\)", html);
        Assert.Matches($"(?s)واحد ۴</legend>.*?ماهانه · به نام <bdi>{OwnerName}</bdi> \\(مالک پیشین\\).*?"
            + $"عمرانی · به نام <bdi>{OwnerName}</bdi> \\(مالک پیشین\\)", html);
    }

    [Fact]
    public async Task Units_are_in_number_order_and_one_without_an_owner_has_no_fields()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("10");
        await UnitScreenTests.Seed(world.App, ("5", 1m));
        var bare = await world.InDatabase(database => database.Units.Where(u => u.Number == "5")
            .Select(u => u.Id).SingleAsync());

        var html = await world.Page(Balances);

        Assert.True(html.IndexOf("واحد ۵</legend>", StringComparison.Ordinal)
            < html.IndexOf("واحد ۱۰</legend>", StringComparison.Ordinal));
        Assert.Contains("مالک ثبت نشده است. برای ثبت مانده، اول مالک را ثبت کنید.", html);
        Assert.Contains($"href=\"/manager/units/{bare}/owner\">ثبت مالک واحد ۵</a>", html);
        Assert.Equal(2, Regex.Matches(html, "<select").Count);
    }

    [Fact]
    public async Task With_no_units_the_fund_can_still_be_saved()
    {
        await using var world = await SettingsWorld.Create();

        var html = await world.Page(Balances);

        Assert.Contains("هنوز واحدی ثبت نشده است", html);
        Assert.Contains("مانده واحدها پس از ثبت واحد و مالک وارد می‌شود.", html);
        Assert.Contains("href=\"/manager/units\">رفتن به واحدها</a>", html);

        var response = await world.SaveBalances("9000");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(9000, await Fund(world));
    }

    [Theory]
    [InlineData("12.5", "owes", NotWhole)]
    [InlineData("12,5", "owes", NotWhole)]
    [InlineData("abc", "owes", NotWhole)]
    [InlineData("99999999999999999999", "credit", NotWhole)]
    [InlineData("-100", "owes", Minus)]
    [InlineData("۱۰۰−", "settled", Minus)]
    [InlineData("100", "settled", NoDirection)]
    [InlineData("", "owes", NoAmount)]
    [InlineData("۰", "credit", NoAmount)]
    public async Task A_wrong_account_saves_nothing_and_keeps_what_was_typed(
        string amount, string status, string message)
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var (monthly, project) = (await world.Holding(unit, Monthly), await world.Holding(unit, Project));

        var response = await world.SaveBalances("5000", (monthly, amount, status), (project, "10", "owes"));

        var html = await TestApp.Read(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Matches($"tabindex=\"-1\" autofocus><a data-enhance-nav=\"false\" href=\"[^\"]*#(amount|status)-{monthly}\">{Summary}</a>", html);
        Assert.Contains($">{message}</p>", html);
        Assert.Single(Regex.Matches(html, "aria-invalid=\"true\""));
        Assert.Equal(amount, ValueOf(html, $"Input.Amounts[{monthly}]"));
        Assert.Equal(status, Selected(html, monthly));
        Assert.Equal("10", ValueOf(html, $"Input.Amounts[{project}]"));
        Assert.Equal("5000", ValueOf(html, "Input.Fund"));
        Assert.Empty(await world.Stored());
        Assert.Equal(0, await Fund(world));
    }

    [Theory]
    [InlineData("-1", Minus)]
    [InlineData("1.5", NotWhole)]
    public async Task The_fund_cannot_be_negative_or_a_decimal(string fund, string message)
    {
        await using var world = await SettingsWorld.Create();

        var html = await TestApp.Read(await world.SaveBalances(fund));

        Assert.Contains($"#fund\">{Summary}</a>", html);
        Assert.Contains($">{message}</p>", html);
        Assert.Equal(fund, ValueOf(html, "Input.Fund"));
        Assert.Equal(0, await Fund(world));
    }

    [Fact]
    public async Task A_form_opened_before_the_holders_changed_saves_nothing()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var monthly = await world.Holding(unit, Monthly);
        var opened = await world.Manager.GetStringAsync(Balances);
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/01", TenantName, Tenant);

        var html = await TestApp.Read(await TestApp.Post(
            world.Manager, Balances, opened, BalanceFields("5", (monthly, "100", "owes"))));

        Assert.Contains(Stale, html);
        Assert.DoesNotContain(Saved, html);
        Assert.Empty(await world.Stored());
        Assert.Equal(0, await Fund(world));
    }

    [Fact]
    public async Task Balances_that_cannot_be_read_say_so()
    {
        await using var world = await SettingsWorld.Create();
        await world.InDatabase(database => database.Database.ExecuteSqlRawAsync("DROP TABLE OpeningBalances"));

        var html = await world.Page(Balances);

        Assert.Contains("<div class=\"alert error\" role=\"alert\">مانده‌ها دریافت نشد. دوباره تلاش کنید.</div>", html);
        Assert.Contains($"href=\"{Balances}\">تلاش دوباره</a>", html);
        Assert.DoesNotContain("<form", html);
    }

    [Fact]
    public async Task A_resident_cannot_send_the_form()
    {
        await using var world = await SettingsWorld.Create();
        var page = await world.Manager.GetStringAsync(Balances);
        var resident = await world.App.SignedIn(TestApp.Resident);

        var response = await TestApp.Post(resident, Balances, page, BalanceFields("5"));

        Assert.NotEqual(HttpStatusCode.Redirect, response.StatusCode);
        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal(0, await Fund(world));
    }

    // Changing the tenant or correcting an entry can remove a period, or move its first day.

    [Fact]
    public async Task A_tenant_cannot_be_added_from_the_start_over_an_owner_with_a_balance()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var monthly = await world.Holding(unit, Monthly);
        await world.SaveBalances("", (monthly, "100", "owes"));
        var address = $"/manager/units/{unit}/tenant";

        var html = WebUtility.HtmlDecode(await world.Review(address, "1405/09/01", TenantName, Tenant));

        Assert.Contains(
            $">مانده اول دوره حساب ماهانه به نام {OwnerName} ثبت شده است. تاریخ باید پس از ۱۴۰۵/۰۹/۰۱ باشد.</p>", html);
        Assert.Contains("اگر مستأجر از آغاز ثبت‌ها در واحد بوده است: اول مانده ماهانه واحد ۳ را صفر کنید، "
            + "مستأجر را ثبت کنید و سپس مانده را دوباره وارد کنید.", html);
        Assert.Contains($"href=\"{Balances}\">مانده‌های اول دوره</a>", html);
        Assert.DoesNotContain(">ثبت مستأجر</button>", html);
        Assert.Equal([(monthly, -100L)], await world.Stored());

        // A later date leaves the balance with the owner.
        await world.Change(address, "1405/09/02", TenantName, Tenant);

        Assert.Equal(monthly, await world.Holding(unit, Monthly));
        Assert.Equal([(monthly, -100L)], await world.Stored());
    }

    [Fact]
    public async Task A_balance_entered_after_the_confirmation_still_refuses_the_save()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var monthly = await world.Holding(unit, Monthly);
        var address = $"/manager/units/{unit}/tenant";
        var confirm = await world.Review(address, "1405/09/01", TenantName, Tenant);
        await world.SaveBalances("", (monthly, "100", "owes"));

        var response = await world.Save(address, confirm);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("تاریخ باید پس از ۱۴۰۵/۰۹/۰۱ باشد.", await TestApp.Read(response));
        Assert.Equal([(monthly, -100L)], await world.Stored());
    }

    [Fact]
    public async Task A_correction_cannot_move_a_tenant_over_the_owners_balance()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var monthly = await world.Holding(unit, Monthly);
        await world.SaveBalances("", (monthly, "100", "owes"));
        await world.Change($"/manager/units/{unit}/tenant", "1405/10/01", TenantName, Tenant);

        var html = WebUtility.HtmlDecode(
            await world.Review($"/manager/units/{unit}/correct-tenant", "1405/09/01"));

        Assert.Contains($">مانده اول دوره حساب ماهانه به نام {OwnerName} ثبت شده است. "
            + "تاریخ باید پس از ۱۴۰۵/۰۹/۰۱ باشد؛ یا اول آن مانده را صفر کنید.</p>", html);
        Assert.DoesNotContain(">ثبت اصلاح</button>", html);
        Assert.Equal(monthly, await world.Holding(unit, Monthly));
    }

    [Fact]
    public async Task A_tenant_with_a_balance_cannot_be_moved_later_or_undone()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/01", TenantName, Tenant);
        var monthly = await world.Holding(unit, Monthly);
        await world.SaveBalances("", (monthly, "100", "credit"));
        var address = $"/manager/units/{unit}/correct-tenant";

        var moved = WebUtility.HtmlDecode(await world.Review(address, "1405/09/10"));
        var undo = WebUtility.HtmlDecode(await world.ReviewUndo(address));

        Assert.Contains($">مانده اول دوره حساب ماهانه به نام {TenantName} ثبت شده است. "
            + "اول آن را صفر کنید، سپس تاریخ را عوض کنید.</p>", moved);
        Assert.Contains("برگرداندن ممکن نیست.", undo);
        Assert.Contains($"مانده اول دوره حساب ماهانه واحد ۳ به نام <bdi>{TenantName}</bdi> ثبت شده است. "
            + "اول آن مانده را صفر کنید، سپس دوباره برگردانید.", undo);
        Assert.Contains($"href=\"{Balances}\">مانده‌های اول دوره</a>", undo);
        Assert.DoesNotContain(">برگرداندن</button>", undo);
        Assert.Equal(monthly, await world.Holding(unit, Monthly));
        Assert.Equal([(monthly, 100L)], await world.Stored());
    }

    [Fact]
    public async Task An_undo_confirmed_before_the_balance_was_entered_is_refused()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/01", TenantName, Tenant);
        var monthly = await world.Holding(unit, Monthly);
        var address = $"/manager/units/{unit}/correct-tenant";
        var confirm = await world.ReviewUndo(address);
        await world.SaveBalances("", (monthly, "100", "owes"));

        var response = await TestApp.Post(world.Manager, address, confirm, new() { ["Input.Step"] = "save" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("برگرداندن ممکن نیست.", await TestApp.Read(response));
        Assert.Equal(monthly, await world.Holding(unit, Monthly));
    }

    [Fact]
    public async Task The_balance_follows_a_corrected_person()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/01", TenantName, Tenant);
        var monthly = await world.Holding(unit, Monthly);
        await world.SaveBalances("", (monthly, "100", "owes"));

        await world.Change($"/manager/units/{unit}/correct-tenant", "1405/09/01", NextName, Next);

        Assert.Equal([(monthly, -100L)], await world.Stored());
        Assert.Contains($"ماهانه · به نام <bdi>{NextName}</bdi> (مستأجر)", await world.Page(Balances));
    }

    [Fact]
    public async Task The_registry_and_the_database_keep_a_period_with_a_balance()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/01", TenantName, Tenant);
        var monthly = await world.Holding(unit, Monthly);
        await world.SaveBalances("", (monthly, "100", "owes"));

        using var scope = world.App.Factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var registry = scope.ServiceProvider.GetRequiredService<ResidentRegistry>();
        var entity = await database.Units.SingleAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => registry.CorrectTenantAsync(entity, null, Start.AddDays(5)));
        database.ChangeTracker.Clear();
        await Assert.ThrowsAsync<DbUpdateException>(
            () => registry.UndoTenantAsync(database.Units.Single()));
    }

    private static Task<long> Fund(SettingsWorld world) =>
        world.InDatabase(database => Task.FromResult(database.OpeningFund()));

    private static string ValueOf(string html, string name)
    {
        var input = Regex.Match(html, $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*>").Value;
        Assert.NotEqual("", input);
        return Regex.Match(input, " value=\"([^\"]*)\"").Groups[1].Value;
    }

    private static string Selected(string html, int holding)
    {
        var select = Regex.Match(
            html, $"<select[^>]*name=\"Input\\.Statuses\\[{holding}\\]\".*?</select>", RegexOptions.Singleline).Value;
        return Regex.Match(select, "<option value=\"(\\w+)\" selected").Groups[1].Value;
    }
}
