using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.CurrencySteps;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.ResidentHomeTests;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// The five forms with amounts, each in the unit it was opened with: docs/design/issue-83/notes.md. All
// names and amounts are invented. The clock stands at 1405/10/06.
public class CurrencyFormTests
{
    private const string NewExpense = "/manager/expenses/new";
    private const string CorrectExpense = "/manager/expenses/1/correct";
    private const string NewPayment = New;
    private const string CorrectPayment = "/manager/payments/1/correct";

    private const string NotPositive = "مبلغ باید بیشتر از صفر باشد.";
    private const string NoSign = "بدون علامت منفی.";
    private const string OneDecimal = "حداکثر یک رقم اعشار بنویسید، مثل ۱۲۳٬۴۵۶٫۷. هزارها را با نقطه جدا نکنید.";
    private const string NotAnAmount = "مبلغ را به تومان وارد کنید، مثل ۱۲۵٬۰۰۰ یا ۱۲۳٬۴۵۶٫۷. ممیز را می‌توانید با نقطه بنویسید.";
    private const string TooLarge = "مبلغ خیلی بزرگ است.";
    private const string NotSaved = "ذخیره نشد. موارد زیر را درست کنید.";
    private const string Unchanged = "چیزی تغییر نکرده است.";
    private const string UnknownUnit = "ذخیره نشد. معلوم نشد مبلغ با کدام واحد پول نوشته شده است.";
    private const string UnknownUnits = "ذخیره نشد. معلوم نشد مبلغ‌ها با کدام واحد پول نوشته شده است.";

    // The amount stored before, in rials, by the pages that correct and by the opening balances.
    private const long Before = 1_234_567;

    public static TheoryData<string> Forms => [NewExpense, CorrectExpense, NewPayment, CorrectPayment, Balances];

    public static TheoryData<string, string> FormsAndUnits
    {
        get
        {
            var all = new TheoryData<string, string>();
            foreach (var form in (string[])[NewExpense, CorrectExpense, NewPayment, CorrectPayment, Balances])
            {
                all.Add(form, "rial");
                all.Add(form, "toman");
            }

            return all;
        }
    }

    [Theory]
    [MemberData(nameof(FormsAndUnits))]
    public async Task A_fresh_form_is_in_the_chosen_unit(string address, string unit)
    {
        await using var world = await World();
        await Choose(world, unit);

        var html = await world.Page(address);

        var (word, other, mode, stored) = unit == "rial"
            ? ("ریال", "تومان", "numeric", "۱٬۲۳۴٬۵۶۷") : ("تومان", "ریال", "decimal", "۱۲۳٬۴۵۶٫۷");
        Assert.Matches($"<input type=\"hidden\" name=\"Input.Currency\" value=\"{unit}\" autocomplete=\"off\"", html);
        Assert.Single(Regex.Matches(html, "name=\"Input.Currency\""));
        string[] labels = address == Balances
            ? [$"<label for=\"fund\">موجودی اول صندوق ({word})</label>", $">ماهانه ({word})</label>", $">عمرانی ({word})</label>"]
            : [$"<label for=\"amount\">مبلغ ({word})</label>"];
        Assert.All(labels, label => Assert.Contains(label, html));
        Assert.DoesNotContain(other, html);
        Assert.DoesNotContain("این فرم با", html);
        Assert.Equal(address is NewExpense or NewPayment ? "" : stored, Field(html, Name(world, address)));
        Assert.All(AmountFields(html), field =>
        {
            Assert.Contains($"inputmode=\"{mode}\"", field);
            Assert.Contains("autocomplete=\"off\"", field);
        });
        if (address is NewExpense or CorrectExpense)
        {
            // The card that shows while a file is sent: the script puts the typed text beside this label.
            Assert.Matches($"<dt>مبلغ \\({word}\\)</dt>\\s*<dd data-row=\"amount\"></dd>", html);
        }
    }

    [Fact]
    public async Task The_upload_card_of_a_saved_expense_has_its_word_beside_the_amount()
    {
        await using var world = await World();
        await Choose(world, "toman");

        Assert.Matches("<dt>مبلغ</dt>\\s*<dd data-row=\"amount\">۱۲۳٬۴۵۶٫۷ تومان</dd>", await world.Page("/manager/expenses/1"));
    }

