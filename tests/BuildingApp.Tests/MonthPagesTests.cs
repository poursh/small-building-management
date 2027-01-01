using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// The months, the check before closing and the confirmation of reopening: docs/design/issue-77/notes.md.
// All names, numbers and amounts are invented. The clock of these tests stands at 1405/10/06, 11:30 in Iran.
public class MonthPagesTests
{
    private const string Months = "/manager/settings/months";
    private const string CloseAzar = Months + "/1405-09/close";
    private const string ReopenAzar = Months + "/1405-09/reopen";
    private const string OldForm = "این فرم قدیمی بود و چیزی تغییر نکرد. وضعیت فعلی ماه‌ها را در زیر ببینید.";

    [Fact]
    public async Task A_month_that_is_over_is_offered_and_listed_as_ready()
    {
        await using var world = await SettingsWorld.Create();

        var html = await world.Page(Months);

        Assert.Contains("<h1>بستن ماه‌ها</h1>", html);
        Assert.Contains($"<a class=\"button primary\" href=\"{CloseAzar}\">بررسی و بستن آذر ۱۴۰۵</a>", html);
        Assert.Contains("آذر ۱۴۰۵ تمام شده و آماده بستن است. اگر هزینه یا پرداختی از این ماه مانده، اول آن را ثبت کنید.", html);
        Assert.Equal(["دی ۱۴۰۵ · باز هنوز تمام نشده", "آذر ۱۴۰۵ · باز آماده بستن"], Rows(html));
        Assert.DoesNotContain("بازگشایی ", html);
        Assert.DoesNotContain("bottom-nav", html);
    }

    [Fact]
    public async Task Before_the_first_month_is_over_nothing_can_be_closed()
    {
        await using var world = await SettingsWorld.Create();
        world.Clock.Advance(TimeSpan.FromDays(-6));

        var html = await world.Page(Months);
        var check = await world.Manager.GetAsync(CloseAzar);

        Assert.Contains("هنوز ماهی برای بستن نیست. آذر ۱۴۰۵ را از ۱۴۰۵/۱۰/۰۱ می‌توانید ببندید.", html);
        Assert.DoesNotContain("button primary", html);
        Assert.Equal(["آذر ۱۴۰۵ · باز هنوز تمام نشده"], Rows(html));
        Assert.Equal(Months, Location(check));
        Assert.Contains("هنوز ماهی برای بستن نیست", await world.Page("/manager/settings"));
    }

    [Fact]
    public async Task Closing_is_confirmed_and_then_said_with_who_and_when()
    {
        await using var world = await SettingsWorld.Create();

        var response = await TestApp.Submit(world.Manager, CloseAzar, []);
        var html = await world.Page(Location(response));

        Assert.Equal($"{Months}?closed=1405-09", Location(response));
        Assert.Contains("<div class=\"alert success\" role=\"status\">✓ آذر ۱۴۰۵ بسته شد.</div>", html);
        Assert.Contains("هنوز ماه دیگری برای بستن نیست. دی ۱۴۰۵ را از ۱۴۰۵/۱۱/۰۱ می‌توانید ببندید.", html);
        // The manager has no name in the app, so the number is shown.
        Assert.Equal(
            [
                "دی ۱۴۰۵ · باز هنوز تمام نشده",
                "آذر ۱۴۰۵ · بسته بسته شد: ۱۴۰۵/۱۰/۰۶ ساعت ۱۱:۳۰ · ۰۹۱۲۰۰۰۰۰۰۱ دانلود اکسل آذر ۱۴۰۵ بازگشایی آذر ۱۴۰۵ ‹",
            ],
            Rows(html));
        Assert.Contains("<bdi dir=\"ltr\">۰۹۱۲۰۰۰۰۰۰۱</bdi>", html);
        Assert.Contains($"<a href=\"{ReopenAzar}\">", html);
        Assert.DoesNotContain("فقط آخرین ماه بسته", html);
        Assert.Contains("بسته تا پایان آذر ۱۴۰۵", await world.Page("/manager/settings"));
    }

