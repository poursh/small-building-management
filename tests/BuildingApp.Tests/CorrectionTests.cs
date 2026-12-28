using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

// Adding a tenant from a date and correcting a wrong entry: docs/design/issue-9/notes.md.
// All names and numbers are invented. The clock of these tests stands at 1405/10/06.
public class CorrectionTests
{
    private const string Owner = "09120000011";
    private const string Tenant = "09120000012";
    private const string Next = "09120000013";
    private const string Fourth = "09120000014";
    private const string OwnerName = "سارا نمونه";
    private const string TenantName = "بابک آزمایشی";
    private const string NextName = "نیما فرضی";
    private const string FourthName = "ترانه مثالی";
    private const string Pass = "first-pass-1";
    private const string Summary = "ادامه ممکن نیست. موارد زیر را درست کنید.";
    private const string WrongSignIn = "شماره موبایل یا رمز عبور درست نیست.";

    private const AccountKind Monthly = AccountKind.Monthly;
    private const AccountKind Project = AccountKind.Project;

    private static readonly DateOnly Start = Day(9, 1);

    [Fact]
    public async Task The_add_tenant_form_is_the_approved_one()
    {
        await using var world = await World.Create();

        var html = await world.Page("tenant");

        foreach (var part in new[]
        {
            "<h1>افزودن مستأجر · واحد ۳</h1>", "مستأجر تازه</h2>",
            "<p>حساب ماهانه واحد از تاریخ تحویل به نام مستأجر است و حساب عمرانی با مالک می‌ماند.</p>",
            "<p>اگر اشتباه ثبت شد، از «اصلاح ثبت اشتباه» درستش کنید.</p>",
            ">تاریخ تحویل</label>", "value=\"۱۴۰۵/۱۰/۰۶\"",
            "روزی که واحد تحویل مستأجر شد. اگر از آغاز ثبت‌ها در واحد است، ۱۴۰۵/۰۹/۰۱ بنویسید.",
            "اگر این شماره قبلاً ثبت شده، همان حساب استفاده می‌شود.", "دست‌کم ۸ نویسه. برای حساب موجود خالی بگذارید.",
            ">ادامه و بررسی</button>",
        })
        {
            Assert.Contains(part, html);
        }

        Assert.DoesNotContain("type=\"checkbox\"", html);
    }

    [Fact]
    public async Task A_tenant_from_a_date_is_confirmed_then_saved()
    {
        await using var world = await World.Create();
        await world.SetEmpty();

        var confirm = await world.Review("tenant", "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);
        var shown = WebUtility.HtmlDecode(confirm);

        foreach (var part in new[]
        {
            "پیش از ثبت، بررسی کنید.", "۱۴۰۵/۱۰/۰۱", NextName, "۰۹۱۲۰۰۰۰۰۱۳", OwnerName,
            $"حساب ماهانه واحد ۳ از این تاریخ به نام <bdi>{NextName}</bdi> است.",
            $"حساب عمرانی با <bdi>{OwnerName}</bdi> می‌ماند.",
            "آنچه پیش از این تاریخ است به نام مستأجر تازه نمی‌رود.", "مستأجر تازه با مانده صفر شروع می‌کند.",
            ">ثبت مستأجر</button>", ">برگشت و اصلاح</button>",
        })
        {
            Assert.Contains(part, shown);
        }

        Assert.DoesNotContain(Pass, shown);
        Assert.Equal(1, await world.Accounts(Owner, Next));

        var response = await world.Save("tenant", confirm);

        Assert.Equal($"{world.Unit}?saved=tenant", TestApp.PathOf(response.Headers.Location));
        await world.AssertHoldings(
            (Monthly, Owner, Start, Day(10, 1)), (Monthly, Next, Day(10, 1), null), (Project, Owner, Start, null));
        var html = await world.Page("?saved=tenant");
        Assert.Contains("✓ مستأجر ذخیره شد.", html);
        Assert.Matches("<dt>از تاریخ</dt>\\s*<dd>۱۴۰۵/۱۰/۰۱</dd>", html);
        Assert.False(await world.IsEmpty());
    }

    [Fact]
    public async Task A_tenant_can_come_on_the_day_the_last_one_left_but_not_before()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۰۱", TenantName, Tenant);
        await world.Change("change-tenant", "۱۴۰۵/۱۰/۰۱", "", "", "", noNew: true);

        var early = WebUtility.HtmlDecode(await world.Review("tenant", "۱۴۰۵/۰۹/۳۰", NextName, Next, Pass));
        await world.AddTenant("۱۴۰۵/۱۰/۰۱", NextName, Next);

        Assert.Contains(Summary, early);
        Assert.Contains("تاریخ باید ۱۴۰۵/۱۰/۰۱ یا پس از آن باشد؛ مستأجر پیشین تا پیش از آن ثبت است.", early);
        await world.AssertHoldings(
            (Monthly, Tenant, Start, Day(10, 1)), (Monthly, Next, Day(10, 1), null), (Project, Owner, Start, null));
    }

