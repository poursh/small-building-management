using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Tests;

// The resident home: docs/design/issue-16/notes.md. All names, card numbers and amounts are invented.
// The clock of these tests stands at 1405/10/06.
public class ResidentHomeTests
{
    private const string Switcher = "/units";
    private const string Monthly = "حساب ماهانه";
    private const string Project = "حساب عمرانی";
    private const string Old = "حساب ماهانه قبلی";
    private const string OldNote = "مانده از پیش از آمدن مستأجر.";
    private const string NoInstructions = "روش پرداخت هنوز ثبت نشده است. از مدیر ساختمان بپرسید.";
    private const string NoShares = "هنوز هزینه‌ای ثبت نشده";
    private const string NoSharesHint = "وقتی مدیر هزینه‌ای برای این ماه ثبت کند، سهم شما اینجا دیده می‌شود.";
    private const string Failed = "اطلاعات دریافت نشد. اتصال اینترنت را بررسی کنید و دوباره تلاش کنید.";

    [Fact]
    public async Task An_owner_who_lives_in_the_unit_sees_both_balances_and_the_payment_instructions()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("5");
        await world.SaveBalances("",
            (await world.Holding(unit, AccountKind.Monthly), "1200000", "owes"),
            (await world.Holding(unit, AccountKind.Project), "1000000", "credit"));
        await Instructions(world, "مبلغ را کارت‌به‌کارت کنید.\r\nبه مدیر خبر دهید.", "0000111122223333", "آرش نمونه");

        var html = await Home(await Resident(world, SettingsWorld.Owner));