    // The download at the start of each closed month, and reopening at the end of the last one.
    [Fact]
    public async Task Every_closed_month_has_its_file_and_only_the_last_one_reopens()
    {
        const string warning = "<div class=\"alert warning\">فایل اکسل هر ماه، مانده همه واحدها را دارد و فقط برای مدیر است. "
            + "آن را برای ساکنان نفرستید؛ هر ساکن گزارش واحد خودش را در برنامه دارد.</div>";
        await using var world = await Later(65);
        static string[] Links(string html) => [.. Regex.Matches(html, "<a href=\"([^\"]*/(?:file|reopen))\"").Select(link => link.Groups[1].Value)];

        var none = await world.Page(Months);
        Assert.Empty(Links(none));
        Assert.DoesNotContain("فایل اکسل", none);
        Assert.DoesNotContain("month-actions", none);

        await ClosedWorld.Close(world, through: 10);
        var two = await world.Page(Months);

        Assert.Equal([$"{Months}/1405-10/file", $"{Months}/1405-10/reopen", $"{Months}/1405-09/file"], Links(two));
        Assert.Equal(2, Regex.Count(two, "<div class=\"list-row month\">"));
        Assert.Equal(2, Regex.Count(two, "<div class=\"list-row\">"));
        // Once, just above the list.
        Assert.Matches($"یکی‌یکی بازگشایی کنید.</p>\\s*{warning}\\s*<ul class=\"list\">", two);
        // The answer can be a page, such as not found, which an attribute for downloads would save as a file.
        Assert.Matches($"<a href=\"{Months}/1405-09/file\" data-enhance-nav=\"false\">\\s*<span>دانلود اکسل <span class=\"visually-hidden\">آذر ۱۴۰۵</span></span>\\s*</a>", two);
        // No link is inside another one.
        Assert.All(Regex.Matches(two, "<a .*?</a>", RegexOptions.Singleline), link => Assert.Single(Regex.Matches(link.Value, "<a ")));
        Assert.Contains("بازگشایی دی ۱۴۰۵", await world.Page(Links(two)[1]));

        await ClosedWorld.Reopen(world);
        var one = await world.Page($"{Months}?reopened=1405-10");
        Assert.Equal([$"{Months}/1405-09/file", ReopenAzar], Links(one));
        Assert.Contains(warning, one);
        await ClosedWorld.Reopen(world);
        Assert.DoesNotContain("فایل اکسل", await world.Page(Months));
    }

    [Fact]
    public async Task A_manager_who_lives_in_the_building_is_named()
    {
        await using var world = await SettingsWorld.Create();
        await world.InDatabase(async database =>
        {
            database.People.Add(new Person
            {
                Id = await database.Users.Select(user => user.Id).SingleAsync(), Name = "رضا نمونه",
            });
            return await database.SaveChangesAsync();
        });
        // Someone recorded as a resident who holds nothing may still sign in as the manager.
        await TestApp.Submit(world.Manager, CloseAzar, []);

        Assert.Contains("ساعت ۱۱:۳۰ · <bdi>رضا نمونه</bdi>", await world.Page(Months));
    }

