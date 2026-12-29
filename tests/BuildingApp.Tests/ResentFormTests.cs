using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.PaymentWorld;

namespace BuildingApp.Tests;

// A saved form sent again with other values: docs/design/issue-49/notes.md. All names, numbers,
// amounts and files are invented. The clock of these tests stands at 1405/10/06.
public class ResentFormTests
{
    private const string Expenses = "/manager/expenses";
    private const string NewExpense = "/manager/expenses/new";

    private const string E1 = "این هزینه پیش‌تر ذخیره شده است. تغییرات تازه اعمال نشد.";
    private const string E2 = "مشخصات زیر همان است که ذخیره شده. برای تغییر آن «اصلاح» و برای لغو آن «لغو هزینه» را بزنید.";
    private const string F = "فایل قبضی که این بار انتخاب کردید ذخیره نشد. برای گذاشتن آن، از بخش «قبض» در پایین استفاده کنید.";
    private const string E3 = "اگر هزینه دیگری را وارد می‌کردید، آن ثبت نشده است.";
    private const string E3Link = "ثبت هزینه تازه";
    private const string C1 = "این اصلاح پیش‌تر ثبت شده است. تغییرات تازه اعمال نشد.";
    private const string ExpenseCorrected = "این هزینه بعداً اصلاح شده است. برای تغییر، «دیدن هزینه جایگزین» را بزنید و همان را اصلاح کنید.";
    private const string P1 = "این پرداخت پیش‌تر ثبت شده است. تغییرات تازه اعمال نشد.";
    private const string P2 = "مشخصات زیر همان است که ثبت شده. برای تغییر آن «اصلاح» و برای لغو آن «لغو پرداخت» را بزنید.";
    private const string P3 = "اگر پرداخت دیگری را وارد می‌کردید، آن ثبت نشده است.";
    private const string P3Link = "ثبت پرداخت تازه";
    private const string PaymentCorrected = "این پرداخت بعداً اصلاح شده است. برای تغییر، «دیدن پرداخت جایگزین» را بزنید و همان را اصلاح کنید.";

    private static readonly byte[] Pdf = "%PDF-1.4 invented"u8.ToArray();
    private static readonly byte[] OtherPdf = "%PDF-1.4 invented too"u8.ToArray();

    [Theory]
    [InlineData("Input.Category", "1")]
    [InlineData("Input.Kind", "project")]
    [InlineData("Input.Split", "one")]
    [InlineData("Input.Amount", "200")]
    [InlineData("Input.Date", "1405/10/05")]
    [InlineData("Input.Description", "توضیح دیگر")]
    [InlineData("Input.Paid", "true")]
    // Values that would not be saved are other values too.
    [InlineData("Input.Amount", "")]
    [InlineData("Input.Amount", "-100")]
    [InlineData("Input.Date", "امروز")]
    [InlineData("Input.Category", "")]
    public async Task An_expense_sent_again_with_another_value_is_not_applied(string field, string value)
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(NewExpense);
        var fields = ExpenseScreenTests.Fields(amount: "100", description: "توضیح");
        await TestApp.Post(world.Manager, NewExpense, form, new(fields));
        fields[field] = value;
        if (field == "Input.Split")
        {
            fields["Input.Unit"] = await UnitId(world, "1");
        }

        var response = await TestApp.Post(world.Manager, NewExpense, form, fields);