    [Theory]
    [InlineData("125000", 1_250_000)]
    [InlineData("125,000", 1_250_000)]
    [InlineData("۱۲۵٬۰۰۰", 1_250_000)]
    [InlineData("125000.0", 1_250_000)]
    [InlineData("123456.8", 1_234_568)]
    [InlineData("123,456.8", 1_234_568)]
    [InlineData("۱۲۳٬۴۵۶٫۸", 1_234_568)]
    [InlineData("0.5", 5)]
    public async Task Tomans_are_saved_as_rials_by_every_form(string typed, long rials)
    {
        await using var world = await World();
        await Choose(world, "toman");

        foreach (var address in new[] { NewExpense, CorrectExpense, NewPayment, CorrectPayment, Balances })
        {
            await Saves(world, address, await world.Page(address), typed, rials);
        }

        Assert.Equal(rials, await Fund(world));
    }

    [Fact]
    public async Task The_largest_amount_is_read_and_saved_exactly()
    {
        await using var world = await World(before: null);
        await Choose(world, "toman");
        // One form for each database: two such amounts do not fit together in a balance.
        await Saves(world, NewPayment, await world.Page(NewPayment), "922337203685477580.7", long.MaxValue);
        Assert.Contains("۹۲۲٬۳۳۷٬۲۰۳٬۶۸۵٬۴۷۷٬۵۸۰٫۷ تومان", await world.Page($"{List}/1"));

        await using var second = await World(before: null);
        await Choose(second, "toman");
        await Saves(second, NewExpense, await second.Page(NewExpense), "۹۲۲٬۳۳۷٬۲۰۳٬۶۸۵٬۴۷۷٬۵۸۰٫۷", long.MaxValue);
        Assert.Contains("۹۲۲٬۳۳۷٬۲۰۳٬۶۸۵٬۴۷۷٬۵۸۰٫۷ تومان", await second.Page("/manager/expenses/1"));

        await using var third = await World(before: null);
        await Choose(third, "toman");
        await Saves(third, Balances, await third.Page(Balances), "922337203685477580.7", long.MaxValue, fund: "0");
    }

    [Theory]
    [InlineData("-5", NotPositive, NoSign)]
    [InlineData("-12.34", NotPositive, NoSign)]
    [InlineData("−۵", NotPositive, NoSign)]
    [InlineData("12.34", OneDecimal, OneDecimal)]
    [InlineData("12.50", OneDecimal, OneDecimal)]
    [InlineData("1.250", OneDecimal, OneDecimal)]
    [InlineData("۱۲٫۳۴", OneDecimal, OneDecimal)]
    [InlineData("12.", NotAnAmount, NotAnAmount)]
    [InlineData(".5", NotAnAmount, NotAnAmount)]
    [InlineData("1.2.3", NotAnAmount, NotAnAmount)]
    [InlineData("12,5", NotAnAmount, NotAnAmount)]
    [InlineData("1.250.000", NotAnAmount, NotAnAmount)]
    [InlineData("۱۲۳/۷", NotAnAmount, NotAnAmount)]
    [InlineData("abc", NotAnAmount, NotAnAmount)]
    [InlineData("", NotAnAmount, null)]
    [InlineData("0", NotPositive, null)]
    [InlineData("0.0", NotPositive, null)]
    [InlineData("922337203685477580.8", TooLarge, TooLarge)]
    [InlineData("99999999999999999999999999", TooLarge, TooLarge)]
    public async Task A_wrong_amount_in_tomans_is_refused_and_stays_in_the_field(string typed, string message, string? opening)
    {
        await using var world = await World();
        await Choose(world, "toman");

        foreach (var address in new[] { NewExpense, CorrectExpense, NewPayment, CorrectPayment })
        {
            await Refuses(world, address, typed, message);
        }

        if (opening is not null)
        {
            await Refuses(world, Balances, typed, opening);
            // The fund is a field of its own.
            var html = await TestApp.Read(await Send(world, Balances, await world.Page(Balances), "7", fund: typed));
            Assert.Contains($"<p id=\"fund-error\" class=\"field-error\">{opening}</p>", html);
            Assert.Equal(typed, Field(html, "Input.Fund"));
        }
    }

