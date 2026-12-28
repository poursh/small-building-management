using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Tests;

// Correcting, cancelling and marking an expense paid: docs/design/issue-13/notes.md. All names,
// numbers and amounts are invented. The clock of these tests stands at 1405/10/06.
public class ExpenseChangeTests
{
    private const string List = "/manager/expenses";
    private const string Cancelled = "✕</span> لغوشده";
    private const string Already = "این هزینه پیش‌تر لغو شده است.";
    private const string Corrected = "✓ اصلاح ثبت شد. هزینه قبلی لغو شد.";
    private const string Replacement = "این هزینه جایگزین یک هزینه لغوشده است.";
    private const string CorrectedWarning = "این هزینه اصلاح و لغو شده است و در مانده‌ها حساب نمی‌شود.";
    private const string CancelledWarning = "این هزینه لغو شده و در مانده‌ها حساب نمی‌شود.";
    private const string Info = "با ذخیره، هزینه قبلی لغو و هزینه تازه به جای آن ثبت می‌شود. ";
    private const string Kept = "وزن واحدها همان وزن ثبت اول می‌ماند.";
    private const string NoneStored = "این هزینه تقسیم ثبت‌شده‌ای ندارد؛ با وزن فعلی واحدها تقسیم می‌شود.";

    [Fact]
    public async Task An_unpaid_expense_offers_the_actions_in_order()
    {
        await using var world = await World();
        await Add(world, "100");

        var html = await world.Page($"{List}/1");

        var places = new[]
        {
            "<dl class=\"facts\">", ">ثبت به‌عنوان پرداخت‌شده</button>", $"href=\"{List}/1/correct\">اصلاح</a>",
            $"href=\"{List}/1/cancel\">لغو هزینه</a>", "سهم واحدها</h2>",
        }.Select(part => html.IndexOf(part, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, places);
        Assert.Equal(places.Order(), places);
        Assert.DoesNotContain("دیدن هزینه", html);
        Assert.DoesNotContain("حذف", html);
    }

    [Fact]
    public async Task Marking_paid_and_unpaid_again_changes_only_the_status()
    {
        await using var world = await World();
        await Add(world, "101");
        var address = $"{List}/1";
        var shares = await Shares(world, 1);
        var form = await world.Manager.GetStringAsync(address);

        var first = await TestApp.Post(world.Manager, address, form, []);
        var again = await TestApp.Post(world.Manager, address, form, []);

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(TestApp.PathOf(first.Headers.Location), TestApp.PathOf(again.Headers.Location));
        var paid = await world.Page(TestApp.PathOf(first.Headers.Location));
        Assert.Contains("<div class=\"alert success\" role=\"status\">✓ وضعیت به «پرداخت‌شده» تغییر کرد.</div>", paid);
        Assert.Contains("<dd>پرداخت‌شده</dd>", paid);
        Assert.Contains("class=\"button secondary\">برگرداندن به «پرداخت‌نشده»</button>", paid);
        Assert.Equal(shares, await Shares(world, 1));

        var back = await TestApp.Submit(world.Manager, address, []);

        var unpaid = await world.Page(TestApp.PathOf(back.Headers.Location));
        Assert.Contains("✓ وضعیت به «پرداخت‌نشده» تغییر کرد.", unpaid);
        Assert.Contains("<dd>پرداخت‌نشده</dd>", unpaid);
        Assert.Single(await Expenses(world));
        Assert.Equal(shares, await Shares(world, 1));
    }

    [Fact]
    public async Task The_correct_form_is_filled_with_the_stored_values()
    {
        await using var world = await World();
        var fields = ExpenseScreenTests.Fields(
            amount: "1500", date: "1405/10/02", description: "توضیح نمونه", kind: "project", paid: true);
        fields["Input.Split"] = "one";
        fields["Input.Unit"] = (await UnitId(world, "2")).ToString();
        await ExpenseScreenTests.Save(world, fields);

        var html = await world.Page($"{List}/1/correct");

        foreach (var part in new[]
        {
            "<h1>اصلاح هزینه</h1>", $"<a href=\"{List}/1\">→ بازگشت</a>", "value=\"۱٬۵۰۰\"", "value=\"۱۴۰۵/۱۰/۰۲\"",
            "value=\"توضیح نمونه\"", ">ذخیره اصلاح</button>", $"href=\"{List}/1\">انصراف</a>", Info + NoneStored,
        })
        {
            Assert.Contains(part, html);
        }

        Assert.Matches("<option value=\"2\" selected", html);
        Assert.Matches("value=\"project\" checked", html);
        Assert.Matches("value=\"one\" checked", html);
        Assert.Matches($"<option value=\"{await UnitId(world, "2")}\" selected", html);
        Assert.Matches("name=\"Input.Paid\"[^>]*checked", html);
        Assert.DoesNotContain("ذخیره و ثبت بعدی", html);
        Assert.DoesNotContain("<nav", html);
    }

    [Fact]
    public async Task A_correction_cancels_the_expense_and_links_a_replacement_to_it()
    {
        await using var world = await World();
        await Add(world, "100", date: "1405/09/12");
        var fields = ExpenseScreenTests.Fields(
            amount: "۷٬۰۰۰", date: "1405/10/02", description: "توضیح تازه", kind: "project", paid: true,
            category: "3");
        fields["Input.Split"] = "one";
        fields["Input.Unit"] = (await UnitId(world, "2")).ToString();

        var response = await Correct(world, 1, fields);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var address = TestApp.PathOf(response.Headers.Location);
        Assert.StartsWith($"{List}/2?", address);
        var expenses = await Expenses(world);
        Assert.Equal(2, expenses.Count);
        var added = expenses[1];
        Assert.Equal((3, AccountKind.Project, Day(10, 2), true, "توضیح تازه"),
            (added.CategoryId, added.Kind, added.Date, added.Paid, added.Description));
        Assert.Equal([("2", (decimal?)null, 7000L)], await Shares(world, 2));
        // The old one keeps what it was.
        Assert.Equal((2, Day(9, 12), false), (expenses[0].CategoryId, expenses[0].Date, expenses[0].Paid));
        Assert.Equal([("1", 1m, 50L), ("2", 1m, 50L)], await Shares(world, 1));

        var replacement = await world.Page(address);
        Assert.Contains($"<div class=\"alert success\" role=\"status\">{Corrected}</div>", replacement);
        Assert.Contains(Replacement, replacement);
        Assert.Contains($"href=\"{List}/1\">دیدن هزینه قبلی</a>", replacement);
        Assert.Contains($"href=\"{List}/2/correct\">اصلاح</a>", replacement);
        var later = await world.Page($"{List}/2");
        Assert.Contains(Replacement, later);
        Assert.DoesNotContain("✓", later);

        var old = await world.Page($"{List}/1");
        Assert.Contains(CorrectedWarning, old);
        Assert.Contains(Cancelled, old);
        Assert.Contains("<dt>تاریخ لغو</dt>", old);
        Assert.Contains($"href=\"{List}/2\">دیدن هزینه جایگزین</a>", old);
        Assert.Contains("۵۰ ریال", old);
        Assert.DoesNotContain("<button", old);
        Assert.DoesNotContain("/correct\"", old);
        Assert.DoesNotContain("/cancel\"", old);

        // Each in its own month.
        var azar = await world.Page($"{List}?month=1405-09");
        Assert.Contains(Cancelled, azar);
        Assert.Contains(">اصلاح شد</span>", azar);
        Assert.DoesNotContain("جایگزین یک هزینه لغوشده", azar);
        var dey = await world.Page($"{List}?month=1405-10");
        Assert.Contains(">جایگزین یک هزینه لغوشده</span>", dey);
        Assert.DoesNotContain(Cancelled, dey);
    }

    [Fact]
    public async Task A_replacement_that_is_corrected_links_both_ways()
    {
        await using var world = await World();
        await Add(world, "100");
        await Correct(world, 1, ExpenseScreenTests.Fields(amount: "200"));
        await Correct(world, 2, ExpenseScreenTests.Fields(amount: "300"));

        var middle = await world.Page($"{List}/2");

        Assert.Contains($"href=\"{List}/1\">دیدن هزینه قبلی</a>", middle);
        Assert.Contains($"href=\"{List}/3\">دیدن هزینه جایگزین</a>", middle);
        var list = await world.Page(List);
        Assert.Equal(2, Regex.Matches(list, ">اصلاح شد</span>").Count);
        Assert.Equal(2, Regex.Matches(list, ">جایگزین یک هزینه لغوشده</span>").Count);
    }

    [Fact]
    public async Task A_shared_amount_keeps_the_units_and_weights_of_the_first_save()
    {
        await using var world = await SettingsWorld.Create();
        // Added last first, so that unit order differs from the order of the ids.
        await UnitScreenTests.Seed(world.App, ("10", 1m), ("2", 1m), ("1", 2m));
        await Add(world, "400");
        await world.InDatabase(database => database.Units.Where(unit => unit.Number == "2")
            .ExecuteUpdateAsync(set => set.SetProperty(unit => unit.Weight, 5m)));
        await UnitScreenTests.Seed(world.App, ("3", 7m));

        await Correct(world, 1, ExpenseScreenTests.Fields(amount: "103"));

        Assert.Equal([("1", 2m, 52L), ("2", 1m, 26L), ("10", 1m, 25L)], await Shares(world, 2));
        Assert.Contains(Info + Kept, await world.Page($"{List}/2/correct"));

        await Correct(world, 2, ExpenseScreenTests.Fields(amount: "1001"));

        Assert.Equal([("1", 2m, 501L), ("2", 1m, 250L), ("10", 1m, 250L)], await Shares(world, 3));
    }

    [Fact]
    public async Task One_unit_corrected_to_all_without_a_stored_split_uses_the_current_weights()
    {
        await using var world = await World();
        var one = ExpenseScreenTests.Fields(amount: "100");
        one["Input.Split"] = "one";
        one["Input.Unit"] = (await UnitId(world, "1")).ToString();
        await ExpenseScreenTests.Save(world, one);
        await UnitScreenTests.Seed(world.App, ("3", 2m));
        Assert.Contains(Info + NoneStored, await world.Page($"{List}/1/correct"));

        await Correct(world, 1, ExpenseScreenTests.Fields(amount: "100"));

        Assert.Equal([("1", 1m, 25L), ("2", 1m, 25L), ("3", 2m, 50L)], await Shares(world, 2));
    }

    [Fact]
    public async Task The_weights_of_the_first_shared_save_come_back_after_a_correction_to_one_unit()
    {
        await using var world = await World();
        await Add(world, "100");
        var one = ExpenseScreenTests.Fields(amount: "100");
        one["Input.Split"] = "one";
        one["Input.Unit"] = (await UnitId(world, "1")).ToString();
        await Correct(world, 1, one);
        await UnitScreenTests.Seed(world.App, ("3", 2m));
        Assert.Contains(Info + Kept, await world.Page($"{List}/2/correct"));

        await Correct(world, 2, ExpenseScreenTests.Fields(amount: "100"));

        Assert.Equal([("1", 1m, 50L), ("2", 1m, 50L)], await Shares(world, 3));
    }

    [Fact]
    public async Task A_corrected_date_charges_whoever_held_the_account_then()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Change($"/manager/units/{unit}/tenant", "1405/10/02",
            SettingsWorld.TenantName, SettingsWorld.Tenant);
        await Add(world, "100", date: "1405/10/01");

        await Correct(world, 1, ExpenseScreenTests.Fields(amount: "100", date: "1405/10/02"));

        Assert.Contains($"<bdi>{SettingsWorld.TenantName}</bdi> (مستأجر)", await world.Page($"{List}/2"));
    }