        Assert.Equal($"{Expenses}/1?done=resent", Location(response));
        var expense = Assert.Single(await Stored(world));
        Assert.Equal((100L, "توضیح", false), (expense.Amount, expense.Description, expense.Paid));
    }

    [Fact]
    public async Task Another_unit_is_another_value()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(NewExpense);
        var fields = ExpenseScreenTests.Fields(amount: "100");
        fields["Input.Split"] = "one";
        fields["Input.Unit"] = await UnitId(world, "1");
        await TestApp.Post(world.Manager, NewExpense, form, new(fields));
        fields["Input.Unit"] = await UnitId(world, "2");

        var response = await TestApp.Post(world.Manager, NewExpense, form, fields);

        Assert.Equal($"{Expenses}/1?done=resent", Location(response));
    }

    [Fact]
    public async Task The_page_of_the_saved_expense_says_that_nothing_new_was_applied()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(NewExpense);
        await TestApp.Post(world.Manager, NewExpense, form, ExpenseScreenTests.Fields(amount: "100"));

        var response = await TestApp.Post(world.Manager, NewExpense, form, ExpenseScreenTests.Fields(amount: "200"));
        var page = await world.Page(Location(response));

        Assert.Equal([E1, E2, E3, E3Link], Warning(page));
        Assert.Matches("<div class=\"alert warning resent\" role=\"alert\" tabindex=\"-1\" autofocus", page);
        Assert.Contains($"<strong>{E1}</strong>", page);
        Assert.Contains($"<a href=\"{NewExpense}\">{E3Link}</a>", page);
        Assert.DoesNotContain("alert success", page);
        Assert.Contains("۱۰۰ ریال", page);
    }

    [Theory]
    [InlineData("۱۰۰٬۰۰۰", "۱۴۰۵/۱۰/۰۶", "  توضیح ")]
    [InlineData("100,000", " 1405/10/06 ", "توضیح")]
    public async Task The_same_values_written_otherwise_are_the_same_save(string amount, string date, string description)
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(NewExpense);
        var first = await TestApp.Post(world.Manager, NewExpense, form,
            ExpenseScreenTests.Fields(amount: "100000", description: "توضیح"));

        var again = await TestApp.Post(world.Manager, NewExpense, form,
            ExpenseScreenTests.Fields(amount, date, description));

        Assert.Equal(Location(first), Location(again));
        Assert.Single(await Stored(world));
    }

    [Fact]
    public async Task The_button_pressed_is_not_a_value()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(NewExpense);
        var fields = ExpenseScreenTests.Fields(amount: "100");
        await TestApp.Post(world.Manager, NewExpense, form, new(fields));
        var next = new Dictionary<string, string>(fields) { ["Input.Next"] = "true" };

        var same = await TestApp.Post(world.Manager, NewExpense, form, new(next));
        next["Input.Amount"] = "200";
        var other = await TestApp.Post(world.Manager, NewExpense, form, next);

        Assert.Equal($"{NewExpense}?saved=1", Location(same));
        Assert.Equal($"{Expenses}/1?done=resent", Location(other));
        Assert.Single(await Stored(world));
    }

    [Theory]
    // The same content under another name.
    [InlineData("bill.pdf", "other.pdf", true, true, null)]
    [InlineData("bill.pdf", "bill.pdf", true, false, "resent-file")]
    [InlineData("", "bill.pdf", false, true, "resent-file")]
    // No file is chosen the second time, so none is spoken of.
    [InlineData("bill.pdf", "", true, true, "resent")]
    // Refused files.
    [InlineData("bill.pdf", "bill.txt", true, true, "resent-file")]
    [InlineData("", "bill.jpg", false, true, "resent-file")]
    public async Task The_bill_file_is_compared_by_its_content(
        string first, string second, bool firstIsPdf, bool secondIsSame, string? done)
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(NewExpense);
        var fields = ExpenseScreenTests.Fields(amount: "100");
        var saved = await Send(world.Manager, NewExpense, form, fields, first, firstIsPdf ? Pdf : []);

        var again = await Send(
            world.Manager, NewExpense, form, fields, second, second.Length == 0 ? [] : secondIsSame ? Pdf : OtherPdf);

        Assert.Equal(done is null ? Location(saved) : $"{Expenses}/1?done={done}", Location(again));
        Assert.Single(await Stored(world));
        Assert.Equal(first.Length == 0 ? 0 : 1, Files(world).Length);
    }

    [Fact]
    public async Task An_empty_file_is_a_change()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(NewExpense);
        var fields = ExpenseScreenTests.Fields(amount: "100");
        await Send(world.Manager, NewExpense, form, fields, "", []);

        var again = await Send(world.Manager, NewExpense, form, fields, "bill.pdf", []);

        Assert.Equal($"{Expenses}/1?done=resent-file", Location(again));
    }

    [Fact]
    public async Task Another_file_is_said_not_to_be_saved()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(NewExpense);
        var fields = ExpenseScreenTests.Fields(amount: "100");
        await Send(world.Manager, NewExpense, form, fields, "bill.pdf", Pdf);

        var again = await Send(world.Manager, NewExpense, form, fields, "bill.pdf", OtherPdf);

        Assert.Equal([E1, F, E2, E3, E3Link], Warning(await world.Page(Location(again))));
        Assert.Equal(Pdf, await File.ReadAllBytesAsync(Assert.Single(Files(world))));
    }

    [Theory]
    [InlineData("/new")]
    [InlineData("/1/correct")]
    public async Task A_request_too_large_for_the_server_is_a_change(string page)
    {
        await using var app = new TestApp(kestrel: true);
        var manager = await app.SignedIn(TestApp.Manager);
        await UnitScreenTests.Seed(app, ("1", 1m));
        if (page != "/new")
        {
            await TestApp.Submit(manager, NewExpense, ExpenseScreenTests.Fields(amount: "900"));
        }

        var form = await manager.GetStringAsync(Expenses + page);
        var fields = ExpenseScreenTests.Fields(amount: "100");
        var saved = await Send(manager, Expenses + page, form, fields, "", []);
        var id = page == "/new" ? 1 : 2;
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);

        var again = await Send(manager, Expenses + page, form, fields, "bill.pdf", new byte[31_000_000]);

        Assert.Equal($"{Expenses}/{id}?done=resent-file", Location(again));
        Assert.Empty(Directory.GetFiles(Path.Combine(app.DataFolder, "bills")));
    }

    [Fact]
    public async Task What_is_done_to_the_expense_afterwards_does_not_make_the_same_form_another()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(NewExpense);
        var fields = ExpenseScreenTests.Fields(amount: "100");
        var first = await Send(world.Manager, NewExpense, form, fields, "bill.pdf", Pdf);
        await TestApp.Submit(world.Manager, $"{Expenses}/1", new() { ["Input.Paid"] = "true" });
        var page = await world.Manager.GetStringAsync($"{Expenses}/1");
        var upload = Regex.Matches(page, "<form.*?</form>", RegexOptions.Singleline)
            .Select(match => match.Value).Single(html => html.Contains("multipart/form-data"));
        var replaced = await Send(world.Manager, $"{Expenses}/1", upload, [], "new.pdf", OtherPdf);
        Assert.Equal(HttpStatusCode.Redirect, replaced.StatusCode);

        var paid = await Send(world.Manager, NewExpense, form, fields, "bill.pdf", Pdf);
        await TestApp.Submit(world.Manager, $"{Expenses}/1/cancel", []);
        var cancelled = await Send(world.Manager, NewExpense, form, fields, "bill.pdf", Pdf);

        Assert.Equal(Location(first), Location(paid));
        Assert.Equal(Location(first), Location(cancelled));
        Assert.Single(await Stored(world));
    }

    [Fact]
    public async Task A_correction_sent_again_with_other_values_shows_the_replacement()
    {
        await using var world = await World();
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields(amount: "100"));
        var address = $"{Expenses}/1/correct";
        var form = await world.Manager.GetStringAsync(address);
        var first = await Send(world.Manager, address, form, ExpenseScreenTests.Fields(amount: "200"), "", []);

        var same = await Send(world.Manager, address, form, ExpenseScreenTests.Fields(amount: "200"), "", []);
        var other = await Send(world.Manager, address, form, ExpenseScreenTests.Fields(amount: "300"), "", []);
        var file = await Send(world.Manager, address, form, ExpenseScreenTests.Fields(amount: "200"), "bill.pdf", Pdf);

        Assert.Equal(Location(first), Location(same));
        Assert.Equal($"{Expenses}/2?done=resent", Location(other));
        Assert.Equal($"{Expenses}/2?done=resent-file", Location(file));
        Assert.Equal([C1, E2], Warning(await world.Page(Location(other))));
        Assert.Equal([C1, F, E2], Warning(await world.Page(Location(file))));
        Assert.Equal(2, (await Stored(world)).Count);
        Assert.Empty(Files(world));
    }

    [Fact]
    public async Task An_expense_corrected_since_leads_to_its_replacement()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(NewExpense);
        var fields = ExpenseScreenTests.Fields(amount: "100");
        await Send(world.Manager, NewExpense, form, fields, "", []);
        var address = $"{Expenses}/1/correct";
        var correction = await world.Manager.GetStringAsync(address);
        await Send(world.Manager, address, correction, ExpenseScreenTests.Fields(amount: "200"), "", []);
        await TestApp.Submit(world.Manager, $"{Expenses}/2/correct", ExpenseScreenTests.Fields(amount: "300"));

        var added = await Send(world.Manager, NewExpense, form, ExpenseScreenTests.Fields(amount: "400"), "bill.pdf", Pdf);
        var corrected = await Send(world.Manager, address, correction, ExpenseScreenTests.Fields(amount: "400"), "", []);

        Assert.Equal([E1, ExpenseCorrected, E3, E3Link], Warning(await world.Page(Location(added))));
        Assert.Equal([C1, ExpenseCorrected], Warning(await world.Page(Location(corrected))));
    }

    [Fact]
    public async Task An_expense_cancelled_since_offers_only_a_new_one()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(NewExpense);
        await Send(world.Manager, NewExpense, form, ExpenseScreenTests.Fields(amount: "100"), "", []);
        await TestApp.Submit(world.Manager, $"{Expenses}/1/cancel", []);

        var again = await Send(world.Manager, NewExpense, form, ExpenseScreenTests.Fields(amount: "200"), "bill.pdf", Pdf);

        Assert.Equal([E1, E3, E3Link], Warning(await world.Page(Location(again))));
    }

    [Fact]
    public async Task A_failed_upload_on_that_page_takes_the_focus()
    {
        await using var world = await World();
        await ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields(amount: "100"));
        var address = $"{Expenses}/1?done=resent";
        var page = await world.Manager.GetStringAsync(address);
        var upload = Regex.Matches(page, "<form.*?</form>", RegexOptions.Singleline)
            .Select(match => match.Value).Single(html => html.Contains("multipart/form-data"));

        var html = await TestApp.Read(await Send(world.Manager, address, upload, [], "bill.txt", Pdf));

        Assert.Single(Regex.Matches(html, " autofocus"));
        Assert.Contains("tabindex=\"-1\" autofocus>قبض بارگذاری نشد.</div>", html);
    }

    [Theory]
    [InlineData("Input.Kind", "project")]
    [InlineData("Input.Date", "1405/10/05")]
    [InlineData("Input.Amount", "2000")]
    [InlineData("Input.Amount", "")]
    [InlineData("Input.Amount", "-1000")]
    [InlineData("Input.Date", "امروز")]
    [InlineData("Input.Description", "توضیح دیگر")]
    [InlineData("Input.Unit", "")]
    [InlineData("Input.Payer", "other")]
    public async Task A_payment_sent_again_with_another_value_is_not_applied(string field, string value)
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world);
        var page = await Show(world, Fields(unit));
        var fields = new Dictionary<string, string>(Fields(unit)) { ["Input.Payer"] = Payer(page) };
        await TestApp.Post(world.Manager, New, page, new(fields));
        fields[field] = value;

        var response = await TestApp.Post(world.Manager, New, page, fields);

        Assert.Equal($"{List}/1?done=resent", Location(response));
        var payment = Assert.Single(await PaymentWorld.Stored(world));
        Assert.Equal((1000L, null), (payment.Amount, payment.Description));
    }

    [Fact]
    public async Task The_page_of_the_recorded_payment_says_that_nothing_new_was_applied()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var page = await Show(world, Fields(unit));
        var fields = new Dictionary<string, string>(Fields(unit)) { ["Input.Payer"] = Payer(page) };
        var first = await TestApp.Post(world.Manager, New, page, new(fields));

        var same = await TestApp.Post(world.Manager, New, page,
            new(fields) { ["Input.Amount"] = "۱٬۰۰۰", ["Input.Description"] = "  " });
        var other = await TestApp.Post(world.Manager, New, page,
            new(fields) { ["Input.Amount"] = "2000", ["Input.Next"] = "true" });
        var shown = await world.Page(Location(other));

        Assert.Equal(Location(first), Location(same));
        Assert.Equal([P1, P2, P3, P3Link], Warning(shown));
        Assert.Matches("<div class=\"alert warning resent\" role=\"alert\" tabindex=\"-1\" autofocus", shown);
        Assert.Contains($"<a href=\"{New}\">{P3Link}</a>", shown);
        Assert.DoesNotContain("alert success", shown);
        Assert.Single(await PaymentWorld.Stored(world));
    }

    [Fact]
    public async Task A_payment_correction_sent_again_with_other_values_shows_the_replacement()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await Pay(world, unit);
        var address = $"{List}/1/correct";
        var page = await Show(world, Fields(unit, "2000"), address);
        var fields = new Dictionary<string, string>(Fields(unit, "2000")) { ["Input.Payer"] = Payer(page) };
        var first = await TestApp.Post(world.Manager, address, page, new(fields));

        var same = await TestApp.Post(world.Manager, address, page, new(fields));
        var other = await TestApp.Post(world.Manager, address, page, new(fields) { ["Input.Amount"] = "3000" });

        Assert.Equal(Location(first), Location(same));
        Assert.Equal($"{List}/2?done=resent", Location(other));
        Assert.Equal([C1, P2], Warning(await world.Page(Location(other))));
        Assert.Equal(2, (await PaymentWorld.Stored(world)).Count);
    }

    [Fact]
    public async Task A_payment_corrected_or_cancelled_since_says_so()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var page = await Show(world, Fields(unit));
        var fields = new Dictionary<string, string>(Fields(unit)) { ["Input.Payer"] = Payer(page) };
        var first = await TestApp.Post(world.Manager, New, page, new(fields));
        var other = new Dictionary<string, string>(fields) { ["Input.Amount"] = "5000" };

        await Cancel(world, 1);
        var same = await TestApp.Post(world.Manager, New, page, new(fields));
        var cancelled = await TestApp.Post(world.Manager, New, page, new(other));

        Assert.Equal(Location(first), Location(same));
        Assert.Equal([P1, P3, P3Link], Warning(await world.Page(Location(cancelled))));

        var second = await Show(world, Fields(unit));
        var secondFields = new Dictionary<string, string>(Fields(unit)) { ["Input.Payer"] = Payer(second) };
        await TestApp.Post(world.Manager, New, second, new(secondFields));
        await Save(world, Fields(unit, "3000"), address: $"{List}/2/correct");
        var corrected = await TestApp.Post(world.Manager, New, second,
            new(secondFields) { ["Input.Amount"] = "5000" });

        Assert.Equal([P1, PaymentCorrected, P3, P3Link], Warning(await world.Page(Location(corrected))));
    }

    [Fact]
    public async Task A_name_corrected_afterwards_does_not_make_the_same_payment_form_another()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var page = await Show(world, Fields(unit));
        var fields = new Dictionary<string, string>(Fields(unit)) { ["Input.Payer"] = Payer(page) };
        var first = await TestApp.Post(world.Manager, New, page, new(fields));
        // As a correction of who the owner is leaves it: the period is another person's.
        await world.InDatabase(async database =>
        {
            var other = new Person { Id = "another", Name = "نیما فرضی" };
            database.Users.Add(new() { Id = other.Id, UserName = "09120000013" });
            database.People.Add(other);
            await database.SaveChangesAsync();
            return await database.Holdings.ExecuteUpdateAsync(set => set.SetProperty(h => h.PersonId, other.Id));
        });

        var again = await TestApp.Post(world.Manager, New, page, new(fields));

        Assert.Equal(Location(first), Location(again));
    }

    // The paragraphs of the warning and its link, in order.
    private static string[] Warning(string page) => Regex.Matches(
            Regex.Match(page, "<div class=\"alert warning resent\".*?</div>", RegexOptions.Singleline).Value,
            "<(p|a)\\b[^>]*>(?:<strong>)?([^<]*)")
        .Select(match => match.Groups[2].Value.Trim()).ToArray();

    private static string Location(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var path = TestApp.PathOf(response.Headers.Location);
        return path.StartsWith('/') ? path : "/" + path;
    }

    private static Task<HttpResponseMessage> Send(
        HttpClient client, string address, string form, Dictionary<string, string> fields, string name,
        byte[] content)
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
        file.Headers.TryAddWithoutValidation("Content-Disposition",
            $"form-data; name=\"Input.File\"; filename=\"{name}\"");
        body.Add(file);
        return client.PostAsync(address, body);
    }

    private static async Task<SettingsWorld> World()
    {
        var world = await SettingsWorld.Create();
        await UnitScreenTests.Seed(world.App, ("1", 1m), ("2", 1m));
        return world;
    }

    private static async Task<string> UnitId(SettingsWorld world, string number) => (await world.InDatabase(
        database => database.Units.Where(unit => unit.Number == number).Select(unit => unit.Id).SingleAsync()))
        .ToString();

    private static Task<List<ExpenseEntry>> Stored(SettingsWorld world) => world.InDatabase(database =>
        database.Expenses.AsNoTracking().Include(expense => expense.Shares).OrderBy(expense => expense.Id).ToListAsync());

    private static string[] Files(SettingsWorld world) =>
        Directory.GetFiles(Path.Combine(world.App.DataFolder, "bills"));
}