    [Fact]
    public async Task Several_months_wait_and_are_closed_in_order_and_reopened_one_by_one()
    {
        await using var world = await Later(65);

        var html = await world.Page(Months);
        Assert.Contains("بررسی و بستن آذر ۱۴۰۵", html);
        Assert.Contains("۳ ماه آماده بستن است. ماه‌ها به ترتیب بسته می‌شوند. اگر هزینه یا پرداختی از این ماه مانده، اول آن را ثبت کنید.", html);
        Assert.Equal(
            [
                "اسفند ۱۴۰۵ · باز هنوز تمام نشده", "بهمن ۱۴۰۵ · باز پس از بستن دی ۱۴۰۵",
                "دی ۱۴۰۵ · باز پس از بستن آذر ۱۴۰۵", "آذر ۱۴۰۵ · باز آماده بستن",
            ],
            Rows(html));
        Assert.Contains("آذر ۱۴۰۵ آماده بستن است · ۳ ماه باز مانده", await world.Page("/manager/settings"));
        Assert.Equal(Months, Location(await world.Manager.GetAsync($"{Months}/1405-10/close")));

        foreach (var month in new[] { "09", "10", "11" })
        {
            await TestApp.Submit(world.Manager, $"{Months}/1405-{month}/close", []);
        }

        html = await world.Page(Months);
        Assert.Contains("فقط آخرین ماه بسته بازگشایی می‌شود. برای ماه قدیمی‌تر، ماه‌های پس از آن را یکی‌یکی بازگشایی کنید.", html);
        Assert.Single(Regex.Matches(html, "/reopen\""));
        Assert.Equal(Months, Location(await world.Manager.GetAsync(ReopenAzar)));

        foreach (var month in new[] { "11", "10", "09" })
        {
            var response = await TestApp.Submit(world.Manager, $"{Months}/1405-{month}/reopen", []);
            Assert.Equal($"{Months}?reopened=1405-{month}", Location(response));
        }

        // The opening balances can be entered again.
        Assert.Contains("ذخیره مانده‌ها", await world.Page(Balances));
        Assert.Contains("✓ آذر ۱۴۰۵ بازگشایی شد. پس از اصلاح، دوباره آن را ببندید.",
            await world.Page($"{Months}?reopened=1405-09"));

        foreach (var month in new[] { "09", "10", "11" })
        {
            await TestApp.Submit(world.Manager, $"{Months}/1405-{month}/close", []);
        }

        Assert.All(Rows(await world.Page(Months)).Skip(1),
            row => Assert.Matches("بسته شد: .*بازگشایی شد: .*بسته شد: ", row));
    }

    [Theory]
    [InlineData("close")]
    [InlineData("reopen")]
    public async Task A_form_sent_twice_acts_once_and_answers_the_same(string what)
    {
        await using var world = await SettingsWorld.Create();
        if (what == "reopen")
        {
            await ClosedWorld.Close(world);
        }

        var address = $"{Months}/1405-09/{what}";
        var form = await world.Manager.GetStringAsync(address);

        var first = await TestApp.Post(world.Manager, address, form, []);
        var second = await TestApp.Post(world.Manager, address, form, []);

        Assert.Equal(Location(first), Location(second));
        Assert.Contains("alert success", await world.Page(Location(second)));
        Assert.Equal(what == "close" ? 1 : 2,
            await world.InDatabase(database => database.MonthClosings.CountAsync()));
    }

    [Fact]
    public async Task An_old_form_changes_nothing_and_is_told_so()
    {
        await using var world = await SettingsWorld.Create();
        var form = await world.Manager.GetStringAsync(CloseAzar);
        await ClosedWorld.Close(world);
        await ClosedWorld.Reopen(world);

        var response = await TestApp.Post(world.Manager, CloseAzar, form, []);
        var html = await world.Page(Location(response));

        Assert.Matches($"<div class=\"alert warning\" role=\"alert\" tabindex=\"-1\" autofocus>\\s*{OldForm}\\s*</div>", html);
        Assert.Contains("بررسی و بستن آذر ۱۴۰۵", html);
        Assert.Equal(2, await world.InDatabase(database => database.MonthClosings.CountAsync()));
    }

    // The address alone says nothing that the months do not bear out.
    [Fact]
    public async Task A_message_needs_the_history_to_be_so()
    {
        await using var world = await SettingsWorld.Create();

        foreach (var query in new[] { "closed=1405-09", "reopened=1405-09", "closed=x", "closed=9999-99" })
        {
            Assert.DoesNotContain("alert success", await world.Page($"{Months}?{query}"));
        }
    }