    [Fact]
    public async Task A_correction_that_changes_nothing_saves_nothing()
    {
        await using var world = await World();
        await ExpenseScreenTests.Save(world,
            ExpenseScreenTests.Fields(amount: "1500", date: "1405/10/02", description: "توضیح نمونه", paid: true));

        var response = await Correct(world, 1, ExpenseScreenTests.Fields(
            amount: "1,500", date: "۱۴۰۵/۱۰/۰۲", description: "  توضیح نمونه ", paid: true));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("tabindex=\"-1\" autofocus>چیزی تغییر نکرده است.</div>", await TestApp.Read(response));
        Assert.Single(await Expenses(world));
        Assert.DoesNotContain(CorrectedWarning, await world.Page($"{List}/1"));
    }

    [Theory]
    [InlineData("Input.Amount", "0", "مبلغ باید بیشتر از صفر باشد.", "اصلاح ذخیره نشد. مبلغ را درست کنید.")]
    [InlineData("Input.Amount", "x", "مبلغ را به ریال و بدون اعشار وارد کنید.", "اصلاح ذخیره نشد. مبلغ را درست کنید.")]
    [InlineData("Input.Date", "1405/10/07", "تاریخ آینده پذیرفته نمی‌شود.", "ذخیره نشد. موارد زیر را درست کنید.")]
    [InlineData("Input.Category", "", "دسته را انتخاب کنید.", "ذخیره نشد. موارد زیر را درست کنید.")]
    public async Task A_wrong_field_of_a_correction_saves_nothing(
        string field, string typed, string message, string summary)
    {
        await using var world = await World();
        await Add(world, "100");
        var fields = ExpenseScreenTests.Fields(amount: "200", description: "توضیح تازه");
        fields[field] = typed;

        var response = await Correct(world, 1, fields);

        var html = await TestApp.Read(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"tabindex=\"-1\" autofocus>{summary}</div>", html);
        Assert.Contains($">{message}</p>", html);
        Assert.Contains("value=\"توضیح تازه\"", html);
        Assert.Single(await Expenses(world));
    }