    [Theory]
    [InlineData("")]
    [InlineData("۱۴۰۵/۱۳/۰۱")]
    public async Task An_unreadable_date_is_named(string date)
    {
        await using var world = await World.Create();

        var html = WebUtility.HtmlDecode(await world.Review("tenant", date, NextName, Next, Pass));

        Assert.Contains("تاریخ را به شکل ۱۴۰۵/۱۰/۰۶ بنویسید.", html);
    }

    [Fact]
    public async Task The_unit_page_offers_the_corrections_that_apply()
    {
        await using var world = await World.Create();
        var tenantLink = $"href=\"{world.Unit}/correct-tenant\">اصلاح ثبت اشتباه</a>";

        var without = await world.Page("");
        await world.AddTenant("۱۴۰۵/۰۹/۰۱", TenantName, Tenant);
        var with = await world.Page("");
        await world.Change("change-tenant", "۱۴۰۵/۱۰/۰۱", "", "", "", noNew: true);
        var left = await world.Page("");

        Assert.Contains($"href=\"{world.Unit}/correct-owner\">اصلاح ثبت اشتباه</a>", without);
        Assert.DoesNotContain(tenantLink, without);
        Assert.Contains(tenantLink, with);
        Assert.Contains(tenantLink, left);
        Assert.Contains($"href=\"{world.Unit}/tenant\">افزودن مستأجر</a>", left);
    }

    [Fact]
    public async Task The_right_person_takes_the_holding_and_the_wrong_one_is_shut_out()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۱۰/۰۱", TenantName, Tenant);
        var held = await world.HoldingIds(Tenant);
        var open = await world.SignedInAs(Tenant);

        var form = await world.Page("correct-tenant");
        var confirm = await world.Review("correct-tenant", "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);
        var shown = WebUtility.HtmlDecode(confirm);
        var response = await world.Save("correct-tenant", confirm);

        foreach (var part in new[]
        {
            "<h1>اصلاح مستأجر · واحد ۳</h1>",
            "فقط برای ثبت اشتباه است. اگر مستأجر واقعاً عوض شده است، «تغییر مستأجر» را بزنید.",
            "ثبت فعلی", "از تاریخ", "value=\"۱۴۰۵/۱۰/۰۱\"", "نفر درست</legend>",
            "اگر نفر درست ثبت شده، این سه را خالی بگذارید. برای غلط نام یا موبایل، «ویرایش نام و موبایل» را بزنید.",
            "اگر آخرین تغییر مستأجر اصلاً رخ نداده است:", ">برگرداندن آخرین ثبت</button>",
        })
        {
            Assert.Contains(part, form);
        }

        foreach (var part in new[]
        {
            "این اصلاح است، نه تغییر مستأجر. پیش از ثبت، بررسی کنید.", "مستأجر ثبت‌شده", "مستأجر درست",
            $"هرچه برای این دوره ثبت شده به نام <bdi>{NextName}</bdi> می‌شود.",
            $"<bdi>{TenantName}</bdi> در «پیشین‌ها» نمی‌آید.",
            $"<bdi>{TenantName}</bdi> دیگر به واحد ۳ دسترسی ندارد؛ اگر واحد دیگری نداشته باشد نمی‌تواند وارد شود.",
            ">ثبت اصلاح</button>", ">برگشت و اصلاح</button>",
        })
        {
            Assert.Contains(part, shown);
        }

        Assert.DoesNotContain("تاریخ درست", shown);
        Assert.Equal($"{world.Unit}?saved=correction", TestApp.PathOf(response.Headers.Location));
        var html = await world.Page("?saved=correction");
        Assert.Contains("✓ ثبت واحد ۳ اصلاح شد.", html);
        Assert.DoesNotContain("پیشین‌ها", html);
        await world.AssertHoldings(
            (Monthly, Owner, Start, Day(10, 1)), (Monthly, Next, Day(10, 1), null), (Project, Owner, Start, null));
        // The holding stays, with what will be attached to it; only its person changes.
        Assert.Equal(held, await world.HoldingIds(Next));
        await world.AssertShutOut(open, Tenant);
        await world.AssertSignsIn(Next);
    }