    [Theory]
    [InlineData("1405-13")]
    [InlineData("azar")]
    [InlineData("1405-9")]
    [InlineData("0000-01")]
    [InlineData("9999-01")]
    public async Task An_address_that_is_no_month_is_not_found(string month)
    {
        await using var world = await SettingsWorld.Create();

        foreach (var page in new[] { "close", "reopen" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await world.Manager.GetAsync($"{Months}/{month}/{page}")).StatusCode);
        }
    }

    [Fact]
    public async Task The_check_shows_what_is_open_at_the_end_of_the_month()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Unit("10", "مریم فرضی", "09120000021");
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields("2000", "1405/09/05"));
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields("600", "1405/09/30", kind: "project", paid: true));
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields("7000", "1405/10/01"));
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/04", TenantName, Tenant);
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/09/15", noNew: true);
        // In credit on both accounts, and a payment after the month that does not count yet.
        await Pay(world, 2, "5000", "1405/09/10");
        await Pay(world, unit, "1000", "1405/10/02", phone: Tenant);

        var html = await world.Page(CloseAzar);

        Assert.Contains("<h1>بستن آذر ۱۴۰۵</h1>", html);
        Assert.Contains("<p>پس از بستن، هزینه‌ها و پرداخت‌های آذر ۱۴۰۵ اصلاح یا لغو نمی‌شود و مالک و مستأجر آن روزها عوض نمی‌شود. "
            + "مانده‌های اول دوره هم دیگر تغییر نمی‌کند. اگر لازم شد، ماه را بازگشایی کنید.</p>", html);
        Assert.Contains("<p>بستن، مانده‌ها و موجودی صندوق را عوض نمی‌کند. موارد زیر مانع بستن نیست.</p>", html);
        Assert.Contains("هزینه‌های پرداخت‌نشده تا پایان آذر ۱۴۰۵ · <span class=\"whole\">۲٬۰۰۰ ریال</span>", html);
        Assert.Contains("href=\"/manager/expenses/1\"", html);
        Assert.DoesNotContain("href=\"/manager/expenses/2\"", html);
        Assert.DoesNotContain("href=\"/manager/expenses/3\"", html);
        Assert.Contains("بدهکاران در پایان آذر ۱۴۰۵", html);
        Assert.Contains("پرداخت‌های پس از ۱۴۰۵/۰۹/۳۰ حساب نشده است.", html);
        Assert.Equal(
            [
                $"واحد ۳ · {TenantName} مستأجر پیشین تا ۱۴۰۵/۰۹/۱۴ · ماهانه ۱٬۰۰۰ ریال",
                $"واحد ۳ · {OwnerName} مالک · عمرانی ۳۰۰ ریال",
                "واحد ۱۰ · مریم فرضی مالک · عمرانی ۳۰۰ ریال",
            ],
            Regex.Matches(Regex.Match(html, "<section class=\"card shares\".*?</section>", RegexOptions.Singleline).Value,
                "<li>.*?</li>", RegexOptions.Singleline).Select(match => Text(match.Value)));
        Assert.Contains("موجودی صندوق، جمع امروز (۱۴۰۵/۱۰/۰۶)", html);
        Assert.Contains("۵٬۴۰۰ ریال", html);
        Assert.Contains("جمع پایان آذر نیست؛ ثبت‌های پس از آن هم حساب شده است.", html);
        Assert.DoesNotContain("خالی است", html);
        Assert.Contains("<button type=\"submit\" class=\"button primary\">بله، بسته شود</button>", html);
        Assert.Contains($"<a class=\"button secondary\" href=\"{Months}\">انصراف</a>", html);
    }

    [Fact]
    public async Task An_empty_month_is_said_to_be_empty_and_can_be_closed()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("3");
        // A cancelled entry does not count, and one of the next month is not of this one.
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields("2000", "1405/09/30"));
        await TestApp.Submit(world.Manager, "/manager/expenses/1/cancel", []);
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields("2000", "1405/10/01"));

        var html = await world.Page(CloseAzar);

        Assert.Contains("آذر ۱۴۰۵ خالی است: هزینه یا پرداختی ندارد که در مانده‌ها حساب شود.", html);
        Assert.Contains("هزینه پرداخت‌نشده‌ای نیست.", html);
        Assert.Contains("کسی بدهکار نیست.", html);
        Assert.DoesNotContain("پرداخت‌های پس از", html);
        Assert.StartsWith($"{Months}?closed", Location(await TestApp.Submit(world.Manager, CloseAzar, [])));
    }

    [Fact]
    public async Task The_check_of_Azar_warns_when_the_opening_balances_were_never_saved()
    {
        const string warning = "مانده‌های اول دوره هنوز ثبت نشده است. پس از بستن، برای ثبت آن‌ها باید ماه را بازگشایی کنید.";
        await using var world = await Later(35);
        Assert.Contains(warning, await world.Page(CloseAzar));
        Assert.Contains($"<a href=\"{Balances}\">مانده‌های اول دوره</a>", await world.Page(CloseAzar));

        // It does not prevent closing, and is only for Azar.
        await TestApp.Submit(world.Manager, CloseAzar, []);
        var dey = await world.Page($"{Months}/1405-10/close");
        Assert.DoesNotContain("مانده‌های اول دوره", dey);

        await ClosedWorld.Reopen(world);
        await world.SaveBalances("");
        Assert.DoesNotContain(warning, await world.Page(CloseAzar));
    }

    [Fact]
    public async Task A_unit_without_an_owner_prevents_closing_with_a_way_to_record_one()
    {
        await using var world = await SettingsWorld.Create();
        var form = await world.Manager.GetStringAsync(CloseAzar);
        await UnitScreenTests.Seed(world.App, ("7", 1m));

        // Also for a form that was opened before.
        var sent = await TestApp.Post(world.Manager, CloseAzar, form, []);
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        foreach (var html in new[] { await TestApp.Read(sent), await world.Page(CloseAzar) })
        {
            Assert.Matches("role=\"alert\" tabindex=\"-1\" autofocus>\\s*<p>آذر ۱۴۰۵ را هنوز نمی‌توان بست.</p>\\s*"
                + "<p>مالک واحد ۷ ثبت نشده است. اول مالک را ثبت کنید، سپس ماه را ببندید.</p>", html);
            Assert.Contains("<a class=\"button secondary\" href=\"/manager/units/1/owner\">ثبت مالک واحد ۷</a>", html);
            Assert.DoesNotContain("بله، بسته شود", html);
        }

        await UnitScreenTests.Seed(world.App, ("8", 1m));
        Assert.Contains("<p>مالک این واحدها ثبت نشده است. اول مالک را ثبت کنید، سپس ماه را ببندید.</p>", await world.Page(CloseAzar));
        Assert.Equal(0, await world.InDatabase(database => database.MonthClosings.CountAsync()));
    }

    [Fact]
    public async Task Reopening_says_what_can_change_and_what_stays_closed()
    {
        await using var world = await Later(65);
        await ClosedWorld.Close(world, through: 9);
        var azar = await world.Page(ReopenAzar);
        await ClosedWorld.Close(world, through: 10);
        var dey = await world.Page($"{Months}/1405-10/reopen");
        await ClosedWorld.Close(world, through: 11);
        var bahman = await world.Page($"{Months}/1405-11/reopen");

        foreach (var part in new[]
        {
            "<h1>بازگشایی آذر ۱۴۰۵</h1>",
            "آذر ۱۴۰۵ بازگشایی شود؟ خود بازگشایی چیزی را عوض نمی‌کند، ولی هر اصلاح پس از آن می‌تواند مانده‌های قبلی را عوض کند.",
            "تا وقتی دوباره آن را نبندید، این‌ها قابل تغییر است:",
            "<li>هزینه‌ها و پرداخت‌های آذر ۱۴۰۵: افزودن، اصلاح و لغو</li>", "<li>قبض هزینه‌های آن: جایگزینی</li>",
            "<li>مالک و مستأجر روزهای آن</li>", "<li>مانده‌های اول دوره و موجودی اول صندوق</li>",
            "نام شما و زمان بازگشایی در سابقه ماه می‌ماند.",
            "<button type=\"submit\" class=\"button danger\">بله، بازگشایی شود</button>",
        })
        {
            Assert.Contains(part, azar);
        }

        Assert.DoesNotContain("بسته می‌ماند", azar);
        Assert.Contains("آذر ۱۴۰۵ بسته می‌ماند.", dey);
        Assert.DoesNotContain("موجودی اول صندوق", dey);
        Assert.Contains("ماه‌های پیش از آن بسته می‌ماند.", bahman);
    }

    [Fact]
    public async Task The_overview_reminds_while_a_month_is_ready()
    {
        await using var world = await SettingsWorld.Create();
        Assert.DoesNotContain("آماده بستن", await world.Page("/manager"));
        await world.Unit("3");

        var html = await world.Page("/manager");
        Assert.Contains($"<a class=\"list-row\" href=\"{CloseAzar}\">", html);
        Assert.Contains("<strong>آذر ۱۴۰۵ آماده بستن است</strong>", html);
        Assert.Contains("اگر ثبت‌های آن کامل است، ماه را ببندید.", html);
        Assert.True(html.IndexOf("موجودی صندوق", StringComparison.Ordinal) < html.IndexOf("آماده بستن", StringComparison.Ordinal));
        var settings = await world.Page("/manager/settings");
        Assert.Contains("آذر ۱۴۰۵ آماده بستن است</span>", settings);
        Assert.True(settings.IndexOf("بستن ماه‌ها", StringComparison.Ordinal) < settings.IndexOf("دسته‌های هزینه", StringComparison.Ordinal));

        await ClosedWorld.Close(world);
        Assert.DoesNotContain("آماده بستن", await world.Page("/manager"));
    }

    [Fact]
    public async Task The_overview_counts_the_months_that_wait()
    {
        await using var world = await Later(65);
        await world.Unit("3");

        Assert.Contains("۳ ماه آماده بستن است. ماه‌ها به ترتیب بسته می‌شوند.", await world.Page("/manager"));
    }

    [Fact]
    public async Task A_failure_to_read_offers_to_try_again()
    {
        await using var world = await SettingsWorld.Create();
        await world.InDatabase(database => database.Database.ExecuteSqlRawAsync("DROP TABLE MonthClosings"));

        var months = await world.Page(Months);
        var check = await world.Page(CloseAzar);

        Assert.Contains("ماه‌ها دریافت نشد. دوباره تلاش کنید.", months);
        Assert.Contains($"href=\"{Months}\">تلاش دوباره</a>", months);
        Assert.Contains("اطلاعات آذر ۱۴۰۵ دریافت نشد. دوباره تلاش کنید.", check);
        Assert.Contains($"href=\"{CloseAzar}\">تلاش دوباره</a>", check);
    }

    // Closing, reopening and everything that stays possible leave the closed month as it was.
    [Fact]
    public async Task No_balance_or_fund_changes_by_closing_or_by_what_stays_possible()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.SaveBalances("5000", (await world.Holding(unit, AccountKind.Monthly), "300", "owes"));
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/10", TenantName, Tenant);
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields("1000", "1405/09/05", paid: true));
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields("701", "1405/09/20"));
        await Pay(world, unit, "150", "1405/09/21");
        var (azar, now) = (await End(world), await Now(world));

        await TestApp.Submit(world.Manager, CloseAzar, []);
        Assert.Equal((azar, now), (await End(world), await Now(world)));
        await TestApp.Submit(world.Manager, ReopenAzar, []);
        Assert.Equal((azar, now), (await End(world), await Now(world)));
        await TestApp.Submit(world.Manager, CloseAzar, []);

        var page = $"/manager/units/{unit}";
        await Sent(world, page, "unit-weight", new() { ["Input.Weight"] = "2.5" });
        await Sent(world, page, "unit-number", new() { ["Rename.Number"] = "33" });
        await Sent(world, "/manager/settings/categories/2", null, new() { ["Input.Name"] = "نام دیگر" });
        var owner = await Person(world, Owner);
        await Sent(world, $"{page}/people/{owner}/edit", null,
            new() { ["Input.Name"] = "نام تازه نمونه", ["Input.Phone"] = "09120000031" });
        await Sent(world, $"{page}/people/{owner}/password", null, new() { ["Input.Password"] = "second-pass-2" });
        var added = await world.Unit("9", "مریم فرضی", "09120000021");
        await Sent(world, $"/manager/units/{added}", "unit-occupancy", []);

        Assert.Equal(now, (await Now(world)).Replace($"{added}:0/0 ", ""));
        Assert.Equal(azar, (await End(world)).Replace($"{added}:0/0 ", ""));
        Assert.Equal(0, await world.InDatabase(database => database.ExpenseShares.CountAsync(s => s.UnitId == added)));

        // A change on the first open day passes the account on and leaves the closed month too.
        await world.Change($"{page}/change-tenant", "1405/10/01", NextName, Next);
        Assert.Equal(azar, (await End(world)).Replace($"{added}:0/0 ", ""));
    }

    private static Task<string> End(SettingsWorld world) => Totals(world, Day(9, 30));

    private static async Task<string> Now(SettingsWorld world) => await Totals(world, null)
        + await world.InDatabase(database => Task.FromResult($"fund {database.FundBalance()}"));

    // Each unit with what everyone has on the day in its two accounts, which people need not be named for.
    private static Task<string> Totals(SettingsWorld world, DateOnly? day) => world.InDatabase(database =>
        Task.FromResult(string.Concat(database.Units.Select(u => u.Id).ToList().Select(unit =>
        {
            var ledger = new UnitLedger(database, unit);
            var rows = ledger.BalancesAt(Day(9, 30))
                .Select(row => (row.Kind, Balance: day is null ? ledger.Balance(row.Person, row.Kind) : row.Balance));
            return $"{unit}:{string.Join(',', rows.Where(r => r.Kind == AccountKind.Monthly).Select(r => r.Balance))}/"
                + $"{string.Join(',', rows.Where(r => r.Kind == AccountKind.Project).Select(r => r.Balance))} ";
        }))));

    private static async Task Sent(SettingsWorld world, string address, string? form, Dictionary<string, string> fields)
    {
        var html = await world.Manager.GetStringAsync(address);
        if (form is not null)
        {
            html = Regex.Matches(html, "<form.*?</form>", RegexOptions.Singleline).Select(match => match.Value)
                .Single(part => part.Contains($"value=\"{form}\""));
        }

        var response = await TestApp.Post(world.Manager, address, html, fields);
        Assert.True(response.StatusCode == HttpStatusCode.Redirect || (await TestApp.Read(response)).Contains("alert success"), address);
        world.Clock.Advance(TimeSpan.FromSeconds(1));
    }

    // A world this many days after 1405/10/06, with the manager signed in then.
    private static async Task<SettingsWorld> Later(int days)
    {
        var world = await SettingsWorld.Create();
        world.Clock.Advance(TimeSpan.FromDays(days));
        await TestApp.SignIn(world.Manager, TestApp.Manager, TestApp.Password);
        return world;
    }

    private static string[] Rows(string html) => Regex.Matches(
            Regex.Match(html, "<ul class=\"list\">.*?</ul>", RegexOptions.Singleline).Value,
            "<li.*?</li>", RegexOptions.Singleline)
        .Select(match => Text(match.Value)).ToArray();

    private static string Text(string html) =>
        Regex.Replace(Regex.Replace(html, "<[^>]+>", " "), "\\s+", " ").Trim();

    private static string Location(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var path = TestApp.PathOf(response.Headers.Location);
        return path.StartsWith('/') ? path : "/" + path;
    }
}