    [Fact]
    public async Task An_empty_opening_balance_or_fund_is_zero_in_tomans_too()
    {
        await using var world = await World();
        await Choose(world, "toman");

        await Saves(world, Balances, await world.Page(Balances), "", 0, fund: " ", status: "settled");

        Assert.Equal(0, await Fund(world));
        Assert.Empty(await world.Stored());
    }

    [Theory]
    [InlineData("12.5", "مبلغ را به ریال و بدون اعشار وارد کنید.", "مبلغ را به ریال وارد کنید.", "فقط ریال کامل و بدون علامت منفی بنویسید.")]
    [InlineData("12.0", "مبلغ را به ریال و بدون اعشار وارد کنید.", "مبلغ را به ریال وارد کنید.", "فقط ریال کامل و بدون علامت منفی بنویسید.")]
    [InlineData("9223372036854775808", "مبلغ را به ریال و بدون اعشار وارد کنید.", TooLarge, "فقط ریال کامل و بدون علامت منفی بنویسید.")]
    [InlineData("-12.5", "مبلغ را به ریال و بدون اعشار وارد کنید.", NotPositive, NoSign)]
    [InlineData("-5", NotPositive, NotPositive, NoSign)]
    public async Task A_form_in_rials_answers_as_before(string typed, string expense, string payment, string opening)
    {
        await using var world = await World();

        await Refuses(world, NewExpense, typed, expense);
        await Refuses(world, CorrectExpense, typed, expense);
        await Refuses(world, NewPayment, typed, payment);
        await Refuses(world, CorrectPayment, typed, payment);
        await Refuses(world, Balances, typed, opening);
    }

    [Theory]
    [MemberData(nameof(FormsAndUnits))]
    public async Task A_form_is_read_in_the_unit_it_was_opened_with_after_a_switch(string address, string opened)
    {
        await using var world = await World();
        await Choose(world, opened);
        var form = await world.Page(address);
        await Choose(world, Other(opened));

        var response = await Saves(world, address, form, "7000", opened == "rial" ? 7_000 : 70_000);

        var after = await world.Page(TestApp.PathOf(response.Headers.Location));
        var shown = opened == "rial" ? "۷۰۰" : "۷۰٬۰۰۰";
        Assert.Contains(address == Balances ? $"value=\"{shown}\"" : $"{shown} {Word(Other(opened))}", after);
        Assert.DoesNotContain(Word(opened), after);
    }

    [Theory]
    [MemberData(nameof(FormsAndUnits))]
    public async Task A_form_that_comes_back_keeps_its_unit_and_says_so(string address, string opened)
    {
        await using var world = await World();
        await Choose(world, opened);
        var form = await world.Page(address);

        // Another field is wrong: the fund, the date, or the payer, who is not the one of the form.
        Task<HttpResponseMessage> Wrong() => address is NewPayment or CorrectPayment
            ? Send(world, address, form, "7000", payer: "")
            : Send(world, address, form, "7000", date: "x", fund: "x");
        var same = await TestApp.Read(await Wrong());
        Assert.DoesNotContain("این فرم با", same);

        await Choose(world, Other(opened));
        var html = await TestApp.Read(await Wrong());

        var word = Word(opened);
        Assert.Contains(NotSaved, html);
        Assert.Equal("7000", Field(html, Name(world, address)));
        Assert.Contains($"({word})</label>", html);
        Assert.DoesNotContain(Word(Other(opened)), html);
        Assert.Contains($"name=\"Input.Currency\" value=\"{opened}\"", html);
        if (address == Balances)
        {
            Assert.Matches($"(?s)<div class=\"alert error\".*<div class=\"alert warning\">این فرم با {word} باز شده است. همه مبلغ‌ها را به {word} بنویسید.</div>.*<div class=\"alert info\">", html);
        }
        else
        {
            Assert.Contains($"<p id=\"amount-hint\" class=\"field-help\">این فرم با {word} باز شده است. مبلغ را به {word} بنویسید.</p>", html);
            Assert.Matches("<input id=\"amount\"[^>]*aria-describedby=\"amount-hint\"", html);
        }

        if (address is NewPayment or CorrectPayment)
        {
            Assert.Matches($"مانده ماهانه او: [۰-۹٬٫]+ {word} ", html);
        }

        // Put right and saved, what is stored is what was typed in the unit of the form.
        await Saves(world, address, html, "7000", opened == "rial" ? 7_000 : 70_000);
    }