    [Theory]
    [InlineData("۱۴۰۵/۰۹/۲۰")]
    [InlineData("۱۴۰۵/۱۰/۰۴")]
    [InlineData("۱۴۰۵/۰۹/۰۱")] // The owner's own period can be replaced from its first day.
    public async Task The_date_of_an_arrival_moves_with_the_period_before_it(string date)
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۱۰/۰۱", TenantName, Tenant);
        Assert.True(JalaliDate.TryParse(date, out var parsed));
        var day = parsed!.ToDateOnly();

        var confirm = await world.Review("correct-tenant", date, "", "", "");
        await world.Save("correct-tenant", confirm);

        Assert.Contains($"آغاز دوره از ۱۴۰۵/۱۰/۰۱ به {date} می‌رود.", WebUtility.HtmlDecode(confirm));
        if (day == Start)
        {
            await world.AssertHoldings((Monthly, Tenant, Start, null), (Project, Owner, Start, null));
        }
        else
        {
            await world.AssertHoldings(
                (Monthly, Owner, Start, day), (Monthly, Tenant, day, null), (Project, Owner, Start, null));
        }
    }

    [Fact]
    public async Task A_tenancy_is_not_emptied_by_moving_the_next_one()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۱۰", TenantName, Tenant);
        await world.Change("change-tenant", "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);

        var html = WebUtility.HtmlDecode(await world.Review("correct-tenant", "۱۴۰۵/۰۹/۱۰", "", "", ""));

        Assert.Contains("تاریخ باید ۱۴۰۵/۰۹/۱۱ یا پس از آن باشد.", html);
    }

    [Theory]
    [InlineData("۱۴۰۵/۱۰/۰۷", "", "", "", "تاریخ آینده پذیرفته نمی‌شود.")]
    [InlineData("۱۴۰۵/۱۰/۰۱", TenantName, Tenant, "",
        "این شماره همین مستأجر است. برای نام یا موبایل، «ویرایش نام و موبایل» را بزنید.")]
    [InlineData("۱۴۰۵/۱۰/۰۱", OwnerName, Owner, "", "این شماره مالک همین واحد است.")]
    [InlineData("۱۴۰۵/۱۰/۰۱", "", Next, Pass, "نام را وارد کنید.")]
    public async Task A_wrong_correction_goes_no_further(
        string date, string name, string phone, string password, string message)
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۱۰/۰۱", TenantName, Tenant);

        var html = WebUtility.HtmlDecode(await world.Review("correct-tenant", date, name, phone, password));

        Assert.Contains(Summary, html);
        Assert.Contains(message, html);
        Assert.DoesNotContain("ثبت اصلاح</button>", html);
    }

    [Theory]
    [InlineData("correct-tenant", "change-tenant", TenantName, Tenant,
        "این شماره مستأجر پیشین است. اگر مستأجر عوض نشده است، «برگرداندن آخرین ثبت» را بزنید.")]
    [InlineData("correct-owner", "change-owner", OwnerName, Owner,
        "این شماره مالک پیشین است. اگر مالک عوض نشده است، «برگرداندن آخرین ثبت» را بزنید.")]
    public async Task The_previous_holder_is_not_the_right_person_but_an_undo(
        string page, string change, string name, string phone, string message)
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۰۱", TenantName, Tenant);
        await world.Change(change, "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);

        var html = WebUtility.HtmlDecode(await world.Review(page, "۱۴۰۵/۱۰/۰۱", name, phone, ""));

        Assert.Contains(message, html);
        Assert.DoesNotContain("ثبت اصلاح</button>", html);
    }

    [Fact]
    public async Task A_correction_with_nothing_different_says_so()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۱۰/۰۱", TenantName, Tenant);

        var html = WebUtility.HtmlDecode(await world.Review("correct-tenant", "۱۴۰۵/۱۰/۰۱", "", "", ""));

        Assert.Contains("چیزی تغییر نکرده است.", html);
        Assert.DoesNotContain(Summary, html);
        Assert.DoesNotContain("ثبت اصلاح</button>", html);
    }

    [Fact]
    public async Task Undoing_an_added_tenant_gives_the_monthly_account_back_to_the_owner()
    {
        await using var world = await World.Create();
        var before = await world.HoldingIds(Owner);
        await world.AddTenant("۱۴۰۵/۱۰/۰۱", TenantName, Tenant);
        var open = await world.SignedInAs(Tenant);

        var confirm = await world.ReviewUndo("correct-tenant");
        var shown = WebUtility.HtmlDecode(confirm);
        var response = await world.Save("correct-tenant", confirm, "undo");

        foreach (var part in new[]
        {
            "آخرین ثبت برگردانده می‌شود، انگار هرگز رخ نداده است.", "ثبت فعلی", "از تاریخ",
            $"<bdi>{TenantName}</bdi> از واحد ۳ برداشته می‌شود و در «پیشین‌ها» نمی‌آید.",
            $"حساب ماهانه دوباره به نام <bdi>{OwnerName}</bdi> (مالک) است.",
            $"<bdi>{TenantName}</bdi> دیگر به واحد ۳ دسترسی ندارد؛",
            ">برگرداندن</button>", $"href=\"{world.Unit}/correct-tenant\">انصراف</a>",
        })
        {
            Assert.Contains(part, shown);
        }

        Assert.Equal($"{world.Unit}?saved=undo", TestApp.PathOf(response.Headers.Location));
        var html = await world.Page("?saved=undo");
        Assert.Contains("✓ آخرین ثبت برگردانده شد.", html);
        Assert.Contains("مستأجر ندارد. مالک ساکن است.", html);
        await world.AssertHoldings((Monthly, Owner, Start, null), (Project, Owner, Start, null));
        Assert.Equal(before, await world.HoldingIds(Owner));
        await world.AssertShutOut(open, Tenant);
    }

    [Fact]
    public async Task Undoing_a_change_of_tenant_brings_the_previous_tenant_back()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۰۱", TenantName, Tenant);
        await world.Change("change-tenant", "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);
        var open = await world.SignedInAs(Next);

        var confirm = await world.ReviewUndo("correct-tenant");
        await world.Save("correct-tenant", confirm, "undo");

        Assert.Contains(
            $"<bdi>{TenantName}</bdi> دوباره مستأجر واحد ۳ است و به آن دسترسی دارد.", WebUtility.HtmlDecode(confirm));
        await world.AssertHoldings((Monthly, Tenant, Start, null), (Project, Owner, Start, null));
        await world.AssertShutOut(open, Next);
        await world.AssertSignsIn(Tenant);
    }

    [Fact]
    public async Task The_date_of_a_departure_can_be_corrected_and_the_departure_undone()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۰۱", TenantName, Tenant);
        await world.Change("change-tenant", "۱۴۰۵/۱۰/۰۱", "", "", "", noNew: true);

        var form = await world.Page("correct-tenant");
        foreach (var part in new[]
        {
            "آخرین تغییر", "مستأجر پیشین", ">تاریخ تحویل درست</label>", "value=\"۱۴۰۵/۱۰/۰۱\"",
        })
        {
            Assert.Contains(part, form);
        }

        Assert.DoesNotContain("name=\"Input.Phone\"", form);

        foreach (var (date, day) in new[] { ("۱۴۰۵/۰۹/۲۰", Day(9, 20)), ("۱۴۰۵/۱۰/۰۳", Day(10, 3)) })
        {
            await world.Save("correct-tenant", await world.Review("correct-tenant", date, "", "", ""));

            await world.AssertHoldings(
                (Monthly, Tenant, Start, day), (Monthly, Owner, day, null), (Project, Owner, Start, null));
        }

        var client = world.App.Client();
        Assert.Contains(WrongSignIn, await TestApp.Read(await TestApp.SignIn(client, Tenant, Pass)));

        var confirm = await world.ReviewUndo("correct-tenant");
        await world.Save("correct-tenant", confirm, "undo");

        Assert.Contains(
            $"<bdi>{TenantName}</bdi> دوباره مستأجر واحد ۳ است و به آن دسترسی دارد.", WebUtility.HtmlDecode(confirm));
        await world.AssertHoldings((Monthly, Tenant, Start, null), (Project, Owner, Start, null));
        await world.AssertSignsIn(Tenant);
    }

    // A tenant came on the very day the last one left: the owner's period in between has no days.
    [Fact]
    public async Task Undoing_a_tenant_who_came_on_the_day_of_a_departure_leaves_the_departure()
    {
        await using var world = await World.Create();
        await world.LeaveAndCome("۱۴۰۵/۱۰/۰۱");

        var confirm = await world.ReviewUndo("correct-tenant");
        await world.Save("correct-tenant", confirm, "undo");

        var shown = WebUtility.HtmlDecode(confirm);
        Assert.Contains($"حساب ماهانه دوباره به نام <bdi>{OwnerName}</bdi> (مالک) است.", shown);
        Assert.DoesNotContain("دوباره مستأجر", shown);
        await world.AssertHoldings(
            (Monthly, Tenant, Start, Day(10, 1)), (Monthly, Owner, Day(10, 1), null), (Project, Owner, Start, null));
        Assert.Contains(WrongSignIn, await TestApp.Read(await TestApp.SignIn(world.App.Client(), Tenant, Pass)));
    }

    [Fact]
    public async Task Moving_an_arrival_later_than_a_departure_does_not_lengthen_the_old_tenancy()
    {
        await using var world = await World.Create();
        await world.LeaveAndCome("۱۴۰۵/۱۰/۰۱");

        var early = WebUtility.HtmlDecode(await world.Review("correct-tenant", "۱۴۰۵/۰۹/۳۰", "", "", ""));
        await world.Save("correct-tenant", await world.Review("correct-tenant", "۱۴۰۵/۱۰/۰۴", "", "", ""));

        Assert.Contains("تاریخ باید ۱۴۰۵/۱۰/۰۱ یا پس از آن باشد.", early);
        await world.AssertHoldings(
            (Monthly, Tenant, Start, Day(10, 1)), (Monthly, Owner, Day(10, 1), Day(10, 4)),
            (Monthly, Next, Day(10, 4), null), (Project, Owner, Start, null));
    }

    [Fact]
    public async Task An_arrival_moved_back_to_the_day_of_a_departure_keeps_the_departure()
    {
        await using var world = await World.Create();
        await world.LeaveAndCome("۱۴۰۵/۱۰/۰۴");

        await world.Save("correct-tenant", await world.Review("correct-tenant", "۱۴۰۵/۱۰/۰۱", "", "", ""));
        await world.Save("correct-tenant", await world.ReviewUndo("correct-tenant"), "undo");

        await world.AssertHoldings(
            (Monthly, Tenant, Start, Day(10, 1)), (Monthly, Owner, Day(10, 1), null), (Project, Owner, Start, null));
    }

    [Fact]
    public async Task A_departure_that_was_undone_is_no_longer_one()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۰۱", TenantName, Tenant);
        await world.Change("change-tenant", "۱۴۰۵/۱۰/۰۱", "", "", "", noNew: true);
        await world.Save("correct-tenant", await world.ReviewUndo("correct-tenant"), "undo");
        await world.Change("change-tenant", "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);

        await world.Save("correct-tenant", await world.ReviewUndo("correct-tenant"), "undo");

        await world.AssertHoldings((Monthly, Tenant, Start, null), (Project, Owner, Start, null));
    }

    [Fact]
    public async Task Undoing_a_sale_to_the_sitting_tenant_says_nothing_of_the_monthly_account()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۰۱", TenantName, Tenant);
        await world.Change("change-owner", "۱۴۰۵/۱۰/۰۱", TenantName, Tenant, "");

        var confirm = await world.ReviewUndo("correct-owner");
        await world.Save("correct-owner", confirm, "undo");

        Assert.DoesNotContain("حساب ماهانه", WebUtility.HtmlDecode(confirm));
        await world.AssertHoldings((Monthly, Tenant, Start, null), (Project, Owner, Start, null));
    }

    [Fact]
    public async Task The_first_owner_has_no_date_and_no_undo()
    {
        await using var world = await World.Create();

        var html = await world.Page("correct-owner");

        Assert.Contains("<h1>اصلاح مالک · واحد ۳</h1>", html);
        Assert.Contains("فقط برای ثبت اشتباه است. اگر مالک واقعاً عوض شده است، «تغییر مالک» را بزنید.", html);
        Assert.Contains("برای غلط نام یا موبایل، «ویرایش نام و موبایل» را بزنید.", html);
        Assert.DoesNotContain("name=\"Input.Date\"", html);
        Assert.DoesNotContain("برگرداندن", html);
    }

    [Fact]
    public async Task The_right_owner_takes_both_accounts()
    {
        await using var world = await World.Create();
        var open = await world.SignedInAs(Owner);

        await world.Save("correct-owner", await world.Review("correct-owner", null, NextName, Next, Pass));

        await world.AssertHoldings((Monthly, Next, Start, null), (Project, Next, Start, null));
        await world.AssertShutOut(open, Owner);
        await world.AssertSignsIn(Next);
    }

    [Theory]
    [InlineData(Owner, OwnerName, "این شماره همین مالک است. برای نام یا موبایل، «ویرایش نام و موبایل» را بزنید.")]
    [InlineData(Tenant, TenantName, "این شماره مستأجر همین واحد است.")]
    public async Task A_wrong_right_owner_is_named(string phone, string name, string message)
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۰۱", TenantName, Tenant);

        var html = WebUtility.HtmlDecode(await world.Review("correct-owner", null, name, phone, ""));

        Assert.Contains(message, html);
    }

    [Theory]
    [InlineData("۱۴۰۵/۰۹/۱۰")]
    [InlineData("۱۴۰۵/۱۰/۰۴")]
    public async Task The_date_of_an_owner_change_moves_the_owners_monthly_periods(string date)
    {
        await using var world = await World.Create();
        await world.Change("change-owner", "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);
        Assert.True(JalaliDate.TryParse(date, out var parsed));
        var day = parsed!.ToDateOnly();

        await world.Save("correct-owner", await world.Review("correct-owner", date, "", "", ""));

        await world.AssertHoldings(
            (Monthly, Owner, Start, day), (Monthly, Next, day, null),
            (Project, Owner, Start, day), (Project, Next, day, null));
    }

    // A tenant who bought and sold again: their one monthly period began as a tenancy.
    [Theory]
    [InlineData("۱۴۰۵/۱۰/۰۳")]
    [InlineData("۱۴۰۵/۱۰/۰۶")]
    public async Task An_owner_who_was_the_tenant_gives_up_the_monthly_account_on_the_corrected_date(string date)
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۰۱", TenantName, Tenant);
        await world.Change("change-owner", "۱۴۰۵/۱۰/۰۱", TenantName, Tenant, "");
        await world.Change("change-owner", "۱۴۰۵/۱۰/۰۵", NextName, Next, Pass);
        Assert.True(JalaliDate.TryParse(date, out var parsed));
        var day = parsed!.ToDateOnly();

        await world.Save("correct-owner", await world.Review("correct-owner", date, "", "", ""));

        await world.AssertHoldings(
            (Monthly, Tenant, Start, day), (Monthly, Next, day, null),
            (Project, Owner, Start, Day(10, 1)), (Project, Tenant, Day(10, 1), day), (Project, Next, day, null));
    }

    [Fact]
    public async Task A_former_owner_who_stayed_on_as_tenant_is_not_cut_off_by_an_earlier_sale()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۰۵", TenantName, Tenant);
        await world.Change("change-owner", "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);
        // The tenant since then was in fact the old owner.
        await world.Save("correct-tenant",
            await world.Review("correct-tenant", "۱۴۰۵/۰۹/۰۵", OwnerName, Owner, ""));

        await world.Save("correct-owner", await world.Review("correct-owner", "۱۴۰۵/۰۹/۰۹", "", "", ""));

        await world.AssertHoldings(
            (Monthly, Owner, Start, Day(9, 5)), (Monthly, Owner, Day(9, 5), null),
            (Project, Owner, Start, Day(9, 9)), (Project, Next, Day(9, 9), null));
    }

    // The owner's monthly periods follow the owner around a tenancy.
    [Fact]
    public async Task An_owner_date_moved_across_a_tenancy_leaves_the_tenancy_alone()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۱۰", TenantName, Tenant);
        await world.Change("change-tenant", "۱۴۰۵/۰۹/۲۰", "", "", "", noNew: true);
        await world.Change("change-owner", "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);

        await world.Save("correct-owner", await world.Review("correct-owner", "۱۴۰۵/۰۹/۰۵", "", "", ""));

        await world.AssertHoldings(
            (Monthly, Owner, Start, Day(9, 5)), (Monthly, Next, Day(9, 5), Day(9, 10)),
            (Monthly, Tenant, Day(9, 10), Day(9, 20)), (Monthly, Next, Day(9, 20), null),
            (Project, Owner, Start, Day(9, 5)), (Project, Next, Day(9, 5), null));
    }

    [Fact]
    public async Task Undoing_an_owner_change_brings_the_previous_owner_back()
    {
        await using var world = await World.Create();
        var before = await world.HoldingIds(Owner);
        await world.Change("change-owner", "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);
        var open = await world.SignedInAs(Next);

        var form = await world.Page("correct-owner");
        var confirm = await world.ReviewUndo("correct-owner");
        await world.Save("correct-owner", confirm, "undo");

        Assert.Contains(">تاریخ انتقال</label>", form);
        Assert.Contains("اگر آخرین تغییر مالک اصلاً رخ نداده است:", form);
        Assert.Contains(
            $"<bdi>{OwnerName}</bdi> دوباره مالک واحد ۳ است و به آن دسترسی دارد.", WebUtility.HtmlDecode(confirm));
        await world.AssertHoldings((Monthly, Owner, Start, null), (Project, Owner, Start, null));
        Assert.Equal(before, await world.HoldingIds(Owner));
        await world.AssertShutOut(open, Next);
        await world.AssertSignsIn(Owner);
    }

    // The sides are separate: the tenant's arrival can still be undone after the unit was sold.
    [Fact]
    public async Task Undoing_a_tenant_after_a_sale_splits_the_monthly_account_between_the_owners()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۱۰", TenantName, Tenant);
        await world.Change("change-owner", "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);

        await world.Save("correct-tenant", await world.ReviewUndo("correct-tenant"), "undo");

        await world.AssertHoldings(
            (Monthly, Owner, Start, Day(10, 1)), (Monthly, Next, Day(10, 1), null),
            (Project, Owner, Start, Day(10, 1)), (Project, Next, Day(10, 1), null));
    }

    [Fact]
    public async Task An_undo_sent_twice_undoes_once()
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۱۰", TenantName, Tenant);
        await world.Change("change-tenant", "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass);
        var confirm = await world.ReviewUndo("correct-tenant");

        await world.Save("correct-tenant", confirm, "undo");
        var again = await world.Save("correct-tenant", confirm, "undo");

        Assert.Equal($"{world.Unit}?saved=undo", TestApp.PathOf(again.Headers.Location));
        Assert.Equal(3, await world.Count());
    }

    [Theory]
    [InlineData("change-tenant")]
    [InlineData("correct-tenant")]
    public async Task A_stale_confirmation_for_someone_else_says_nothing_was_done(string page)
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۱۰", TenantName, Tenant);
        var stale = await world.Review(page, "۱۴۰۵/۱۰/۰۱", FourthName, Fourth, Pass);
        await world.Save(page, await world.Review(page, "۱۴۰۵/۱۰/۰۱", NextName, Next, Pass));
        var before = await world.Count();

        var response = await world.Save(page, stale);

        Assert.Equal(world.Unit, TestApp.PathOf(response.Headers.Location));
        Assert.Equal(before, await world.Count());
    }

    [Theory]
    [InlineData("change-owner/", "تغییر مالک · واحد ۳")]
    [InlineData("Change-Owner", "تغییر مالک · واحد ۳")]
    [InlineData("correct-owner/", "اصلاح مالک · واحد ۳")]
    public async Task The_address_decides_the_side_however_it_is_written(string page, string title)
    {
        await using var world = await World.Create();
        await world.AddTenant("۱۴۰۵/۰۹/۱۰", TenantName, Tenant);

        Assert.Contains($"<h1>{title}</h1>", await world.Page(page));
    }

    private static DateOnly Day(int month, int day) => new JalaliDate(1405, month, day).ToDateOnly();

    // Unit 3 with an owner since the start of the records.
    private sealed class World : IAsyncDisposable
    {
        private readonly TestClock clock = new();
        private int unitId;

        private World() => App = new(clock);

        public TestApp App { get; }

        public HttpClient Manager { get; private set; } = null!;

        public string Unit => $"/manager/units/{unitId}";

        public static async Task<World> Create()
        {
            var world = new World();
            world.Manager = await world.App.SignedIn(TestApp.Manager);
            await TestApp.Submit(world.Manager, "/manager/units/new", new()
            {
                ["Input.Number"] = "3", ["Input.Weight"] = "1", ["Input.Name"] = OwnerName,
                ["Input.Phone"] = Owner, ["Input.Password"] = Pass,
            });
            world.unitId = await world.InDatabase(database => database.Units.Select(unit => unit.Id).SingleAsync());
            return world;
        }

        public async Task<string> Page(string page)
        {
            var response = await Manager.GetAsync(page.StartsWith('?') || page == "" ? Unit + page : $"{Unit}/{page}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await TestApp.Read(response);
        }

        // The page the first step answers, as sent.
        public async Task<string> Review(
            string page, string? date, string name, string phone, string password, bool noNew = false)
        {
            var fields = new Dictionary<string, string>
            {
                ["Input.Name"] = name, ["Input.Phone"] = phone, ["Input.Password"] = password,
            };
            if (date is not null)
            {
                fields["Input.Date"] = date;
            }

            if (noNew)
            {
                fields["Input.NoNew"] = "true";
            }

            // The correction pages have two forms; only the first, the page's own, is sent.
            var address = $"{Unit}/{page}";
            var form = Regex.Match(await Manager.GetStringAsync(address), "<form.*?</form>", RegexOptions.Singleline).Value;
            var response = await TestApp.Post(Manager, address, form, fields);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.ReadAsStringAsync();
        }

        public async Task<string> ReviewUndo(string page)
        {
            var address = $"{Unit}/{page}";
            var form = Regex.Matches(await Manager.GetStringAsync(address), "<form.*?</form>", RegexOptions.Singleline)
                .Select(match => match.Value)
                .Single(html => WebUtility.HtmlDecode(html).Contains(">برگرداندن آخرین ثبت</button>"));
            var response = await TestApp.Post(Manager, address, form, new() { ["Input.Step"] = "undo" });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.ReadAsStringAsync();
        }

        public async Task<HttpResponseMessage> Save(string page, string confirm, string kind = "")
        {
            var response = await TestApp.Post(Manager, $"{Unit}/{page}", confirm, new() { ["Input.Step"] = "save" });
            // An open session is checked again once time has passed since it was made.
            clock.Advance(TimeSpan.FromSeconds(1));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            return response;
        }

        public async Task Change(
            string page, string date, string name, string phone, string password, bool noNew = false) =>
            await Save(page, await Review(page, date, name, phone, password, noNew));

        public async Task AddTenant(string date, string name, string phone) =>
            await Save("tenant", await Review("tenant", date, name, phone, Pass));

        // The first tenant leaves on 1 Dey, and the next one comes on the date given.
        public async Task LeaveAndCome(string date)
        {
            await AddTenant("۱۴۰۵/۰۹/۰۱", TenantName, Tenant);
            await Change("change-tenant", "۱۴۰۵/۱۰/۰۱", "", "", "", noNew: true);
            await AddTenant(date, NextName, Next);
        }

        public async Task SetEmpty()
        {
            using var scope = App.Factory.Services.CreateScope();
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await database.Units.SingleAsync()).IsEmpty = true;
            await database.SaveChangesAsync();
        }

        public Task<bool> IsEmpty() => InDatabase(database => database.Units.Select(unit => unit.IsEmpty).SingleAsync());

        public async Task<HttpClient> SignedInAs(string phone)
        {
            var client = App.Client();
            await TestApp.SignIn(client, phone, Pass);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/account")).StatusCode);
            return client;
        }

        public async Task AssertShutOut(HttpClient open, string phone)
        {
            Assert.StartsWith("/sign-in", TestApp.PathOf((await open.GetAsync("/account")).Headers.Location));
            var response = await TestApp.SignIn(App.Client(), phone, Pass);
            Assert.Contains(WrongSignIn, await TestApp.Read(response));
        }

        public async Task AssertSignsIn(string phone) =>
            Assert.Equal(HttpStatusCode.Redirect, (await TestApp.SignIn(App.Client(), phone, Pass)).StatusCode);

        public Task<int> Accounts(params string[] phones) =>
            InDatabase(database => database.Users.CountAsync(user => phones.Contains(user.UserName)));

        public Task<int> Count() => InDatabase(database => database.Holdings.CountAsync());

        public Task<List<int>> HoldingIds(string phone) => InDatabase(database => (
            from holding in database.Holdings
            join user in database.Users on holding.PersonId equals user.Id
            where user.UserName == phone
            orderby holding.Id
            select holding.Id).ToListAsync());

        public async Task AssertHoldings(params (AccountKind Kind, string Phone, DateOnly From, DateOnly? Until)[] expected)
        {
            var actual = await InDatabase(database => (
                from holding in database.Holdings
                join user in database.Users on holding.PersonId equals user.Id
                orderby holding.Kind, holding.From
                select new { holding.Kind, user.UserName, holding.From, holding.Until }).ToListAsync());
            Assert.Equal(expected, actual.Select(h => (h.Kind, h.UserName!, h.From, h.Until)));
        }

        private async Task<T> InDatabase<T>(Func<AppDbContext, Task<T>> read)
        {
            using var scope = App.Factory.Services.CreateScope();
            return await read(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        public ValueTask DisposeAsync() => App.DisposeAsync();
    }
}