    [Fact]
    public async Task A_correction_sent_twice_stores_one_replacement()
    {
        await using var world = await World();
        await Add(world, "100");
        var address = $"{List}/1/correct";
        var form = await world.Manager.GetStringAsync(address);

        var sent = await Task.WhenAll(
            TestApp.Post(world.Manager, address, form, ExpenseScreenTests.Fields(amount: "200")),
            TestApp.Post(world.Manager, address, form, ExpenseScreenTests.Fields(amount: "200")));
        var later = await TestApp.Post(world.Manager, address, form, ExpenseScreenTests.Fields(amount: ""));

        Assert.Equal(2, (await Expenses(world)).Count);
        foreach (var response in sent.Append(later))
        {
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.StartsWith($"{List}/2?", TestApp.PathOf(response.Headers.Location));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_correction_of_an_expense_cancelled_meanwhile_saves_nothing(bool byCorrection)
    {
        await using var world = await World();
        await Add(world, "100");
        var address = $"{List}/1/correct";
        var form = await world.Manager.GetStringAsync(address);
        if (byCorrection)
        {
            await Correct(world, 1, ExpenseScreenTests.Fields(amount: "200"));
        }
        else
        {
            await Cancel(world, 1);
        }

        var count = (await Expenses(world)).Count;
        var response = await TestApp.Post(world.Manager, address, form, ExpenseScreenTests.Fields(amount: "300"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains(Already, await world.Page(TestApp.PathOf(response.Headers.Location)));
        Assert.Equal(count, (await Expenses(world)).Count);
        // The form is not offered for it any more.
        var opened = await world.Manager.GetAsync(address);
        Assert.Equal(HttpStatusCode.Redirect, opened.StatusCode);
        Assert.Contains(Already, await world.Page(TestApp.PathOf(opened.Headers.Location)));
    }

    [Theory]
    [InlineData(false, true, "سهم همه واحدها برمی‌گردد و مبلغ آن دیگر از صندوق کم نمی‌شود.")]
    [InlineData(false, false, "سهم همه واحدها برمی‌گردد.")]
    [InlineData(true, true, "سهم واحد ۲ برمی‌گردد و مبلغ آن دیگر از صندوق کم نمی‌شود.")]
    [InlineData(true, false, "سهم واحد ۲ برمی‌گردد.")]
    public async Task Cancelling_is_confirmed_on_its_own_page(bool oneUnit, bool paid, string rest)
    {
        await using var world = await World();
        var fields = ExpenseScreenTests.Fields(amount: "1500", date: "1405/10/02", paid: paid);
        if (oneUnit)
        {
            fields["Input.Split"] = "one";
            fields["Input.Unit"] = (await UnitId(world, "2")).ToString();
        }

        await ExpenseScreenTests.Save(world, fields);

        var html = await world.Page($"{List}/1/cancel");

        foreach (var part in new[]
        {
            "<h1>لغو هزینه</h1>", $"<a href=\"{List}/1\">→ بازگشت</a>", $"<p>این هزینه لغو شود؟ {rest}</p>",
            "<p>ردیف حذف نمی‌شود و برای شما دیده می‌شود. لغو برگشت‌پذیر نیست.</p>", "<dt>هزینه</dt>", "آب",
            "<dt>مبلغ</dt>", "۱٬۵۰۰ ریال", "<dt>تاریخ</dt>", "۱۴۰۵/۱۰/۰۲",
            "class=\"button danger\">بله، لغو شود</button>", $"href=\"{List}/1\">انصراف</a>",
        })
        {
            Assert.Contains(part, html);
        }

        // Opening the page cancels nothing.
        Assert.DoesNotContain(CancelledWarning, await world.Page($"{List}/1"));
    }

    [Fact]
    public async Task A_cancelled_expense_stays_and_says_so()
    {
        await using var world = await World();
        await Add(world, "100");
        var address = $"{List}/1/cancel";
        var form = await world.Manager.GetStringAsync(address);

        var first = await TestApp.Post(world.Manager, address, form, []);
        var again = await TestApp.Post(world.Manager, address, form, []);

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(TestApp.PathOf(first.Headers.Location), TestApp.PathOf(again.Headers.Location));
        var html = await world.Page(TestApp.PathOf(first.Headers.Location));
        Assert.Contains("<div class=\"alert success\" role=\"status\">✓ هزینه لغو شد.</div>", html);
        Assert.Contains(CancelledWarning, html);
        Assert.Contains(Cancelled, html);
        Assert.Contains("<dt>تاریخ لغو</dt>", html);
        Assert.Contains("<dd>۱۴۰۵/۱۰/۰۶</dd>", html);
        Assert.Contains("۵۰ ریال", html);
        Assert.DoesNotContain("<button", html);
        Assert.DoesNotContain("class=\"button", html);

        var list = await world.Page(List);
        Assert.Contains(Cancelled, list);
        Assert.Contains($"href=\"{List}/1\"", list);
        Assert.DoesNotContain("اصلاح شد", list);
        Assert.DoesNotContain("پرداخت‌نشده", list);
        Assert.Single(await Expenses(world));
        Assert.Equal([("1", 1m, 50L), ("2", 1m, 50L)], await Shares(world, 1));
        var opened = await world.Manager.GetAsync(address);
        Assert.Equal($"{List}/1", TestApp.PathOf(opened.Headers.Location));
    }

    [Fact]
    public async Task A_cancelled_expense_cannot_be_marked_paid()
    {
        await using var world = await World();
        await Add(world, "100");
        var form = await world.Manager.GetStringAsync($"{List}/1");
        await Cancel(world, 1);

        var response = await TestApp.Post(world.Manager, $"{List}/1", form, []);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.False(Assert.Single(await Expenses(world)).Paid);
    }

    // No screen shows a balance or the fund yet, so the sums are taken from what is stored.
    [Fact]
    public async Task Paid_moves_only_the_fund_and_a_cancelled_expense_counts_nowhere()
    {
        await using var world = await World();
        await Add(world, "100");
        var unit = new Account(await UnitId(world, "1"), AccountKind.Monthly);
        Assert.Equal((0L, -50L), await Sums(world, unit));

        await TestApp.Submit(world.Manager, $"{List}/1", []);
        Assert.Equal((-100L, -50L), await Sums(world, unit));

        // The correction counts once, not beside what it replaces.
        await Correct(world, 1, ExpenseScreenTests.Fields(amount: "300", paid: true));
        Assert.Equal((-300L, -150L), await Sums(world, unit));

        await Cancel(world, 2);
        Assert.Equal((0L, 0L), await Sums(world, unit));
    }

    [Fact]
    public async Task No_address_deletes_an_expense()
    {
        await using var world = await World();
        await Add(world, "100");

        foreach (var address in new[] { List, $"{List}/1", $"{List}/1/cancel", $"{List}/1/correct" })
        {
            Assert.False((await world.Manager.DeleteAsync(address)).IsSuccessStatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await world.Manager.GetAsync($"{List}/1/delete")).StatusCode);
        Assert.Single(await Expenses(world));
    }

    [Theory]
    [InlineData("/correct")]
    [InlineData("/cancel")]
    public async Task An_unknown_expense_cannot_be_changed(string page)
    {
        await using var world = await World();

        Assert.Equal(HttpStatusCode.NotFound, (await world.Manager.GetAsync($"{List}/99{page}")).StatusCode);
    }

    [Theory]
    [InlineData("", "paid")]
    [InlineData("/correct", "expense")]
    [InlineData("/cancel", "cancel")]
    public async Task A_resident_cannot_change_an_expense(string page, string handler)
    {
        await using var world = await World();
        await Add(world, "100");
        var address = $"{List}/1{page}";
        var form = await world.Manager.GetStringAsync(address);
        Assert.Contains($"name=\"_handler\" value=\"{handler}\"", form);
        var resident = await world.App.SignedIn(TestApp.Resident);

        Assert.Equal(HttpStatusCode.Forbidden, (await resident.GetAsync(address)).StatusCode);
        // With an antiforgery token of their own, so that the refusal is for the role.
        var own = await resident.GetStringAsync("/account/password");
        var fields = ExpenseScreenTests.Fields(amount: "200");
        fields["_handler"] = handler;
        fields["Input.Paid"] = "true";
        var token = Regex.Match(own, "name=\"__RequestVerificationToken\" value=\"([^\"]*)\"").Groups[1].Value;
        fields["__RequestVerificationToken"] = token;
        var response = await resident.PostAsync(address, new FormUrlEncodedContent(fields));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var expense = Assert.Single(await Expenses(world));
        Assert.False(expense.Paid);
        Assert.DoesNotContain(CancelledWarning, await world.Page($"{List}/1"));
    }

    private static async Task<SettingsWorld> World()
    {
        var world = await SettingsWorld.Create();
        await UnitScreenTests.Seed(world.App, ("1", 1m), ("2", 1m));
        return world;
    }

    private static async Task<(long Fund, long Balance)> Sums(SettingsWorld world, Account account)
    {
        var expenses = await world.InDatabase(async database =>
            (await database.Expenses.Include(expense => expense.Shares).ToListAsync())
                .Select(expense => expense.ToExpense()).ToList());
        return (Money.Fund(0, expenses, []), Money.Balance(account, 0, expenses, []));
    }

    private static DateOnly Day(int month, int day) => new JalaliDate(1405, month, day).ToDateOnly();

    private static async Task Add(SettingsWorld world, string amount, string date = "1405/10/06") =>
        Assert.Equal(HttpStatusCode.Redirect,
            (await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields(amount, date))).StatusCode);

    private static Task<HttpResponseMessage> Correct(
        SettingsWorld world, int expense, Dictionary<string, string> fields) =>
        TestApp.Submit(world.Manager, $"{List}/{expense}/correct", new(fields));

    private static async Task Cancel(SettingsWorld world, int expense) =>
        Assert.Equal(HttpStatusCode.Redirect,
            (await TestApp.Submit(world.Manager, $"{List}/{expense}/cancel", [])).StatusCode);

    private static Task<List<ExpenseEntry>> Expenses(SettingsWorld world) =>
        world.InDatabase(database => database.Expenses.OrderBy(expense => expense.Id).ToListAsync());

    private static Task<int> UnitId(SettingsWorld world, string number) => world.InDatabase(database =>
        database.Units.Where(unit => unit.Number == number).Select(unit => unit.Id).SingleAsync());

    private static Task<List<(string, decimal?, long)>> Shares(SettingsWorld world, int expense) =>
        world.InDatabase(async database =>
        {
            var units = await database.Units.ToDictionaryAsync(unit => unit.Id, unit => unit.Number);
            var shares = await database.ExpenseShares.Where(share => share.ExpenseId == expense).ToListAsync();
            return UnitNumber.InOrder(shares, share => units[share.UnitId], share => share.UnitId)
                .Select(share => (units[share.UnitId], share.Weight, share.Amount)).ToList();
        });
}