    [Theory]
    [InlineData(CorrectExpense)]
    [InlineData(CorrectPayment)]
    public async Task The_extra_text_is_read_before_the_error(string address)
    {
        await using var world = await World();
        var form = await world.Page(address);
        await Choose(world, "toman");

        var html = await TestApp.Read(await Send(world, address, form, "12.5"));

        Assert.Matches("(?s)<input id=\"amount\"[^>]*aria-describedby=\"amount-hint amount-error\"[^>]*>\\s*<p id=\"amount-hint\".*?</p>\\s*<p id=\"amount-error\"", html);
    }

    [Theory]
    [MemberData(nameof(FormsAndUnits))]
    public async Task A_form_refused_by_a_closed_month_keeps_its_unit(string address, string opened)
    {
        await using var world = await World(date: "1405/09/20");
        await Choose(world, opened);
        var form = await world.Page(address);
        await Choose(world, Other(opened));
        await ClosedWorld.Close(world);

        var html = await TestApp.Read(await Send(world, address, form, "7000", date: "1405/09/20"));

        Assert.Contains("بسته است", html);
        Assert.Equal("7000", Field(html, Name(world, address)));
        Assert.Contains($"این فرم با {Word(opened)} باز شده است.", html);
        Assert.DoesNotContain(Word(Other(opened)), html);

        await ClosedWorld.Reopen(world);
        await Saves(world, address, html, "7000", opened == "rial" ? 7_000 : 70_000, date: "1405/09/20");
    }

    [Theory]
    [InlineData(CorrectExpense, false)]
    [InlineData(CorrectExpense, true)]
    [InlineData(CorrectPayment, false)]
    [InlineData(CorrectPayment, true)]
    public async Task A_correction_saved_as_it_was_opened_changes_nothing(string address, bool switched)
    {
        await using var world = await World();
        await Choose(world, "toman");
        var form = await world.Page(address);
        Assert.Equal("۱۲۳٬۴۵۶٫۷", Field(form, "Input.Amount"));
        if (switched)
        {
            await Choose(world, "rial");
        }

        var html = await TestApp.Read(await Send(world, address, form, Field(form, "Input.Amount")));

        Assert.Contains(Unchanged, html);
        Assert.Contains("مبلغ (تومان)", html);
        Assert.Equal("۱۲۳٬۴۵۶٫۷", Field(html, "Input.Amount"));
        Assert.Equal(switched, html.Contains("این فرم با تومان باز شده است."));
        Assert.Equal(1, await Count(world, address));

        await Saves(world, address, html, "123456.8", 1_234_568);
    }

    [Theory]
    [InlineData(NewPayment, "rial")]
    [InlineData(NewPayment, "toman")]
    [InlineData(CorrectPayment, "rial")]
    [InlineData(CorrectPayment, "toman")]
    public async Task The_payer_button_keeps_the_unit_of_the_form_and_what_is_typed(string address, string opened)
    {
        await using var world = await World();
        await Choose(world, opened);
        var form = await world.Page(address);
        await Choose(world, Other(opened));

        var html = await TestApp.Read(await TestApp.Post(world.Manager, address, form,
            new(Fields(await Unit(world), "7000", kind: "project")) { ["Input.Show"] = "true" }));

        Assert.Equal("7000", Field(html, "Input.Amount"));
        Assert.Contains($"مبلغ ({Word(opened)})</label>", html);
        Assert.Contains($"مانده عمرانی او: {(opened == "rial" ? "۷۷٬۷۷۷" : "۷٬۷۷۷٫۷")} {Word(opened)} بستانکار</p>", html);
        Assert.Contains($"این فرم با {Word(opened)} باز شده است.", html);
        Assert.DoesNotContain(Word(Other(opened)), html);
    }

