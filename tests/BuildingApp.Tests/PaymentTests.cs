using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// Recording, correcting and cancelling payments: docs/design/issue-15/notes.md. All names, numbers
// and amounts are invented. The clock of these tests stands at 1405/10/06.
public class PaymentTests
{
    private const string Summary = "ذخیره نشد. موارد زیر را درست کنید.";
    private const string CheckPayer = "پرداخت‌کننده را بررسی کنید و دوباره ذخیره کنید.";
    private const string Hint = "کسی که در تاریخ پرداخت این حساب را دارد. برای بدهی قدیمی، نفر پیشین را انتخاب کنید.";

    [Fact]
    public async Task The_form_is_the_approved_one()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("3");

        var html = await world.Page(New);

        var places = new[]
        {
            "<h1>پرداخت تازه</h1>", ">واحد</label>", "<legend>حساب</legend>", ">تاریخ</label>",
            ">نمایش پرداخت‌کننده</button>", ">پرداخت‌کننده</label>", "اول واحد را انتخاب کنید",
            ">مبلغ (ریال)</label>", ">توضیح (اختیاری)</label>", ">ذخیره</button>", ">ذخیره و ثبت بعدی</button>",
        }.Select(part => html.IndexOf(part, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, places);
        Assert.Equal(places.Order(), places);
        Assert.Contains($"<a href=\"{List}\">→ بازگشت</a>", html);
        Assert.Contains("value=\"۱۴۰۵/۱۰/۰۶\"", html);
        Assert.Matches("value=\"monthly\" checked", html);
        Assert.DoesNotContain("<nav", html);
        Assert.DoesNotContain("aria-invalid", html);
        // Enter saves: the first submit button of the form is not the payer button.
        Assert.Matches("<form[^>]*>(?:(?!<button).)*<button type=\"submit\" class=\"default-submit\"",
            html.ReplaceLineEndings(" "));
    }