        Assert.Contains("<h1>خانه</h1>", html);
        Assert.Contains(">حساب</a>", html);
        Assert.Equal([(Monthly, "۱٬۲۰۰٬۰۰۰ ریال", "بدهکار"), (Project, "۱٬۰۰۰٬۰۰۰ ریال", "بستانکار")], Cards(html));
        Assert.Contains("role=\"group\" aria-labelledby=", html);
        Assert.Contains(">روش پرداخت</h2>", html);
        Assert.Contains("<p class=\"payment-text\" dir=\"auto\">مبلغ را کارت‌به‌کارت کنید.\nبه مدیر خبر دهید.</p>", html);
        Assert.Contains("<dt>شماره کارت</dt>", html);
        Assert.Contains("<bdi dir=\"ltr\">0000 1111 2222 3333</bdi>", html);
        Assert.Contains("<dt>به نام</dt>", html);
        Assert.Contains("<bdi dir=\"auto\">آرش نمونه</bdi>", html);
        Assert.DoesNotContain(NoInstructions, html);
        Assert.Contains("aria-current=\"page\">خانه</a>", html);
        // One unit: the chip is plain text, not a way to the switcher.
        Assert.Contains("واحد ۵", html);
        Assert.DoesNotContain(Switcher, html);
        Assert.DoesNotContain("▾", html);
        Assert.DoesNotContain("unit-chip", html);
    }

    [Theory]
    [InlineData("متن نمونه", "", "")]
    [InlineData("", "0000111122223333", "آرش نمونه")]
    [InlineData("", "", "آرش نمونه")]
    public async Task A_part_of_the_payment_instructions_that_was_not_entered_is_left_out(
        string text, string card, string name)
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("5");
        await Instructions(world, text, card, name);

        var html = await Home(await Resident(world, SettingsWorld.Owner));

        Assert.Equal(text.Length > 0, html.Contains("class=\"payment-text\""));
        Assert.Equal(card.Length > 0, html.Contains("<dt>شماره کارت</dt>"));
        Assert.Equal(name.Length > 0, html.Contains("<dt>به نام</dt>"));
        Assert.DoesNotContain(NoInstructions, html);
    }

    [Fact]
    public async Task A_unit_with_nothing_recorded_shows_a_zero_balance_and_the_empty_words()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("3");

        var html = await Home(await Resident(world, SettingsWorld.Owner));

        Assert.Equal([(Monthly, "۰ ریال", "تسویه"), (Project, "۰ ریال", "تسویه")], Cards(html));
        Assert.Contains(NoInstructions, html);
        Assert.Contains("سهم شما در دی ۱۴۰۵", html);
        Assert.Contains(NoShares, html);
        Assert.Contains(NoSharesHint, html);
    }

    [Fact]
    public async Task This_months_shares_are_one_row_for_each_category_and_account_newest_first()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        await world.Unit("2", SettingsWorld.NextName, SettingsWorld.Next);
        var cleaning = await Category(world, "نظافت");
        var water = await Category(world, "آب");
        var phone = await Category(world, "تلفن");
        var other = await Category(world, "سایر");
        // The month before, and one that is cancelled.
        await Expense(world, cleaning, "900000", "1405/09/30");
        await Expense(world, cleaning, "800000", "1405/10/01");
        await CancelExpense(world, 2);
        await Expense(world, cleaning, "6000000", "1405/10/05");
        await Expense(world, water, "4000000", "1405/10/03", description: "نوبت اول");
        await Expense(world, water, "1400000", "1405/10/04", paid: true);
        await Expense(world, phone, "150000", "1405/10/02", unit: unit);
        await Expense(world, other, "24000000", "1405/10/01", kind: "project", description: "عایق بام");
        // The other unit's own expense is not this unit's.
        await Expense(world, other, "70000", "1405/10/06", unit: unit + 1);

        var html = await Home(await Resident(world, SettingsWorld.Owner));

        Assert.Equal(
        [
            ("نظافت", "ماهانه · ۱۴۰۵/۱۰/۰۵", "۳٬۰۰۰٬۰۰۰ ریال", "از ۶٬۰۰۰٬۰۰۰ ریال"),
            ("آب", "ماهانه · ۲ هزینه", "۲٬۷۰۰٬۰۰۰ ریال", "از ۵٬۴۰۰٬۰۰۰ ریال"),
            ("تلفن", "ماهانه · ۱۴۰۵/۱۰/۰۲", "۱۵۰٬۰۰۰ ریال", "فقط واحد شما"),
            ("سایر · عایق بام", "عمرانی · ۱۴۰۵/۱۰/۰۱", "۱۲٬۰۰۰٬۰۰۰ ریال", "از ۲۴٬۰۰۰٬۰۰۰ ریال"),
        ], Rows(html));
        Assert.DoesNotContain(NoShares, html);
    }

    [Fact]
    public async Task A_new_tenant_sees_the_monthly_account_and_nothing_from_before_the_tenancy()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("9");
        await world.SaveBalances("", (await world.Holding(unit, AccountKind.Monthly), "300000", "owes"));
        var cleaning = await Category(world, "نظافت");
        await Expense(world, cleaning, "100000", "1405/10/01");
        await world.Change($"/manager/units/{unit}/tenant", "1405/10/03",
            SettingsWorld.TenantName, SettingsWorld.Tenant);
        await Expense(world, cleaning, "200000", "1405/10/04");
        await Expense(world, cleaning, "500000", "1405/10/05", kind: "project");

        var tenant = await Home(await Resident(world, SettingsWorld.Tenant));
        var owner = await Home(await Resident(world, SettingsWorld.Owner));

        Assert.Equal([(Monthly, "۲۰۰٬۰۰۰ ریال", "بدهکار")], Cards(tenant));
        Assert.Equal([("نظافت", "ماهانه · ۱۴۰۵/۱۰/۰۴", "۲۰۰٬۰۰۰ ریال", "از ۲۰۰٬۰۰۰ ریال")], Rows(tenant));
        Assert.DoesNotContain(OldNote, tenant);

        // The owner of a rented unit: the project account, the monthly one while it is not zero, and
        // the shares of the periods they held.
        Assert.Equal([(Project, "۵۰۰٬۰۰۰ ریال", "بدهکار"), (Old, "۴۰۰٬۰۰۰ ریال", "بدهکار")], Cards(owner));
        Assert.Contains(OldNote, owner);
        Assert.Equal(
        [
            ("نظافت", "عمرانی · ۱۴۰۵/۱۰/۰۵", "۵۰۰٬۰۰۰ ریال", "از ۵۰۰٬۰۰۰ ریال"),
            ("نظافت", "ماهانه · ۱۴۰۵/۱۰/۰۱", "۱۰۰٬۰۰۰ ریال", "از ۱۰۰٬۰۰۰ ریال"),
        ], Rows(owner));
    }

    [Fact]
    public async Task The_owner_of_a_rented_unit_with_nothing_left_on_the_monthly_account_sees_the_project_only()
    {
        await using var world = await SettingsWorld.Create();
        await PaymentWorld.Rented(world);

        var html = await Home(await Resident(world, SettingsWorld.Owner));

        Assert.Equal([(Project, "۰ ریال", "تسویه")], Cards(html));
        Assert.DoesNotContain(Old, html);
    }

    [Fact]
    public async Task With_several_units_the_lowest_number_shows_and_the_chosen_one_is_kept()
    {
        await using var world = await SettingsWorld.Create();
        var nine = await world.Unit("9");
        var five = await world.Unit("5");
        await world.SaveBalances("", (await world.Holding(nine, AccountKind.Project), "500000", "credit"));
        var client = await Resident(world, SettingsWorld.Owner);

        var first = await Home(client);
        var chosen = await Home(client, $"/?unit={nine}");

        Assert.Contains(
            $"<a class=\"unit-chip\" href=\"{Switcher}?unit={five}\" aria-label=\"واحد ۵، تغییر واحد\"", first);
        Assert.Contains("واحد ۵ <span aria-hidden=\"true\">▾</span>", first);
        Assert.Contains($"href=\"{Switcher}?unit={nine}\" aria-label=\"واحد ۹، تغییر واحد\"", chosen);
        Assert.Contains("۵۰۰٬۰۰۰ ریال", chosen);
        Assert.DoesNotContain("۵۰۰٬۰۰۰", first);
        foreach (var tab in new[] { "/", "/my-account", "/building" })
        {
            Assert.Contains($"<a href=\"{tab}?unit={nine}\"", chosen);
            Assert.Contains($"<a href=\"{tab}\"", first);
        }

        Assert.Contains($"<a href=\"/?unit={nine}\" aria-current=\"page\">خانه</a>", chosen);
        var building = await Home(client, $"/building?unit={nine}");
        Assert.Contains($"<a href=\"/?unit={nine}\"", building);
    }

    [Fact]
    public async Task The_switcher_lists_the_persons_units_in_number_order_with_their_role_and_balances()
    {
        await using var world = await SettingsWorld.Create();
        var nine = await world.Unit("9");
        var three = await world.Unit("3");
        await world.Unit("4", SettingsWorld.NextName, SettingsWorld.Next);
        await world.SaveBalances("",
            (await world.Holding(three, AccountKind.Monthly), "300000", "owes"),
            (await world.Holding(three, AccountKind.Project), "2000000", "owes"),
            (await world.Holding(nine, AccountKind.Monthly), "1200000", "owes"),
            (await world.Holding(nine, AccountKind.Project), "1000000", "credit"));
        await world.Change($"/manager/units/{three}/tenant", "1405/10/02",
            SettingsWorld.TenantName, SettingsWorld.Tenant);
        var client = await Resident(world, SettingsWorld.Owner);

        var html = await Home(client, $"{Switcher}?unit={nine}");

        Assert.Contains("<h1>انتخاب واحد</h1>", html);
        Assert.Contains($"<a href=\"/?unit={nine}\">→ بازگشت</a>", html);
        Assert.Contains("شما به چند واحد دسترسی دارید. یکی را انتخاب کنید.", html);
        Assert.DoesNotContain("<nav", html);
        var cards = Regex.Matches(html, "(?s)<section class=\"card unit-choice\".*?</section>")
            .Select(match => Text(match.Value)).ToList();
        Assert.Equal(
        [
            $"واحد ۳ مالک {Project} ۲٬۰۰۰٬۰۰۰ ریال بدهکار {Old} ۳۰۰٬۰۰۰ ریال بدهکار دیدن واحد ۳",
            $"✓ واحد ۹ (انتخاب‌شده) مالک و ساکن {Monthly} ۱٬۲۰۰٬۰۰۰ ریال بدهکار {Project} ۱٬۰۰۰٬۰۰۰ ریال بستانکار دیدن واحد ۹",
        ], cards);
        // The one primary action of the page is the way back into the unit that is chosen.
        Assert.Contains($"<a class=\"button secondary\" href=\"/?unit={three}\">دیدن واحد ۳</a>", html);
        Assert.Contains($"<a class=\"button primary\" href=\"/?unit={nine}\">دیدن واحد ۹</a>", html);
        Assert.Single(Regex.Matches(html, "button primary"));
    }

    // After a tenant has left with no successor the monthly account is the owner's again, whether or
    // not they live there.
    [Theory]
    [InlineData(true, "مالک")]
    [InlineData(false, "مالک و ساکن")]
    public async Task An_owner_whose_tenant_left_with_no_successor_sees_both_accounts_as_their_own(
        bool empty, string role)
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Unit("4");
        await world.SaveBalances("", (await world.Holding(unit, AccountKind.Monthly), "300000", "owes"));
        await world.Change($"/manager/units/{unit}/tenant", "1405/10/02",
            SettingsWorld.TenantName, SettingsWorld.Tenant);
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/05", noNew: true);
        if (empty)
        {
            var page = await world.Manager.GetStringAsync($"/manager/units/{unit}");
            var response = await TestApp.Post(world.Manager, $"/manager/units/{unit}", page,
                new() { ["_handler"] = "unit-occupancy", ["Occupancy.Empty"] = "true" });
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        Assert.Equal(empty, await world.InDatabase(database =>
            database.Units.Where(stored => stored.Id == unit).Select(stored => stored.IsEmpty).SingleAsync()));
        var client = await Resident(world, SettingsWorld.Owner);

        var home = await Home(client);
        var switcher = await Home(client, $"{Switcher}?unit={unit}");

        Assert.Equal([(Monthly, "۳۰۰٬۰۰۰ ریال", "بدهکار"), (Project, "۰ ریال", "تسویه")], Cards(home));
        Assert.DoesNotContain(Old, home);
        Assert.DoesNotContain(OldNote, home);
        var card = Text(Regex.Match(switcher, "(?s)<section class=\"card unit-choice\".*?</section>").Value);
        Assert.Equal(
            $"✓ واحد ۳ (انتخاب‌شده) {role} {Monthly} ۳۰۰٬۰۰۰ ریال بدهکار {Project} ۰ ریال تسویه دیدن واحد ۳", card);
    }

    [Fact]
    public async Task With_one_unit_there_is_no_switcher()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("5");
        var client = await Resident(world, SettingsWorld.Owner);

        var response = await client.GetAsync(Switcher);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", TestApp.PathOf(response.Headers.Location));
    }

    [Fact]
    public async Task A_unit_of_someone_else_is_the_not_found_page_and_shows_nothing_of_it()
    {
        await using var world = await SettingsWorld.Create();
        var mine = await world.Unit("1");
        await world.Unit("2");
        var other = await world.Unit("7", SettingsWorld.NextName, SettingsWorld.Next);
        await world.SaveBalances("", (await world.Holding(other, AccountKind.Monthly), "777000", "owes"));
        var client = await Resident(world, SettingsWorld.Owner);
        var neighbour = await Resident(world, SettingsWorld.Next);

        foreach (var address in new[]
        {
            $"/?unit={other}", $"{Switcher}?unit={other}", "/?unit=999", "/?unit=abc", "/?unit=",
        })
        {
            await NotFound(client, address);
        }

        await NotFound(neighbour, $"/?unit={mine}");
        Assert.Equal(HttpStatusCode.OK, (await neighbour.GetAsync($"/?unit={other}")).StatusCode);
        foreach (var address in new[] { $"/?unit={mine}", $"{Switcher}?unit={mine}" })
        {
            var visitor = await world.App.Client().GetAsync(address);
            Assert.StartsWith("/sign-in", TestApp.PathOf(visitor.Headers.Location));
        }
    }

    [Fact]
    public async Task A_tenant_who_left_a_unit_no_longer_sees_it()
    {
        await using var world = await SettingsWorld.Create();
        var rented = await PaymentWorld.Rented(world);
        // The same person owns another unit, so can still sign in after leaving this one.
        await world.Unit("4", SettingsWorld.TenantName, SettingsWorld.Tenant);
        var tenant = await Resident(world, SettingsWorld.Tenant);
        Assert.Equal(HttpStatusCode.OK, (await tenant.GetAsync($"/?unit={rented}")).StatusCode);

        await world.Change($"/manager/units/{rented}/change-tenant", "1405/10/05", noNew: true);

        await NotFound(await Resident(world, SettingsWorld.Tenant), $"/?unit={rented}");
    }

    [Fact]
    public async Task A_manager_who_is_no_resident_is_sent_to_the_overview_and_one_who_is_sees_their_unit()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");

        var response = await world.Manager.GetAsync($"/?unit={unit}");
        Assert.Equal("/manager", TestApp.PathOf(response.Headers.Location));
        Assert.Equal(HttpStatusCode.Forbidden, (await world.Manager.GetAsync(Switcher)).StatusCode);

        await world.Unit("2", "مدیر نمونه", TestApp.Manager);

        // The new role is in a new session at once.
        var both = world.App.Client();
        await TestApp.SignIn(both, TestApp.Manager, TestApp.Password);
        var html = await Home(both);
        Assert.Contains("واحد ۲", html);
        Assert.Equal(2, Cards(html).Count);
        await NotFound(both, $"/?unit={unit}");
    }

    [Fact]
    public async Task A_screen_whose_data_cannot_be_read_offers_to_try_again()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        var client = await Resident(world, SettingsWorld.Owner);
        await world.InDatabase(database => database.Database.ExecuteSqlRawAsync("DROP TABLE Settings"));

        var html = await Home(client, $"/?unit={unit}");

        Assert.Contains(Failed, html);
        Assert.Contains($"<a class=\"button primary\" href=\"/?unit={unit}\">تلاش دوباره</a>", html);
        Assert.DoesNotContain("class=\"card balance\"", html);
    }

    [Fact]
    public async Task A_manager_who_holds_no_unit_now_is_told_so_and_offered_the_manager_view()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("2", "مدیر نمونه", TestApp.Manager);
        await world.Change($"/manager/units/{unit}/change-owner", "1405/10/05",
            SettingsWorld.NextName, SettingsWorld.Next);
        var client = world.App.Client();
        await TestApp.SignIn(client, TestApp.Manager, TestApp.Password);

        var html = await Home(client);

        Assert.Contains("<h1>خانه</h1>", html);
        var parts = new[]
        {
            "<a href=\"/account?view=resident\">حساب</a>",
            "<p>واحدی به نام شما ثبت نیست</p>",
            "<p>اکنون مالک یا مستأجر هیچ واحدی نیستید.</p>",
            "<a class=\"button primary\" href=\"/manager\">رفتن به نمای مدیر</a>",
            "aria-current=\"page\">خانه</a>",
        };
        var places = parts.Select(part => html.IndexOf(part, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, places);
        Assert.Equal(places.Order(), places);
        Assert.Contains("class=\"empty-state\"", html);
        Assert.DoesNotContain("unit-name", html);
        Assert.DoesNotContain(Switcher, html);
        Assert.DoesNotContain("ریال", html);
        Assert.DoesNotContain("روش پرداخت", html);
        Assert.DoesNotContain("سهم شما", html);
        Assert.DoesNotContain("role=\"alert\"", html);
        await NotFound(client, $"/?unit={unit}");

        // The account menu offers no way to a unit, and names the manager only.
        var menu = await Home(client, "/account");
        Assert.DoesNotContain("رفتن به نمای واحد من", menu);
        Assert.Contains("<dd>مدیر</dd>", menu);
        Assert.Contains("رفتن به نمای مدیر", await Home(client, "/account?view=resident"));
    }

    [Fact]
    public async Task The_switcher_says_tenant_for_a_tenant_and_owner_for_the_owner_of_an_empty_unit()
    {
        await using var world = await SettingsWorld.Create();
        var two = await world.Unit("2");
        await world.Change($"/manager/units/{two}/tenant", "1405/10/02",
            SettingsWorld.TenantName, SettingsWorld.Tenant);
        var six = await world.Unit("6", SettingsWorld.TenantName, SettingsWorld.Tenant);
        var page = await world.Manager.GetStringAsync($"/manager/units/{six}");
        await TestApp.Post(world.Manager, $"/manager/units/{six}", page,
            new() { ["_handler"] = "unit-occupancy", ["Occupancy.Empty"] = "true" });

        var html = await Home(await Resident(world, SettingsWorld.Tenant), $"{Switcher}?unit={two}");

        var cards = Regex.Matches(html, "(?s)<section class=\"card unit-choice\".*?</section>")
            .Select(match => Text(match.Value)).ToList();
        Assert.Equal(
        [
            $"✓ واحد ۲ (انتخاب‌شده) مستأجر {Monthly} ۰ ریال تسویه دیدن واحد ۲",
            $"واحد ۶ مالک {Monthly} ۰ ریال تسویه {Project} ۰ ریال تسویه دیدن واحد ۶",
        ], cards);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/my-account")]
    [InlineData("/building")]
    public async Task The_way_to_the_account_menu_and_back_keeps_the_chosen_unit(string address)
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("5");
        var nine = await world.Unit("9");
        var client = await Resident(world, SettingsWorld.Owner);
        var menu = $"/account?view=resident&unit={nine}";

        Assert.Contains($"<a href=\"{menu}\">حساب</a>", await Home(client, $"{address}?unit={nine}"));
        Assert.Contains("<a href=\"/account?view=resident\">حساب</a>", await Home(client, address));

        var html = await Home(client, menu);
        Assert.Contains($"<a href=\"/?unit={nine}\">→ بازگشت</a>", html);
        Assert.Contains($"href=\"/account/password?view=resident&unit={nine}\">تغییر رمز عبور</a>", html);
    }

    [Fact]
    public async Task The_chosen_unit_is_kept_through_the_theme_choice_and_the_password_change()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("5");
        var nine = await world.Unit("9");
        var client = await Resident(world, SettingsWorld.Owner);
        var menu = $"/account?view=resident&unit={nine}";
        var password = $"/account/password?view=resident&unit={nine}";

        var form = Regex.Match(await client.GetStringAsync(menu),
            "(?s)<form[^>]*class=\"appearance\".*?</form>").Value;
        var chosen = await TestApp.Post(client, menu, form, new() { ["theme"] = "dark" });
        Assert.Equal($"{menu}&changed=appearance", TestApp.PathOf(chosen.Headers.Location));
        Assert.Contains($"<a href=\"/?unit={nine}\">→ بازگشت</a>", await Home(client, $"{menu}&changed=appearance"));

        Assert.Contains($"<a href=\"{menu}\">→ بازگشت</a>", await Home(client, password));
        var changed = await TestApp.Submit(client, password, new()
        {
            ["Input.Current"] = "first-pass-1", ["Input.Replacement"] = "second-pass-2",
            ["Input.Repeat"] = "second-pass-2",
        });
        Assert.Equal($"{password}&saved=true", TestApp.PathOf(changed.Headers.Location));
        Assert.Contains($"<a href=\"{menu}\">→ بازگشت</a>", await Home(client, $"{password}&saved=true"));
    }

    [Fact]
    public async Task The_manager_view_does_not_carry_the_unit_and_only_a_number_is_carried()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("2", "مدیر نمونه", TestApp.Manager);
        var other = await world.Unit("7");
        var client = world.App.Client();
        await TestApp.SignIn(client, TestApp.Manager, TestApp.Password);

        var resident = await Home(client, $"/account?view=resident&unit={unit}");
        Assert.Contains("<a class=\"button primary\" href=\"/manager\">رفتن به نمای مدیر</a>", resident);
        var manager = await Home(client, $"/account?unit={unit}");
        Assert.Contains("<a href=\"/manager\">→ بازگشت</a>", manager);
        Assert.Contains("<a class=\"button primary\" href=\"/\">رفتن به نمای واحد من</a>", manager);
        Assert.Contains("href=\"/account/password\">", manager);

        foreach (var asked in new[] { "abc", "-1", "%2F%2Felsewhere.example", "1%26returnUrl%3Dx", "" })
        {
            var html = await Home(client, $"/account?view=resident&unit={asked}");
            Assert.Contains("<a href=\"/\">→ بازگشت</a>", html);
            Assert.Contains("href=\"/account/password?view=resident\">", html);
        }

        // A unit that is not theirs shows nothing on the way back.
        Assert.Contains($"<a href=\"/?unit={other}\">→ بازگشت</a>",
            await Home(client, $"/account?view=resident&unit={other}"));
        await NotFound(client, $"/?unit={other}");
    }

    internal static async Task NotFound(HttpClient client, string address)
    {
        var response = await client.GetAsync(address);
        Assert.Equal((address, HttpStatusCode.NotFound), (address, response.StatusCode));
        var html = await TestApp.Read(response);
        Assert.Contains("صفحه پیدا نشد", html);
        Assert.DoesNotContain("ریال", html);
    }

    internal static async Task<HttpClient> Resident(SettingsWorld world, string phone)
    {
        var client = world.App.Client();
        var response = await TestApp.SignIn(client, phone, "first-pass-1");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    private static async Task<string> Home(HttpClient client, string address = "/")
    {
        var response = await client.GetAsync(address);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestApp.Read(response);
    }

    private static List<(string, string, string)> Cards(string html) =>
    [
        .. Regex.Matches(html,
                "(?s)<div class=\"card balance\"[^>]*>\\s*<h2[^>]*>(.*?)</h2>\\s*<p class=\"amount\">(.*?)</p>\\s*<p class=\"status [a-z]+\">(.*?)</p>")
            .Select(card => (card.Groups[1].Value, card.Groups[2].Value, card.Groups[3].Value)),
    ];

    private static List<(string, string, string, string)> Rows(string html) =>
    [
        .. Regex.Matches(html,
                "(?s)<li class=\"list-row\">\\s*<span>\\s*<strong>(.*?)</strong>\\s*<span class=\"detail\">(.*?)</span>\\s*</span>\\s*<span class=\"amount\">\\s*<strong>(.*?)</strong>\\s*<span class=\"detail\">(.*?)</span>")
            .Select(row => (Text(row.Groups[1].Value), Text(row.Groups[2].Value),
                Text(row.Groups[3].Value), Text(row.Groups[4].Value))),
    ];

    private static string Text(string html) =>
        Regex.Replace(Regex.Replace(html, "<[^>]*>", " "), @"\s+", " ").Trim();

    private static Task Instructions(SettingsWorld world, string text, string card, string name) =>
        TestApp.Submit(world.Manager, SettingsWorld.Instructions,
            new() { ["Input.Text"] = text, ["Input.Card"] = card, ["Input.Name"] = name });

    internal static Task<int> Category(SettingsWorld world, string name) => world.InDatabase(database =>
        database.ExpenseCategories.Where(category => category.Name == name).Select(category => category.Id)
            .SingleAsync());

    internal static async Task Expense(
        SettingsWorld world, int category, string amount, string date, string kind = "monthly",
        bool paid = false, string description = "", int unit = 0)
    {
        var fields = ExpenseScreenTests.Fields(amount, date, description, kind, paid, category.ToString());
        if (unit != 0)
        {
            fields["Input.Split"] = "one";
            fields["Input.Unit"] = unit.ToString();
        }

        var response = await ExpenseScreenTests.Save(world, fields);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    internal static async Task CancelExpense(SettingsWorld world, int expense)
    {
        var response = await TestApp.Submit(world.Manager, $"/manager/expenses/{expense}/cancel", []);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }
}