    [Theory]
    [InlineData(NewExpense, "correct")]
    [InlineData(NewPayment, "correct")]
    public async Task The_same_amount_is_the_same_form_again_in_either_unit(string address, string correct)
    {
        await using var world = await World(before: null);
        var entry = address.Replace("new", "1");
        foreach (var (page, tomans, persian, rials) in new[]
        {
            (address, "700.5", "۷۰۰٫۵", 7005L), ($"{entry}/{correct}", "800.5", "۸۰۰٫۵", 8005L),
        })
        {
            var rial = await world.Page(page);
            var toman = InUnit(rial, "toman");
            var saved = await Send(world, page, toman, tomans);
            var count = await Count(world, address);

            var again = await Send(world, page, toman, persian);
            var inRials = await Send(world, page, rial, $"{rials}");
            var other = await Send(world, page, rial, tomans[..3]);
            var unreadable = await Send(world, page, toman, $"{tomans}5");

            Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
            Assert.Equal(saved.Headers.Location, again.Headers.Location);
            Assert.Equal(saved.Headers.Location, inRials.Headers.Location);
            Assert.EndsWith("?done=resent", TestApp.PathOf(other.Headers.Location));
            Assert.EndsWith("?done=resent", TestApp.PathOf(unreadable.Headers.Location));
            Assert.Equal(count, await Count(world, address));
            Assert.Equal(rials, await Amount(world, address));
        }
    }