    [Fact]
    public async Task The_payer_is_the_holder_on_the_date_with_their_balance()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields(amount: "300", date: "1405/10/03"));

        var now = WebUtility.HtmlDecode(await Show(world, Fields(unit)));
        var before = WebUtility.HtmlDecode(await Show(world, Fields(unit, date: "1405/10/01")));

        Assert.Contains($">{TenantName} (مستأجر)</option>", now);
        Assert.Equal(await Person(world, Tenant), Payer(now));
        Assert.Contains("مانده ماهانه او: ۳۰۰ ریال بدهکار", now);
        Assert.Contains(Hint, now);
        // The owner held the account before, and is not the holder now.
        Assert.Contains($">{OwnerName} (مالک", now);
        Assert.Equal(await Person(world, Owner), Payer(before));
        // Who came after the date is not listed.
        Assert.DoesNotContain(TenantName, before);
    }

    [Fact]
    public async Task A_former_holder_can_be_chosen_and_is_warned_about()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world, "1405/10/02");
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/04", NextName, Next);

        var page = await Show(world, Fields(unit));
        // Chosen on the form that lists them.
        var chosen = await (await TestApp.Post(world.Manager, New, page,
            new(Fields(unit)) { ["Input.Payer"] = await Person(world, Tenant), ["Input.Show"] = "true" }))
            .Content.ReadAsStringAsync();
        var response = await Save(world, Fields(unit), Tenant);

        Assert.Contains($">{TenantName} (مستأجر پیشین)</option>", WebUtility.HtmlDecode(page));
        Assert.Matches("<div[^>]*data-payer-note=\"[^\"]*\"[^>]*hidden", page);
        Assert.Equal(await Person(world, Tenant), Payer(chosen));
        Assert.Contains(
            $"در این تاریخ حساب ماهانه به نام <bdi>{NextName}</bdi> است. این پرداخت به حساب <bdi>{TenantName}</bdi> می‌رود.",
            WebUtility.HtmlDecode(chosen));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var stored = Assert.Single(await Stored(world));
        Assert.Equal(await world.Holding(unit, AccountKind.Monthly, Day(10, 3)), stored.HoldingId);
        Assert.Contains($"واحد ۳ · <bdi>{TenantName}</bdi>", await world.Page($"{List}?month=1405-10"));
    }

    [Fact]
    public async Task A_unit_without_an_owner_cannot_be_paid_for()
    {
        await using var world = await SettingsWorld.Create();
        await UnitScreenTests.Seed(world.App, ("5", 1m));

        var html = WebUtility.HtmlDecode(await Show(world, Fields(1)));

        Assert.Contains("مالک واحد ۵ ثبت نشده است. برای ثبت پرداخت، اول مالک را ثبت کنید.", html);
        Assert.Contains("href=\"/manager/units/1/owner\">ثبت مالک واحد ۵</a>", html);
        Assert.Matches("class=\"button primary\" disabled[^>]*>ذخیره</button>", html);
        Assert.Matches("class=\"button secondary\" disabled[^>]*>ذخیره و ثبت بعدی</button>", html);

        var response = await Save(world, Fields(1));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await Stored(world));
    }

    [Fact]
    public async Task A_payer_the_manager_has_not_seen_is_not_saved()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        // Seen for a day of the owner, sent for a day of the tenant.
        var seen = await Show(world, Fields(unit, date: "1405/10/01"));
        var fields = new Dictionary<string, string>(Fields(unit)) { ["Input.Payer"] = Payer(seen) };

        var response = await TestApp.Post(world.Manager, New, seen, fields);
        var html = await TestApp.Read(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(CheckPayer, html);
        Assert.Contains($">{TenantName} (مستأجر)</option>", html);
        Assert.Empty(await Stored(world));
        // Without any look at the payer, as from a fresh form with no script.
        var fresh = await TestApp.Submit(world.Manager, New, Fields(unit));
        Assert.Contains(CheckPayer, await TestApp.Read(fresh));
        Assert.Empty(await Stored(world));
    }

    // The form is from before the tenant changed; the amount is typed on it.
    [Fact]
    public async Task A_holder_who_changed_while_the_form_was_open_is_not_saved()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        var open = await Show(world, Fields(unit));
        var former = Payer(open);
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/04", NextName, Next);

        var response = await TestApp.Post(
            world.Manager, New, open, new(Fields(unit, "4321")) { ["Input.Payer"] = former });
        var refused = await response.Content.ReadAsStringAsync();
        var html = WebUtility.HtmlDecode(refused);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(CheckPayer, html);
        Assert.Contains("value=\"4321\"", html);
        Assert.Equal(await Person(world, Next), Payer(refused));
        Assert.Empty(await Stored(world));

        // The former holder, chosen now with the warning on the page, is accepted.
        Assert.Contains($"data-payer-note=\"{former}\"", refused);
        var chosen = await TestApp.Post(
            world.Manager, New, refused, new(Fields(unit, "4321")) { ["Input.Payer"] = former });

        Assert.Equal(HttpStatusCode.Redirect, chosen.StatusCode);
        Assert.Single(await Stored(world));
    }

    // The one chosen holds the account by the time of saving, which the form did not show.
    [Fact]
    public async Task A_chosen_former_holder_who_holds_the_account_again_is_asked_about()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        var open = await Show(world, Fields(unit));
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/04", noNew: true);

        var response = await TestApp.Post(
            world.Manager, New, open, new(Fields(unit)) { ["Input.Payer"] = await Person(world, Owner) });

        Assert.Contains(CheckPayer, await TestApp.Read(response));
        Assert.Empty(await Stored(world));
    }

    [Fact]
    public async Task A_saved_payment_is_shown_on_the_list_of_its_month()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("10", "امید آزمایشی");
        var fields = new Dictionary<string, string>(Fields(unit, "۱٬۵۰۰٬۰۰۰", "1405/09/12"))
        {
            ["Input.Description"] = "  نمونه  ",
        };

        var response = await Save(world, fields);

        var address = TestApp.PathOf(response.Headers.Location);
        Assert.StartsWith($"{List}?month=1405-09&", address);
        var html = await world.Page(address);
        Assert.Contains(
            "<div class=\"alert success\" role=\"status\">✓ پرداخت <span class=\"amount\">۱٬۵۰۰٬۰۰۰ ریال</span> برای واحد ۱۰، <bdi>امید آزمایشی</bdi>، ثبت شد.</div>",
            html);
        Assert.Contains("واحد ۱۰ · <bdi>امید آزمایشی</bdi>", html);
        Assert.Contains("۱۴۰۵/۰۹/۱۲ · ماهانه", html);
        Assert.Contains($"ثبت‌شده {ForwardArrowTests.Arrow}", html);
        Assert.Contains("جمع پرداخت‌های آذر", html);
        var stored = Assert.Single(await Stored(world));
        Assert.Equal((1500000L, Day(9, 12), "نمونه"), (stored.Amount, stored.Date, stored.Description));
    }

    [Fact]
    public async Task The_month_total_leaves_out_cancelled_payments_which_stay_listed()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await Pay(world, unit, "700");
        var cancelled = await Pay(world, unit, "50");
        await Cancel(world, cancelled);

        var html = await world.Page(List);

        Assert.Matches("جمع پرداخت‌های دی</dt>\\s*<dd>۷۰۰ ریال</dd>", html);
        Assert.Contains("✕</span> لغوشده", html);
        Assert.Contains("۵۰ ریال", html);
        Assert.Contains($"href=\"{New}\">ثبت پرداخت تازه</a>", html);
    }

    [Fact]
    public async Task An_empty_month_says_so()
    {
        await using var world = await SettingsWorld.Create();

        var html = await world.Page(List);

        Assert.Contains("پرداختی در این ماه ثبت نشده", html);
        Assert.Contains("با دکمه «ثبت پرداخت تازه» وارد کنید.", html);
        Assert.Contains("<nav", html);
    }

    [Fact]
    public async Task Save_and_next_keeps_the_date_and_account_and_clears_the_rest()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var fields = new Dictionary<string, string>(Fields(unit, "900", "1405/10/02", "project"))
        {
            ["Input.Next"] = "true",
        };

        var response = await Save(world, fields);

        var address = TestApp.PathOf(response.Headers.Location);
        Assert.StartsWith($"{New}?", address);
        var html = await world.Page(address);
        Assert.Contains($"✓ پرداخت <span class=\"amount\">۹۰۰ ریال</span> برای واحد ۳، <bdi>{OwnerName}</bdi>، ثبت شد.", html);
        Assert.Contains("value=\"۱۴۰۵/۱۰/۰۲\"", html);
        Assert.Matches("value=\"project\" checked", html);
        Assert.Contains("اول واحد را انتخاب کنید", html);
        Assert.DoesNotContain("value=\"900\"", html);
        Assert.DoesNotMatch($"<option value=\"{unit}\" selected", html);
    }

    [Fact]
    public async Task A_form_sent_twice_records_once()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var page = await Show(world, Fields(unit));
        var fields = new Dictionary<string, string>(Fields(unit)) { ["Input.Payer"] = Payer(page) };

        var first = await TestApp.Post(world.Manager, New, page, new(fields));
        var again = await TestApp.Post(world.Manager, New, page, new(fields));

        Assert.Equal(TestApp.PathOf(first.Headers.Location), TestApp.PathOf(again.Headers.Location));
        Assert.Single(await Stored(world));
    }

    [Theory]
    [InlineData("Input.Amount", "", "مبلغ را به ریال وارد کنید.")]
    [InlineData("Input.Amount", "۱۲٫۵", "مبلغ را به ریال وارد کنید.")]
    [InlineData("Input.Amount", "0", "مبلغ باید بیشتر از صفر باشد.")]
    [InlineData("Input.Amount", "-500", "مبلغ باید بیشتر از صفر باشد.")]
    [InlineData("Input.Amount", "99999999999999999999", "مبلغ خیلی بزرگ است.")]
    [InlineData("Input.Date", "امروز", "تاریخ را به شکل ۱۴۰۵/۱۰/۰۶ بنویسید.")]
    [InlineData("Input.Date", "1405/08/30", "تاریخ پیش از ۱ آذر ۱۴۰۵ پذیرفته نمی‌شود.")]
    [InlineData("Input.Date", "1405/10/07", "تاریخ آینده پذیرفته نمی‌شود.")]
    [InlineData("Input.Unit", "", "واحد را انتخاب کنید.")]
    public async Task A_wrong_field_is_named_and_nothing_is_saved(string field, string value, string message)
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var fields = Fields(unit, "1234");
        fields[field] = value;

        var response = await Save(world, fields);
        var html = await TestApp.Read(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(Summary, html);
        Assert.Matches($"<p id=\"\\w+-error\" class=\"field-error\">{Regex.Escape(message)}</p>", html);
        Assert.Contains("aria-invalid=\"true\"", html);
        if (field != "Input.Amount")
        {
            Assert.Contains("value=\"1234\"", html);
        }

        Assert.Empty(await Stored(world));
    }

    [Fact]
    public async Task With_no_unit_there_is_no_form()
    {
        await using var world = await SettingsWorld.Create();

        var html = await world.Page(New);

        Assert.Contains("هنوز واحدی ثبت نشده است.", html);
        Assert.Contains("href=\"/manager/units\"", html);
        Assert.DoesNotContain("<form", html);
    }

    [Fact]
    public async Task The_page_of_a_payment_shows_its_facts_and_actions()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        var id = await Pay(world, unit, "800");

        var html = await world.Page($"{List}/{id}");

        foreach (var part in new[]
        {
            "<h1>جزئیات پرداخت</h1>", $"واحد ۳ · <bdi>{TenantName}</bdi> (مستأجر)", "۸۰۰ ریال", "۱۴۰۵/۱۰/۰۶",
            "<dd>ماهانه</dd>", "<dd>ثبت‌شده</dd>", $"href=\"{List}/{id}/correct\">اصلاح</a>",
            $"href=\"{List}/{id}/cancel\">لغو پرداخت</a>",
        })
        {
            Assert.Contains(part, html);
        }

        Assert.DoesNotContain("<dt>توضیح</dt>", html);
        Assert.DoesNotContain("حذف", html);
        var missing = await world.Manager.GetAsync($"{List}/99");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Cancelling_is_confirmed_and_happens_once()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var id = await Pay(world, unit, "800");
        var confirm = await world.Page($"{List}/{id}/cancel");
        foreach (var part in new[]
        {
            "این پرداخت لغو شود؟ مانده واحد دوباره حساب می‌شود و مبلغ آن از صندوق کم می‌شود.",
            "ردیف حذف نمی‌شود و برای شما دیده می‌شود. لغو برگشت‌پذیر نیست.", "۸۰۰ ریال",
            ">بله، لغو شود</button>", $"href=\"{List}/{id}\">انصراف</a>",
        })
        {
            Assert.Contains(part, confirm);
        }

        Assert.Null((await Stored(world))[0].CancelledOn);
        var form = await world.Manager.GetStringAsync($"{List}/{id}/cancel");

        var first = await TestApp.Post(world.Manager, $"{List}/{id}/cancel", form, []);
        var again = await TestApp.Post(world.Manager, $"{List}/{id}/cancel", form, []);

        Assert.Equal(TestApp.PathOf(first.Headers.Location), TestApp.PathOf(again.Headers.Location));
        var html = await world.Page(TestApp.PathOf(first.Headers.Location));
        Assert.Contains("✓ پرداخت لغو شد.", html);
        Assert.Contains("این پرداخت لغو شده و در مانده‌ها حساب نمی‌شود.", html);
        Assert.Contains("✕</span> لغوشده", html);
        Assert.Contains("<dt>تاریخ لغو</dt>", html);
        Assert.DoesNotContain("/correct\"", html);
        Assert.DoesNotContain("/cancel\"", html);
        Assert.Equal(Day(10, 6), Assert.Single(await Stored(world)).CancelledOn);
        Assert.Contains("مانده ماهانه او: ۰ ریال تسویه",
            WebUtility.HtmlDecode(await Show(world, Fields(unit))));
    }

    [Fact]
    public async Task A_correction_cancels_the_payment_and_links_a_replacement_to_it()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var id = await Pay(world, unit, "800");
        var address = $"{List}/{id}/correct";
        var form = await world.Page(address);
        foreach (var part in new[]
        {
            "<h1>اصلاح پرداخت</h1>", "با ذخیره، پرداخت قبلی لغو و پرداخت تازه به جای آن ثبت می‌شود.",
            "value=\"۸۰۰\"", ">ذخیره اصلاح</button>", $"href=\"{List}/{id}\">انصراف</a>",
        })
        {
            Assert.Contains(part, form);
        }

        Assert.DoesNotContain("ذخیره و ثبت بعدی", form);
        var page = await world.Manager.GetStringAsync(address);
        Assert.Equal(await Person(world, Owner), Payer(page));
        var fields = new Dictionary<string, string>(Fields(unit, "900")) { ["Input.Payer"] = Payer(page) };

        var first = await TestApp.Post(world.Manager, address, page, new(fields));
        var again = await TestApp.Post(world.Manager, address, page, new(fields));

        var saved = TestApp.PathOf(first.Headers.Location);
        Assert.Equal(saved, TestApp.PathOf(again.Headers.Location));
        var stored = await Stored(world);
        Assert.Equal(2, stored.Count);
        Assert.Equal((900L, (int?)id), (stored[1].Amount, stored[1].ReplacesId));
        Assert.NotNull(stored[0].CancelledOn);
        var replacement = await world.Page(saved);
        Assert.Contains("✓ اصلاح ثبت شد. پرداخت قبلی لغو شد.", replacement);
        Assert.Contains("این پرداخت جایگزین یک پرداخت لغوشده است.", replacement);
        Assert.Contains($"href=\"{List}/{id}\">دیدن پرداخت قبلی</a>", replacement);
        Assert.DoesNotContain("✓", await world.Page($"{List}/{stored[1].Id}"));
        var old = await world.Page($"{List}/{id}");
        Assert.Contains("این پرداخت اصلاح و لغو شده است و در مانده‌ها حساب نمی‌شود.", old);
        Assert.Contains("<dt>تاریخ لغو</dt>", old);
        Assert.Contains($"href=\"{List}/{stored[1].Id}\">دیدن پرداخت جایگزین</a>", old);
        Assert.DoesNotContain("/correct\"", old);
    }

    [Fact]
    public async Task A_correction_that_changes_nothing_saves_nothing()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var id = await Pay(world, unit, "800");
        var address = $"{List}/{id}/correct";
        var page = await world.Manager.GetStringAsync(address);

        var response = await TestApp.Post(world.Manager, address, page,
            new(Fields(unit, "800")) { ["Input.Payer"] = Payer(page) });

        Assert.Contains("چیزی تغییر نکرده است.", await TestApp.Read(response));
        Assert.Null(Assert.Single(await Stored(world)).CancelledOn);
    }

    [Fact]
    public async Task The_recorded_payer_stays_until_unit_account_or_date_change()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        var id = await Pay(world, unit, "800", phone: Owner);
        var address = $"{List}/{id}/correct";

        var page = await world.Manager.GetStringAsync(address);
        var moved = await Show(world, Fields(unit, "800", "1405/10/03"), address);

        Assert.Equal(await Person(world, Owner), Payer(page));
        Assert.Equal(await Person(world, Tenant), Payer(moved));
    }

    [Fact]
    public async Task A_correction_asks_about_the_payer_when_the_holder_changed_while_it_was_open()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        var id = await Pay(world, unit, "800");
        var address = $"{List}/{id}/correct";
        var open = await world.Manager.GetStringAsync(address);
        var recorded = Payer(open);
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/04", NextName, Next);

        var response = await TestApp.Post(
            world.Manager, address, open, new(Fields(unit, "900")) { ["Input.Payer"] = recorded });
        var refused = await response.Content.ReadAsStringAsync();

        Assert.Contains(CheckPayer, WebUtility.HtmlDecode(refused));
        Assert.Contains("value=\"900\"", refused);
        Assert.Null(Assert.Single(await Stored(world)).CancelledOn);

        // Sent again with the warning on the page, the recorded payer is kept.
        var again = await TestApp.Post(
            world.Manager, address, refused, new(Fields(unit, "900")) { ["Input.Payer"] = recorded });

        Assert.Equal(HttpStatusCode.Redirect, again.StatusCode);
        var stored = await Stored(world);
        Assert.Equal((stored[0].HoldingId, 900L), (stored[1].HoldingId, stored[1].Amount));
    }

    // The refresh replaces the payer part, and a focused control in it would leave the focus on the page
    // (#51). Only a browser shows that; this holds the script to the parts that give the focus back: the
    // control is noted before the replacing and, if it is gone, its successor is focused.
    [Fact]
    public async Task The_payer_refresh_gives_the_focus_back()
    {
        await using var app = new TestApp();

        var script = await TestApp.Read(await app.Client().GetAsync("/app.js"));

        Assert.Matches(
            @"const held = document\.activeElement;[\s\S]*?\[data-payer\]'\)\.innerHTML =[\s\S]*?" +
            @"\[data-payer-warnings\]'\)\.innerHTML =[\s\S]*?if \(!held\.isConnected\)[\s\S]*?\.focus\(\)", script);
    }

    [Fact]
    public async Task A_resident_can_send_none_of_the_forms()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var id = await Pay(world, unit, "800");
        var resident = await world.App.SignedIn(TestApp.Resident);
        foreach (var address in new[] { New, $"{List}/{id}/cancel", $"{List}/{id}/correct" })
        {
            var page = await world.Manager.GetStringAsync(address);

            var response = await TestApp.Post(resident, address, page, Fields(unit, "5"));

            Assert.True(
                response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.BadRequest,
                $"{address}: {response.StatusCode}");
        }

        Assert.Null(Assert.Single(await Stored(world)).CancelledOn);
    }
}
