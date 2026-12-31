using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.PaymentWorld;

namespace BuildingApp.Tests;

// Expenses, payments and bills of a closed month: docs/design/issue-77/notes.md. All names, numbers,
// amounts and files are invented. The clock of these tests stands at 1405/10/06, and Azar 1405 is closed:
// 1405/09/30 is the last closed day and 1405/10/01 the first open one.
public class ClosedMonthEntryTests
{
    private const string Expenses = "/manager/expenses";
    private const string LastClosed = "1405/09/30";
    private const string FirstOpen = "1405/10/01";

    private const string R1 = "آذر ۱۴۰۵ بسته است. تاریخ را ۱۴۰۵/۱۰/۰۱ یا پس از آن بنویسید، یا اول ماه را در «بستن ماه‌ها» بازگشایی کنید.";
    private const string Help = "سال/ماه/روز. ثبت‌ها تا پایان آذر ۱۴۰۵ بسته است؛ از ۱۴۰۵/۱۰/۰۱ بنویسید.";
    private const string Reopen = "اول ماه را در «بستن ماه‌ها» بازگشایی کنید، سپس دوباره ذخیره کنید.";
    private const string Link = "<a href=\"/manager/settings/months\">رفتن به «بستن ماه‌ها»</a>";
    private const string Summary = "ذخیره نشد. موارد زیر را درست کنید.";

    private static readonly byte[] Pdf = "%PDF-1.4 invented"u8.ToArray();
    private static readonly byte[] OtherPdf = "%PDF-1.4 invented too"u8.ToArray();

    [Theory]
    [InlineData(LastClosed, false)]
    [InlineData(FirstOpen, true)]
    public async Task A_new_expense_is_refused_on_a_closed_day_only(string date, bool saved)
    {
        await using var world = await World();
        await ClosedWorld.Close(world);
        Assert.Contains($">{Help}</p>", await world.Page($"{Expenses}/new"));

        var response = await ExpenseScreenTests.Save(
            world, ExpenseScreenTests.Fields("123000", date, "توضیح نمونه"));

        Assert.Equal(saved ? 1 : 0, (await ExpensesOf(world)).Count);
        await Answers(response, saved, R1, Summary, $"value=\"{date}\"", "value=\"123000\"", "value=\"توضیح نمونه\"");
    }

    [Theory]
    [InlineData(LastClosed, false)]
    [InlineData(FirstOpen, true)]
    public async Task A_new_payment_is_refused_on_a_closed_day_only(string date, bool saved)
    {
        await using var world = await World();
        await ClosedWorld.Close(world);
        Assert.Contains($">{Help}</p>", await world.Page(New));

        var response = await Save(world, Fields(await UnitId(world), "123000", date));

        Assert.Equal(saved ? 1 : 0, (await Stored(world)).Count);
        await Answers(response, saved, R1, Summary, $"value=\"{date}\"", "value=\"123000\"");
    }

    [Fact]
    public async Task Without_a_closed_month_the_date_help_is_as_before()
    {
        await using var world = await World();

        Assert.Contains(">سال/ماه/روز</p>", await world.Page($"{Expenses}/new"));
        Assert.Contains(">سال/ماه/روز</p>", await world.Page(New));
    }

    [Theory]
    [InlineData("1405/08/30", "تاریخ پیش از ۱ آذر ۱۴۰۵ پذیرفته نمی‌شود.")]
    [InlineData("1405/10/07", "تاریخ آینده پذیرفته نمی‌شود.")]
    [InlineData("دیروز", "تاریخ را به شکل ۱۴۰۵/۱۰/۰۶ بنویسید.")]
    public async Task A_date_that_is_wrong_by_itself_keeps_its_own_message(string date, string message)
    {
        await using var world = await World();
        await ClosedWorld.Close(world);

        var html = await TestApp.Read(await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields("100", date)));