    [Fact]
    public async Task Opening_balances_sent_again_after_closing_are_the_same_in_either_unit()
    {
        await using var world = await World();
        var rial = await world.Page(Balances);
        var toman = InUnit(rial, "toman");
        await Saves(world, Balances, toman, "700.5", 7005, fund: "0.5");
        await ClosedWorld.Close(world);

        foreach (var (form, amount, fund, same) in new[]
        {
            (toman, "700.5", "0.5", true), (rial, "7005", "5", true), (rial, "700", "5", false), (toman, "7005", "0.5", false),
        })
        {
            var answer = await Send(world, Balances, form, amount, fund: fund);
            Assert.Equal(same ? HttpStatusCode.Redirect : HttpStatusCode.OK, answer.StatusCode);
        }

        Assert.Equal(7005, await Amount(world, Balances));
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public async Task A_form_without_a_unit_is_read_in_rials(string address)
    {
        await using var world = await World();
        await Choose(world, "toman");
        var form = Regex.Replace(await world.Page(address), "<input type=\"hidden\" name=\"Input.Currency\"[^>]*>", "");

        var refused = await TestApp.Read(await Send(world, address, form, "12.5"));
        Assert.Contains("این فرم با ریال باز شده است.", refused);
        Assert.Contains("name=\"Input.Currency\" value=\"rial\"", refused);

        await Saves(world, address, form, "7000", 7_000);
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public async Task A_form_with_an_unknown_unit_saves_nothing_and_asks_for_the_amounts_again(string address)
    {
        await using var world = await World();
        await Choose(world, "toman");
        var form = await world.Page(address);
        var (count, before) = (await Count(world, address), await Amount(world, address));

        foreach (var unknown in new[] { "dollar", "", "Toman", "ریال" })
        {
            var response = await Send(world, address, InUnit(form, unknown), "7000", fund: "");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await TestApp.Read(response);

            var (what, then) = address == Balances
                ? (UnknownUnits, "مبلغ‌ها پاک شد. همه را دوباره وارد کنید؛ جای خالی یعنی صفر.")
                : (UnknownUnit, "مبلغ پاک شد. آن را دوباره وارد کنید.");
            Assert.Matches($"role=\"alert\" tabindex=\"-1\" autofocus>\\s*<p>{what}</p>\\s*<p>{then}</p>", html);
            Assert.Single(Regex.Matches(html, " autofocus"));
            Assert.All(AmountFields(html), field => Assert.DoesNotMatch(" value=\"[^\"]", field));
            Assert.Contains("name=\"Input.Currency\" value=\"toman\"", html);
            // Only a field that held something has the message.
            Assert.Single(Regex.Matches(html, "class=\"field-error\">مبلغ را دوباره به تومان وارد کنید.</p>"));
            Assert.Single(Regex.Matches(html, "class=\"field-error\">"));
            Assert.DoesNotContain("این فرم با", html);
            Assert.DoesNotContain("ریال", html);
            if (address == Balances)
            {
                Assert.Matches($"(?s)name=\"Input.Statuses\\[{await Monthly(world)}\\]\".*?<option value=\"owes\" selected", html);
            }
            else
            {
                Assert.Equal("1405/10/05", Field(html, "Input.Date"));
            }

            Assert.Equal((count, before), (await Count(world, address), await Amount(world, address)));
            Assert.Equal(Before, await Fund(world));
        }

        // Two units are no unit either.
        var twice = await TestApp.Read(await world.Manager.PostAsync(address, new FormUrlEncodedContent(
            (await Values(world, address, form, "7000")).Append(new("Input.Currency", "rial")))));
        Assert.Contains("معلوم نشد", twice);
        Assert.Equal((count, before), (await Count(world, address), await Amount(world, address)));

        await Saves(world, address, await TestApp.Read(await Send(world, address, InUnit(form, "x"), "7000")), "7000", 70_000);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_same_expense_is_stored_the_same_from_either_unit(bool shared)
    {
        await using var world = await World(before: null);
        await world.Unit("4", NextName, Next);
        await world.Unit("5", NextName, Next);
        foreach (var (unit, typed) in new[] { ("rial", "1000001"), ("toman", "100000.1") })
        {
            await Choose(world, unit);
            var fields = ExpenseScreenTests.Fields(typed, "1405/10/05");
            if (!shared)
            {
                fields["Input.Split"] = "one";
                fields["Input.Unit"] = (await Unit(world)).ToString();
            }

            await ExpenseScreenTests.Save(world, fields);
        }

        var stored = await world.InDatabase(database => database.Expenses.Include(e => e.Shares).OrderBy(e => e.Id).ToListAsync());

        Assert.Equal(2, stored.Count);
        Assert.Equal(1_000_001, stored[0].Amount);
        Assert.Equal(stored[0].Sent, stored[1].Sent);
        Assert.Equal(
            stored[0].Shares.OrderBy(s => s.UnitId).Select(s => (s.UnitId, s.Weight, s.Amount)),
            stored[1].Shares.OrderBy(s => s.UnitId).Select(s => (s.UnitId, s.Weight, s.Amount)));
        Assert.Equal(1_000_001, stored[1].Shares.Sum(s => s.Amount));
    }

    // A payment already saved when the units came keeps the text it is compared by.
    [Fact]
    public async Task The_text_a_form_is_compared_by_has_the_amount_in_rials_as_before()
    {
        await using var world = await World(before: null);
        await Choose(world, "toman");
        await Saves(world, NewExpense, await world.Page(NewExpense), "123456.7", Before);
        await Saves(world, NewPayment, await world.Page(NewPayment), "123456.7", Before);

        Assert.Equal("[2,0,null,1234567,\"2026-12-26\",null,false]",
            await world.InDatabase(database => database.Expenses.Select(e => e.Sent).SingleAsync()));
        Assert.Equal($"[\"{await Unit(world)}\",0,\"2026-12-26\",\"{await Person(world, Owner)}\",1234567,null]",
            await world.InDatabase(database => database.Payments.Select(p => p.Sent).SingleAsync()));
    }

    private static string Other(string unit) => unit == "rial" ? "toman" : "rial";

    private static string Word(string unit) => unit == "rial" ? "ریال" : "تومان";

    private static async Task Choose(SettingsWorld world, string unit)
    {
        await CurrencySteps.Choose(world.Manager, unit);
        world.Clock.Advance(TimeSpan.FromSeconds(1));
    }

    private static string InUnit(string form, string unit) =>
        Regex.Replace(form, "(name=\"Input.Currency\" value=\")[^\"]*", $"$1{unit}");

    /// <summary>Unit 3 with its owner; without an amount from before, nothing else is recorded.</summary>
    private static async Task<SettingsWorld> World(long? before = Before, string date = "1405/10/05")
    {
        var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        if (before is not null)
        {
            await world.SaveBalances($"{before}",
                (await world.Holding(unit, AccountKind.Monthly), $"{before}", "owes"),
                (await world.Holding(unit, AccountKind.Project), "77777", "credit"));
            await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields($"{before}", date));
            await Pay(world, unit, $"{before}", date);
        }

        return world;
    }

    private static Task<int> Unit(SettingsWorld world) => world.InDatabase(database =>
        database.Units.Where(unit => unit.Number == "3").Select(unit => unit.Id).SingleAsync());

    private static async Task<int> Monthly(SettingsWorld world) =>
        await world.Holding(await Unit(world), AccountKind.Monthly);

    private static string Name(SettingsWorld world, string address) => address == Balances
        ? $"Input.Amounts[{Monthly(world).GetAwaiter().GetResult()}]" : "Input.Amount";

    private static async Task<Dictionary<string, string>> Values(SettingsWorld world, string address, string form,
        string amount, string date = "1405/10/05", string fund = "0", string status = "owes", string? payer = null)
    {
        Dictionary<string, string> fields = address == Balances
            ? BalanceFields(fund, (await Monthly(world), amount, status),
                (await world.Holding(await Unit(world), AccountKind.Project), "", "settled"))
            : address is NewExpense or CorrectExpense ? ExpenseScreenTests.Fields(amount, date)
            : new(Fields(await Unit(world), amount, date)) { ["Input.Payer"] = payer ?? await Person(world, Owner) };
        foreach (Match hidden in Regex.Matches(form, "<input type=\"hidden\" name=\"([^\"]+)\" value=\"([^\"]*)\""))
        {
            fields[hidden.Groups[1].Value] = WebUtility.HtmlDecode(hidden.Groups[2].Value);
        }

        return fields;
    }

    private static async Task<HttpResponseMessage> Send(SettingsWorld world, string address, string form,
        string amount, string date = "1405/10/05", string fund = "0", string status = "owes", string? payer = null) =>
        await world.Manager.PostAsync(address,
            new FormUrlEncodedContent(await Values(world, address, form, amount, date, fund, status, payer)));

    private static async Task<HttpResponseMessage> Saves(SettingsWorld world, string address, string form,
        string amount, long rials, string date = "1405/10/05", string? fund = null, string status = "owes")
    {
        // A correction is made once; the next one is of the entry that replaced it.
        var response = await Send(world, address, form, amount, date, fund ?? (address == Balances ? amount : "0"), status);
        Assert.Equal((address, HttpStatusCode.Redirect), (address, response.StatusCode));
        Assert.DoesNotContain("resent", TestApp.PathOf(response.Headers.Location));
        Assert.Equal((address, rials), (address, await Amount(world, address)));
        return response;
    }

    private static async Task Refuses(SettingsWorld world, string address, string typed, string message)
    {
        var (count, before) = (await Count(world, address), await Amount(world, address));

        var response = await Send(world, address, await world.Page(address), typed);

        Assert.Equal((address, HttpStatusCode.OK), (address, response.StatusCode));
        var html = await TestApp.Read(response);
        Assert.Contains($"class=\"field-error\">{message}</p>", html);
        Assert.Single(Regex.Matches(html, "class=\"field-error\""));
        Assert.Equal(typed, Field(html, Name(world, address)));
        Assert.Equal((count, before), (await Count(world, address), await Amount(world, address)));
    }

    /// <summary>The amount saved last, in rials; of the opening balances the debt of the monthly account.</summary>
    private static async Task<long> Amount(SettingsWorld world, string address)
    {
        var monthly = await Monthly(world);
        return await world.InDatabase(async database => address switch
        {
            NewExpense or CorrectExpense => (await database.Expenses.Include(e => e.Shares)
                .OrderByDescending(e => e.Id).FirstOrDefaultAsync())?.Amount ?? 0,
            NewPayment or CorrectPayment => await database.Payments
                .OrderByDescending(p => p.Id).Select(p => p.Amount).FirstOrDefaultAsync(),
            _ => -await database.OpeningBalances.Where(b => b.HoldingId == monthly).Select(b => b.Amount).SingleOrDefaultAsync(),
        });
    }

    private static Task<int> Count(SettingsWorld world, string address) => world.InDatabase(database => address switch
    {
        NewExpense or CorrectExpense => database.Expenses.CountAsync(),
        NewPayment or CorrectPayment => database.Payments.CountAsync(),
        _ => database.OpeningBalances.CountAsync(),
    });

    private static Task<long> Fund(SettingsWorld world) =>
        world.InDatabase(database => Task.FromResult(database.OpeningFund()));

    private static IEnumerable<string> AmountFields(string html)
    {
        var fields = Regex.Matches(html, "<input id=\"(?:amount|amount-[0-9]+|fund)\"[^>]*>").Select(field => field.Value).ToList();
        Assert.NotEmpty(fields);
        return fields;
    }

    private static string Field(string html, string name)
    {
        var input = Regex.Match(html, $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*>").Value;
        Assert.NotEqual("", input);
        return Regex.Match(input, " value=\"([^\"]*)\"").Groups[1].Value;
    }
}