        Assert.Contains(message, html);
        Assert.DoesNotContain(R1, html);
    }

    // Moving an open entry: R1 on the date, and the first open day is taken.
    [Theory]
    [InlineData(true, LastClosed, false)]
    [InlineData(true, FirstOpen, true)]
    [InlineData(false, LastClosed, false)]
    [InlineData(false, FirstOpen, true)]
    public async Task An_open_entry_is_not_moved_into_a_closed_month(bool expense, string date, bool saved)
    {
        await using var world = await World();
        var entry = await Add(world, expense, "1405/10/03");
        await ClosedWorld.Close(world);
        Assert.Contains($">{Help}</p>", await world.Page($"{entry}/correct"));

        var response = await Correct(world, entry, expense, "2000", date);

        Assert.Equal(saved ? 2 : 1, await Count(world, expense));
        await Answers(response, saved, R1, $"value=\"{date}\"", "value=\"2000\"");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_correct_and_cancel_pages_of_a_closed_entry_go_to_the_entry(bool expense)
    {
        await using var world = await World();
        var entry = await Add(world, expense, LastClosed);
        await ClosedWorld.Close(world);

        foreach (var page in new[] { "correct", "cancel" })
        {
            Assert.Equal(entry, Location(await world.Manager.GetAsync($"{entry}/{page}")));
        }
    }

    // R2: the form was open when the month was closed. What is typed stays, and after reopening the same
    // form is saved.
    [Theory]
    [InlineData(true, "این هزینه")]
    [InlineData(false, "این پرداخت")]
    public async Task A_correction_opened_before_closing_is_refused_and_keeps_what_is_typed(bool expense, string name)
    {
        await using var world = await World();
        var entry = await Add(world, expense, LastClosed);
        var (form, fields) = await CorrectForm(world, entry, expense, "2000", FirstOpen);
        await ClosedWorld.Close(world);

        var response = await TestApp.Post(world.Manager, $"{entry}/correct", form, new(fields));

        await Answers(response, saved: false,
            $"اصلاح ذخیره نشد. {name} در آذر ۱۴۰۵ است و این ماه بسته است.", Reopen,
            $"value=\"{FirstOpen}\"", "value=\"2000\"", ">ذخیره اصلاح</button>");
        Assert.Equal(1, await Count(world, expense));

        await ClosedWorld.Reopen(world);
        Assert.Equal(HttpStatusCode.Redirect,
            (await TestApp.Post(world.Manager, $"{entry}/correct", form, new(fields))).StatusCode);
        Assert.Equal(2, await Count(world, expense));
    }

    [Fact]
    public async Task A_refused_correction_with_a_file_asks_for_the_file_again()
    {
        await using var world = await World();
        var entry = await Add(world, expense: true, LastClosed);
        var form = await world.Manager.GetStringAsync($"{entry}/correct");
        await ClosedWorld.Close(world);

        var html = await TestApp.Read(await Send(
            world, $"{entry}/correct", form, ExpenseScreenTests.Fields("2000", FirstOpen), Pdf));

        Assert.Contains("فایل را دوباره انتخاب کنید.", html);
        Assert.Empty(Files(world));
    }

    [Theory]
    [InlineData(true, "هزینه لغو نشد. آذر ۱۴۰۵ بسته است.")]
    [InlineData(false, "پرداخت لغو نشد. آذر ۱۴۰۵ بسته است.")]
    public async Task Cancelling_is_refused_on_a_closed_day_only(bool expense, string message)
    {
        await using var world = await World();
        var closed = await Add(world, expense, LastClosed);
        var open = await Add(world, expense, FirstOpen);
        var form = await world.Manager.GetStringAsync($"{closed}/cancel");
        await ClosedWorld.Close(world);

        var refused = await TestApp.Post(world.Manager, $"{closed}/cancel", form, []);
        var page = await world.Page(Location(refused));
        await TestApp.Submit(world.Manager, $"{open}/cancel", []);

        Assert.Matches("<div class=\"alert error\" role=\"alert\" tabindex=\"-1\" autofocus>\\s*"
            + $"<p>{message}</p>\\s*<p>برای لغو، اول ماه را بازگشایی کنید.</p>", page);
        var cancelled = await Cancelled(world, expense);
        Assert.Equal([false, true], cancelled);
        // Only what the stored entry bears out, whatever the address says.
        Assert.DoesNotContain("لغو نشد", await world.Page($"{open}?done=cancel-closed"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_entry_cancelled_before_closing_still_answers_cancelled(bool expense)
    {
        await using var world = await World();
        var entry = await Add(world, expense, LastClosed);
        var form = await world.Manager.GetStringAsync($"{entry}/cancel");
        await TestApp.Post(world.Manager, $"{entry}/cancel", form, []);
        await ClosedWorld.Close(world);

        var again = await TestApp.Post(world.Manager, $"{entry}/cancel", form, []);

        Assert.Equal($"{entry}?done=cancelled", Location(again));
        var page = await world.Page(entry);
        Assert.DoesNotContain("آذر ۱۴۰۵ بسته است", page);
        Assert.DoesNotContain(Link, page);
    }

    [Theory]
    [InlineData(true, "این هزینه", "لغو هزینه")]
    [InlineData(false, "این پرداخت", "لغو پرداخت")]
    public async Task The_page_of_a_closed_entry_says_so_in_place_of_the_buttons(bool expense, string name, string cancel)
    {
        await using var world = await World();
        var closed = await Add(world, expense, LastClosed);
        var open = await Add(world, expense, FirstOpen);
        await ClosedWorld.Close(world);
        var note = $"<p>آذر ۱۴۰۵ بسته است. {name} اصلاح یا لغو نمی‌شود. برای تغییر، اول ماه را بازگشایی کنید.</p>";

        var page = await world.Page(closed);
        Assert.Contains(note, page);
        Assert.Contains(Link, page);
        Assert.Contains("<div class=\"alert info linked\">", page);
        Assert.DoesNotContain($"href=\"{closed}/correct\"", page);
        Assert.DoesNotContain($"href=\"{closed}/cancel\"", page);

        page = await world.Page(open);
        Assert.DoesNotContain("بسته است", page);
        Assert.Contains($"href=\"{open}/correct\">اصلاح</a>", page);
        Assert.Contains($"href=\"{open}/cancel\">{cancel}</a>", page);
    }

    [Theory]
    [InlineData(true, "هزینه‌های")]
    [InlineData(false, "پرداخت‌های")]
    public async Task The_list_of_a_closed_month_says_so_once(bool expense, string name)
    {
        await using var world = await World();
        await Add(world, expense, LastClosed);
        await ClosedWorld.Close(world);
        var list = expense ? Expenses : List;
        var note = $"<p>آذر ۱۴۰۵ بسته است. {name} این ماه اصلاح یا لغو نمی‌شود.</p>";

        var closed = await world.Page($"{list}?month=1405-09");

        Assert.Single(Regex.Matches(closed, Regex.Escape(note)));
        Assert.Contains(Link, closed);
        Assert.True(closed.IndexOf("نمایش این ماه", StringComparison.Ordinal) < closed.IndexOf(note, StringComparison.Ordinal));
        Assert.Contains($"href=\"{list}/new\"", closed);
        Assert.DoesNotContain("بسته است", await world.Page($"{list}?month=1405-10"));
    }

    [Fact]
    public async Task Paid_and_unpaid_stay_possible_and_move_only_the_fund()
    {
        await using var world = await World();
        var entry = await Add(world, expense: true, LastClosed);
        await ClosedWorld.Close(world);
        var balances = await Balances(world);

        var paid = await TestApp.Post(world.Manager, entry, Form(await world.Manager.GetStringAsync(entry), "paid"), []);
        var fund = await Fund(world);
        var unpaid = await TestApp.Post(world.Manager, entry, Form(await world.Manager.GetStringAsync(entry), "paid"), []);

        Assert.Equal(($"{entry}?done=paid", $"{entry}?done=unpaid"), (Location(paid), Location(unpaid)));
        Assert.Equal((-1000L, 0L), (fund, await Fund(world)));
        Assert.Equal(balances, await Balances(world));
    }

    [Fact]
    public async Task A_missing_bill_is_added_and_then_not_replaced()
    {
        await using var world = await World();
        var entry = await Add(world, expense: true, LastClosed);
        await ClosedWorld.Close(world);
        var before = await world.Page(entry);
        Assert.Contains("آذر ۱۴۰۵ بسته است؛ پس از بارگذاری، قبض جایگزین نمی‌شود.</p>", before);
        var form = Form(await world.Manager.GetStringAsync(entry), "bill");

        var added = await Send(world, entry, form, [], Pdf);
        var page = await world.Page(Location(added));
        // The same file from the form of before: it was saved.
        var twice = await Send(world, entry, form, [], Pdf);
        var other = await Send(world, entry, form, [], OtherPdf);
        var refused = await world.Page(Location(other));

        Assert.Contains("✓ قبض بارگذاری شد.", page);
        Assert.Contains("<p class=\"field-help\">آذر ۱۴۰۵ بسته است؛ قبض جایگزین نمی‌شود.</p>", page);
        Assert.DoesNotContain("جایگزینی قبض", page);
        Assert.DoesNotContain("type=\"file\"", page);
        Assert.Equal($"{entry}?done=bill", Location(twice));
        Assert.Contains("<p>قبض جایگزین نشد. آذر ۱۴۰۵ بسته است و قبض قبلی تغییر نکرده است.</p>", refused);
        Assert.Contains("<p>برای جایگزینی، اول ماه را بازگشایی کنید.</p>", refused);
        Assert.Equal(Pdf, await File.ReadAllBytesAsync(Assert.Single(Files(world))));
    }

    [Fact]
    public async Task A_bill_on_the_first_open_day_is_replaced_as_before()
    {
        await using var world = await World();
        var entry = await Add(world, expense: true, FirstOpen);
        await ClosedWorld.Close(world);
        await Send(world, entry, Form(await world.Manager.GetStringAsync(entry), "bill"), [], Pdf);

        var replaced = await Send(world, entry, Form(await world.Manager.GetStringAsync(entry), "bill"), [], OtherPdf);

        Assert.Equal($"{entry}?done=bill", Location(replaced));
        Assert.Equal(OtherPdf, await File.ReadAllBytesAsync(Assert.Single(Files(world))));
    }

    // Issue 49: "already saved" comes before "closed", with the lines about changing it as they are now.
    [Fact]
    public async Task An_expense_form_saved_before_closing_still_answers_saved()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync($"{Expenses}/new");
        var fields = ExpenseScreenTests.Fields("100", LastClosed);
        var first = await Send(world, $"{Expenses}/new", form, fields, Pdf);
        await ClosedWorld.Close(world);

        var same = await Send(world, $"{Expenses}/new", form, fields, Pdf);
        var other = await Send(world, $"{Expenses}/new", form, new(fields) { ["Input.Amount"] = "200" }, OtherPdf);

        Assert.Equal(Location(first), Location(same));
        Assert.Equal($"{Expenses}/1?done=resent-file", Location(other));
        Assert.Equal(
            [
                "این هزینه پیش‌تر ذخیره شده است. تغییرات تازه اعمال نشد.",
                "فایل قبضی که این بار انتخاب کردید ذخیره نشد.",
                "مشخصات زیر همان است که ذخیره شده. آذر ۱۴۰۵ بسته است؛ برای تغییر، اول ماه را بازگشایی کنید.",
                "اگر هزینه دیگری را وارد می‌کردید، آن ثبت نشده است.",
            ],
            Warning(await world.Page(Location(other))));
        Assert.Single(await ExpensesOf(world));
    }

    [Fact]
    public async Task A_file_sent_again_for_a_closed_expense_without_a_bill_can_still_be_added_below()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync($"{Expenses}/new");
        var fields = ExpenseScreenTests.Fields("100", LastClosed);
        await TestApp.Post(world.Manager, $"{Expenses}/new", form, new(fields));
        await ClosedWorld.Close(world);

        var other = await Send(world, $"{Expenses}/new", form, fields, Pdf);

        Assert.Contains("فایل قبضی که این بار انتخاب کردید ذخیره نشد. برای گذاشتن آن، از بخش «قبض» در پایین استفاده کنید.",
            Warning(await world.Page(Location(other))));
    }

    [Fact]
    public async Task A_payment_form_saved_before_closing_still_answers_saved()
    {
        await using var world = await World();
        var unit = await UnitId(world);
        var form = await Show(world, Fields(unit, "100", LastClosed));
        var fields = new Dictionary<string, string>(Fields(unit, "100", LastClosed)) { ["Input.Payer"] = Payer(form) };
        var first = await TestApp.Post(world.Manager, New, form, new(fields));
        await ClosedWorld.Close(world);

        var same = await TestApp.Post(world.Manager, New, form, new(fields));
        var other = await TestApp.Post(world.Manager, New, form, new(fields) { ["Input.Amount"] = "200" });

        Assert.Equal(Location(first), Location(same));
        Assert.Contains("مشخصات زیر همان است که ثبت شده. آذر ۱۴۰۵ بسته است؛ برای تغییر، اول ماه را بازگشایی کنید.",
            Warning(await world.Page(Location(other))));
        Assert.Single(await Stored(world));
    }

    [Theory]
    [InlineData(true, "این هزینه بعداً اصلاح شده است. برای تغییر، «دیدن هزینه جایگزین» را بزنید.")]
    [InlineData(false, "این پرداخت بعداً اصلاح شده است. برای تغییر، «دیدن پرداخت جایگزین» را بزنید.")]
    public async Task A_replacement_in_a_closed_month_is_not_offered_for_correction(bool expense, string line)
    {
        await using var world = await World();
        // Corrected from the first open day into the month that is closed afterwards.
        var entry = await Add(world, expense, FirstOpen);
        await Correct(world, entry, expense, "2000", LastClosed);
        await ClosedWorld.Close(world);

        Assert.Contains(line, Warning(await world.Page($"{entry}?done=resent")));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task A_correction_saved_before_closing_is_saved_when_sent_again(bool expense, bool closed)
    {
        await using var world = await World();
        var entry = await Add(world, expense, LastClosed);
        var (form, fields) = await CorrectForm(world, entry, expense, "2000", closed ? LastClosed : FirstOpen);
        var first = await TestApp.Post(world.Manager, $"{entry}/correct", form, new(fields));
        await ClosedWorld.Close(world);

        var again = await TestApp.Post(world.Manager, $"{entry}/correct", form, new(fields));

        Assert.Equal(Location(first), Location(again));
        Assert.Equal(2, await Count(world, expense));
    }

    // After "save and next" the form starts with the date of the one before, but never with a closed day.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_next_form_does_not_start_on_a_closed_day(bool expense)
    {
        await using var world = await World();
        await Add(world, expense, LastClosed);
        await ClosedWorld.Close(world);

        var html = await world.Page($"{(expense ? Expenses : List)}/new?saved=1");

        Assert.Contains("value=\"۱۴۰۵/۱۰/۰۶\"", html);
        Assert.DoesNotContain("value=\"۱۴۰۵/۰۹/۳۰\"", html);
    }

    [Fact]
    public async Task A_former_tenant_pays_an_old_debt_in_an_open_month()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world, "1405/09/05");
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/09/20", noNew: true);
        await ClosedWorld.Close(world);

        await Pay(world, unit, "500", FirstOpen, phone: SettingsWorld.Tenant);

        Assert.Equal(Day(10, 1), Assert.Single(await Stored(world)).Date);
    }

    // The month is closed by someone else after the page has read the months and before it saves: the form
    // waits for the write lock, and must ask again when it has it.
    [Theory]
    [InlineData("new-expense")]
    [InlineData("new-payment")]
    [InlineData("correct-expense")]
    [InlineData("correct-payment")]
    [InlineData("cancel-expense")]
    [InlineData("cancel-payment")]
    [InlineData("bill")]
    public async Task A_month_closed_while_a_form_is_being_saved_still_refuses_it(string what)
    {
        await using var world = await World();
        var expense = !what.EndsWith("payment");
        var entry = await Add(world, expense, LastClosed);
        if (what == "bill")
        {
            await Send(world, entry, Form(await world.Manager.GetStringAsync(entry), "bill"), [], Pdf);
        }

        var before = await Snapshot(world);
        var address = what switch
        {
            "new-expense" => $"{Expenses}/new",
            "new-payment" => New,
            "bill" => entry,
            _ => $"{entry}/{what.Split('-')[0]}",
        };
        var fields = new Dictionary<string, string>();
        var form = "";
        if (what == "new-payment" || what == "correct-payment")
        {
            (form, fields) = await PaymentForm(world, address, "2000", LastClosed);
        }
        else
        {
            form = what == "bill" ? Form(await world.Manager.GetStringAsync(entry), "bill")
                : await world.Manager.GetStringAsync(address);
            fields = what.EndsWith("expense") && !what.StartsWith("cancel")
                ? ExpenseScreenTests.Fields("2000", LastClosed) : [];
        }

        var manager = await Person(world, TestApp.Manager);
        Task<HttpResponseMessage> sending = null!;
        await world.InDatabase(async database =>
        {
            await using var transaction = await database.Database.BeginTransactionAsync();
            database.MonthClosings.Add(new MonthClosing { LastDay = Day(9, 30), By = manager });
            await database.SaveChangesAsync();
            sending = Task.Run(() => what == "bill"
                ? Send(world, address, form, fields, OtherPdf)
                : TestApp.Post(world.Manager, address, form, fields));
            await Task.Delay(700);
            Assert.False(sending.IsCompleted);
            await transaction.CommitAsync();
            return true;
        });
        var response = await sending;

        Assert.Equal(before, await Snapshot(world));
        Assert.Contains("آذر ۱۴۰۵ بسته است", response.StatusCode == HttpStatusCode.Redirect
            ? await world.Page(Location(response)) : await TestApp.Read(response));
    }

    // An owner with both accounts, so that every entry has someone.
    private static async Task<SettingsWorld> World()
    {
        var world = await SettingsWorld.Create();
        await world.Unit("1");
        return world;
    }

    private static Task<int> UnitId(SettingsWorld world) =>
        world.InDatabase(database => database.Units.Select(unit => unit.Id).FirstAsync());

    /// <summary>Records an entry of 1000 rials and answers its address.</summary>
    private static async Task<string> Add(SettingsWorld world, bool expense, string date)
    {
        if (!expense)
        {
            return $"{List}/{await Pay(world, await UnitId(world), "1000", date)}";
        }

        Assert.Equal(HttpStatusCode.Redirect,
            (await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields("1000", date))).StatusCode);
        return $"{Expenses}/{(await ExpensesOf(world)).Max(entry => entry.Id)}";
    }

    private static async Task<(string Form, Dictionary<string, string> Fields)> CorrectForm(
        SettingsWorld world, string entry, bool expense, string amount, string date) => expense
        ? (await world.Manager.GetStringAsync($"{entry}/correct"), ExpenseScreenTests.Fields(amount, date))
        : await PaymentForm(world, $"{entry}/correct", amount, date);

    private static async Task<(string Form, Dictionary<string, string> Fields)> PaymentForm(
        SettingsWorld world, string address, string amount, string date)
    {
        var fields = Fields(await UnitId(world), amount, date);
        var form = await Show(world, fields, address);
        return (form, new(fields) { ["Input.Payer"] = Payer(form) });
    }

    private static async Task<HttpResponseMessage> Correct(
        SettingsWorld world, string entry, bool expense, string amount, string date)
    {
        var (form, fields) = await CorrectForm(world, entry, expense, amount, date);
        return await TestApp.Post(world.Manager, $"{entry}/correct", form, fields);
    }

    private static async Task Answers(HttpResponseMessage response, bool saved, params string[] shown)
    {
        Assert.Equal(saved ? HttpStatusCode.Redirect : HttpStatusCode.OK, response.StatusCode);
        if (!saved)
        {
            var html = await TestApp.Read(response);
            Assert.All(shown, part => Assert.Contains(part, html));
            Assert.Contains("role=\"alert\" tabindex=\"-1\" autofocus", html);
        }
    }

    private static Task<List<ExpenseEntry>> ExpensesOf(SettingsWorld world) => world.InDatabase(database =>
        database.Expenses.AsNoTracking().Include(expense => expense.Shares).OrderBy(expense => expense.Id).ToListAsync());

    private static async Task<int> Count(SettingsWorld world, bool expense) =>
        expense ? (await ExpensesOf(world)).Count : (await Stored(world)).Count;

    private static async Task<bool[]> Cancelled(SettingsWorld world, bool expense) => expense
        ? [.. (await ExpensesOf(world)).Select(entry => entry.CancelledOn is not null)]
        : [.. (await Stored(world)).Select(entry => entry.CancelledOn is not null)];

    // Every entry with what must not change.
    private static async Task<List<(int, long, DateOnly, DateOnly?, string?)>> Snapshot(SettingsWorld world) =>
    [
        .. (await ExpensesOf(world)).Select(e => (e.Id, e.Amount, e.Date, e.CancelledOn, e.Bill)),
        .. (await Stored(world)).Select(p => (p.Id, p.Amount, p.Date, p.CancelledOn, (string?)null)),
    ];

    private static Task<long> Fund(SettingsWorld world) =>
        world.InDatabase(database => Task.FromResult(database.FundBalance()));

    private static async Task<(long, long)> Balances(SettingsWorld world)
    {
        var unit = await UnitId(world);
        var owner = await Person(world, SettingsWorld.Owner);
        return await world.InDatabase(database =>
        {
            var ledger = new UnitLedger(database, unit);
            return Task.FromResult((ledger.Balance(owner, AccountKind.Monthly), ledger.Balance(owner, AccountKind.Project)));
        });
    }

    /// <summary>The form of a page that is handled under this name.</summary>
    private static string Form(string page, string name) => Regex.Matches(page, "<form.*?</form>", RegexOptions.Singleline)
        .Select(match => match.Value).Single(form => form.Contains($"name=\"_handler\" value=\"{name}\""));

    private static string[] Warning(string page) => Regex.Matches(
            Regex.Match(page, "<div class=\"alert warning resent\".*?</div>", RegexOptions.Singleline).Value,
            "<p>(?:<strong>)?([^<]*)")
        .Select(match => match.Groups[1].Value.Trim()).ToArray();

    private static string Location(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var path = TestApp.PathOf(response.Headers.Location);
        return path.StartsWith('/') ? path : "/" + path;
    }

    private static Task<HttpResponseMessage> Send(
        SettingsWorld world, string address, string form, Dictionary<string, string> fields, byte[] content)
    {
        var all = new Dictionary<string, string>(fields);
        foreach (Match hidden in Regex.Matches(form, "<input type=\"hidden\" name=\"([^\"]+)\" value=\"([^\"]*)\""))
        {
            all[hidden.Groups[1].Value] = WebUtility.HtmlDecode(hidden.Groups[2].Value);
        }

        var body = new MultipartFormDataContent();
        foreach (var (key, value) in all)
        {
            body.Add(new StringContent(value), $"\"{key}\"");
        }

        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        file.Headers.TryAddWithoutValidation("Content-Disposition", "form-data; name=\"Input.File\"; filename=\"bill.pdf\"");
        body.Add(file);
        return world.Manager.PostAsync(address, body);
    }

    private static string[] Files(SettingsWorld world) =>
        Directory.GetFiles(Path.Combine(world.App.DataFolder, "bills"));
}
