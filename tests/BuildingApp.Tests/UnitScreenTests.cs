using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

// The units of the building: docs/design/issue-22/notes.md, "units and people". All data is invented.
public class UnitScreenTests
{
    private const string List = "/manager/units";
    private const string New = "/manager/units/new";
    private const string Summary = "ذخیره نشد. موارد زیر را درست کنید.";
    private const string WeightSummary = "وزن ذخیره نشد.";
    private const string NumberSummary = "شماره ذخیره نشد.";
    private const string NotPositive = "وزن باید بیشتر از صفر باشد.";
    private const string TooPrecise = "حداکثر دو رقم اعشار.";

    [Fact]
    public async Task The_empty_list_has_the_approved_words_and_one_way_to_add()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var html = await Page(client, List);

        Assert.Contains("<h1>واحدها و ساکنان</h1>", html);
        Assert.Contains("هنوز واحدی تعریف نشده", html);
        Assert.Contains("واحد اول را با شماره، وزن و مالک اضافه کنید.", html);
        Assert.Single(Regex.Matches(html, ">افزودن واحد</a>"));
        Assert.Contains($"href=\"{New}\"", html);
    }

    [Fact]
    public async Task The_new_unit_form_is_the_approved_one_with_weight_one()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var html = await Page(client, New);

        Assert.Contains("<h1>واحد تازه</h1>", html);
        Assert.Contains($"<a href=\"{List}\">→ بازگشت</a>", html);
        Assert.Contains(">شماره واحد</label>", html);
        Assert.Contains(">وزن سهم</label>", html);
        Assert.Equal("۱", ValueOf(html, "Input.Weight"));
        Assert.Contains("عدد مثبت، تا دو رقم اعشار", html);
        Assert.Contains(">ذخیره واحد</button>", html);
        Assert.DoesNotContain("aria-invalid", html);
    }

    [Fact]
    public async Task An_added_unit_has_weight_one_and_is_listed()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var response = await Add(client, "۳", "۱");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var unit = Assert.Single(await Units(app));
        Assert.Equal(("3", 1m), (unit.Number, unit.Weight));
        var html = await Page(client, TestApp.PathOf(response.Headers.Location));
        Assert.Contains("✓ واحد ذخیره شد.", html);
        Assert.Contains("واحد ۳", html);
        Assert.Contains("وزن ۱", html);
        Assert.Contains($"ویرایش {ForwardArrowTests.Arrow}", html);
        Assert.Contains($"href=\"/manager/units/{unit.Id}\"", html);
        Assert.Contains(">افزودن واحد</a>", html);
        Assert.DoesNotContain("هنوز واحدی تعریف نشده", html);
    }

    [Fact]
    public async Task The_list_shows_every_unit_with_its_weight_in_unit_order()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Seed(app, ("مغازه", 2m), ("10", 0.25m), ("2", 1.5m));

        var html = await Page(client, List);

        var places = new[] { "واحد ۲<", "وزن ۱٫۵<", "واحد ۱۰<", "وزن ۰٫۲۵<", "واحد مغازه<", "وزن ۲<" }
            .Select(text => html.IndexOf(text, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, places);
        Assert.Equal(places.Order(), places);
    }

    [Theory]
    [InlineData("", "۱", "شماره واحد را وارد کنید.")]
    [InlineData("123456789012345678901", "۱", "شماره واحد حداکثر ۲۰ نویسه است.")]
    [InlineData("۳", "۱", "واحد ۳ قبلاً ثبت شده است.")]
    [InlineData("٠٣", "۱", "واحد ۳ قبلاً ثبت شده است.")]
    [InlineData("۴", "", "وزن را وارد کنید.")]
    [InlineData("۴", "یک", "وزن را با رقم بنویسید.")]
    [InlineData("۴", "۰", NotPositive)]
    [InlineData("۴", "-۲", NotPositive)]
    [InlineData("۴", "۱٫۲۵۵", TooPrecise)]
    [InlineData("۴", "10000", "وزن حداکثر ۹٬۹۹۹٫۹۹ است.")]
    public async Task A_wrong_new_unit_is_not_saved_and_the_typed_text_stays(string number, string weight, string message)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Seed(app, ("3", 1m));

        var response = await Add(client, number, weight);

        var html = await TestApp.Read(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(Summary, html);
        Assert.Contains(message, html);
        Assert.Contains("aria-invalid=\"true\"", html);
        Assert.Equal(number, ValueOf(html, "Input.Number"));
        Assert.Equal(weight, ValueOf(html, "Input.Weight"));
        Assert.Single(await Units(app));
    }

    [Theory]
    [InlineData("3", "\u200B۳")]
    [InlineData("12", "\uFF11\uFF12")]
    [InlineData("انبار", "انب\u0640ار")]
    [InlineData("نیم\u200Cطبقه", "نیمطبقه")]
    [InlineData("نیمطبقه", "نیم\u200Cطبقه")]
    public async Task A_lookalike_number_is_a_second_unit_and_is_refused(string first, string second)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Add(client, first, "1");

        var added = await Add(client, second, "1");

        Assert.Contains("قبلاً ثبت شده است.", await TestApp.Read(added));
        Assert.Equal(first, Assert.Single(await Units(app)).Number);
        await Seed(app, ("9", 1m));
        var other = (await Units(app)).Single(unit => unit.Number == "9").Id;
        Assert.Contains("قبلاً ثبت شده است.", await TestApp.Read(await Rename(client, other, second)));
        Assert.Equal("9", (await Units(app)).Single(unit => unit.Id == other).Number);
    }

    [Fact]
    public async Task A_half_space_inside_a_word_is_shown_and_can_be_taken_out_again()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Add(client, "نیم\u200Cطبقه", "1");

        Assert.Contains("واحد نیم\u200Cطبقه", await Page(client, List));
        var id = (await Units(app))[0].Id;
        Assert.Equal(HttpStatusCode.Redirect, (await Rename(client, id, "نیمطبقه")).StatusCode);
        Assert.Equal("نیمطبقه", (await Units(app))[0].Number);
    }

    [Theory]
    [InlineData(New)]
    [InlineData("/manager/units/1")]
    public async Task The_pages_below_the_list_have_no_bottom_navigation(string address)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Seed(app, ("3", 1m));

        Assert.DoesNotContain("<nav", await Page(client, address));
        Assert.Contains("<nav", await Page(client, List));
    }

    [Fact]
    public async Task A_list_that_cannot_be_read_says_so_and_offers_to_try_again()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await BreakUnits(app);

        var html = await Page(client, List);

        Assert.Contains("<h1>واحدها و ساکنان</h1>", html);
        Assert.Contains("فهرست واحدها دریافت نشد. دوباره تلاش کنید.", html);
        Assert.Matches($"<a class=\"button primary\" href=\"{List}\">تلاش دوباره</a>", html);
        Assert.Contains("<nav", html);
        Assert.DoesNotContain("افزودن واحد", html);
        Assert.DoesNotContain("هنوز واحدی تعریف نشده", html);
    }

    [Fact]
    public async Task A_unit_that_cannot_be_read_says_so_and_offers_to_try_again()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await BreakUnits(app);

        var html = await Page(client, $"{List}/1");

        Assert.Contains("<h1>واحد</h1>", html);
        Assert.Contains($"<a href=\"{List}\">→ بازگشت</a>", html);
        Assert.Contains("اطلاعات واحد دریافت نشد. دوباره تلاش کنید.", html);
        Assert.Contains($"<a class=\"button primary\" href=\"{List}/1\">تلاش دوباره</a>", html);
        Assert.DoesNotContain("<form", html);
        Assert.DoesNotContain("<nav", html);
    }

    // A real failure of the database: the table is not where it is looked for.
    private static async Task BreakUnits(TestApp app)
    {
        using var scope = app.Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database
            .ExecuteSqlRawAsync("ALTER TABLE Units RENAME TO Elsewhere");
    }

    [Theory]
    [InlineData("\u3164")]
    [InlineData("\u115F")]
    [InlineData("\u2800")]
    [InlineData("\U000E0100")]
    [InlineData("\u180B")]
    [InlineData("\u17B4")]
    [InlineData("\u0001")]
    [InlineData("\u064E")]
    public async Task A_number_with_another_character_is_not_saved(string character)
    {
        const string message = "فقط حرف، رقم، فاصله و نشانه‌های - / . ( ) پذیرفته می‌شود.";
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Seed(app, ("3", 1m));

        var added = await TestApp.Read(await Add(client, "3" + character, "1"));
        var renamed = await TestApp.Read(await Rename(client, (await Units(app))[0].Id, "4" + character));

        Assert.Contains(message, added);
        Assert.Contains(message, renamed);
        Assert.Equal("3", Assert.Single(await Units(app)).Number);
    }

    // Without an isolate, a right-to-left page shows the parts of such a name in another order.
    [Theory]
    [InlineData("1-2", "\u2066۱-۲\u2069")]
    [InlineData("1 2", "\u2066۱ ۲\u2069")]
    [InlineData("B-1", "\u2066B-۱\u2069")]
    [InlineData("(الف)", "\u2067(الف)\u2069")]
    [InlineData("ب-1", "\u2067ب-۱\u2069")]
    public async Task A_name_of_several_parts_is_isolated_and_read_in_its_own_direction(string number, string shown)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Seed(app, (number, 1m));
        var id = (await Units(app))[0].Id;

        Assert.Contains($"واحد {shown}<", await Page(client, List));
        var detail = await Page(client, $"{List}/{id}");
        Assert.Contains($"<h1>واحد {shown}</h1>", detail);
        Assert.Matches("<input[^>]*name=\"Rename.Number\"[^>]*dir=\"auto\"", detail);
        Assert.Matches("<input[^>]*name=\"Input.Number\"[^>]*dir=\"auto\"", await Page(client, New));
    }

    [Fact]
    public async Task The_database_itself_refuses_a_second_unit_with_the_same_number()
    {
        await using var app = new TestApp();
        await Seed(app, ("A1", 1m));

        await Assert.ThrowsAsync<DbUpdateException>(() => Seed(app, ("a1", 1m)));
    }

    [Theory]
    [InlineData("۰٫۱", 10)]
    [InlineData("۲٫۳۵", 235)]
    [InlineData("١.1", 110)]
    [InlineData("9999.99", 999999)]
    public async Task A_weight_is_stored_without_floating_point(string typed, long hundredths)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Seed(app, ("3", 1m));
        var id = (await Units(app))[0].Id;

        var response = await ChangeWeight(client, id, typed);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await using var database = new SqliteConnection(
            $"Data Source={Path.Combine(app.DataFolder, "building.db")};Pooling=False");
        await database.OpenAsync();
        var command = database.CreateCommand();
        command.CommandText = "SELECT typeof(Weight), Weight FROM Units";
        await using var row = await command.ExecuteReaderAsync();
        Assert.True(await row.ReadAsync());
        Assert.Equal(("integer", hundredths), (row.GetString(0), row.GetInt64(1)));
        Assert.Equal(hundredths / 100m, (await Units(app))[0].Weight);
        Assert.Contains("✓ وزن ذخیره شد.", await Page(client, TestApp.PathOf(response.Headers.Location)));
    }

    [Fact]
    public async Task The_unit_page_shows_the_stored_number_and_weight()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Seed(app, ("3", 1.5m));
        var id = (await Units(app))[0].Id;

        var html = await Page(client, $"{List}/{id}");

        Assert.Contains("<h1>واحد ۳</h1>", html);
        Assert.Contains($"<a href=\"{List}\">→ بازگشت</a>", html);
        Assert.Contains(">وزن سهم</label>", html);
        Assert.Equal("۱٫۵", ValueOf(html, "Input.Weight"));
        Assert.Contains("تغییر وزن، ماه‌های گذشته را عوض نمی‌کند.", html);
        Assert.Contains(">ذخیره وزن</button>", html);
        Assert.Contains(">شماره واحد</label>", html);
        Assert.Equal("۳", ValueOf(html, "Rename.Number"));
        Assert.Contains(">ذخیره شماره</button>", html);
        Assert.DoesNotContain("aria-invalid", html);
        Assert.DoesNotContain("حذف", html);
    }

    [Theory]
    [InlineData("", "وزن را وارد کنید.")]
    [InlineData("۰", NotPositive)]
    [InlineData("۱٫۲۵۵", TooPrecise)]
    public async Task A_wrong_weight_changes_nothing(string weight, string message)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Seed(app, ("3", 1.5m));
        var id = (await Units(app))[0].Id;

        var response = await ChangeWeight(client, id, weight);

        var html = await TestApp.Read(response);
        Assert.Contains(WeightSummary, html);
        Assert.Contains(message, html);
        Assert.DoesNotContain(NumberSummary, html);
        Assert.Equal(weight, ValueOf(html, "Input.Weight"));
        Assert.Equal("۳", ValueOf(html, "Rename.Number"));
        Assert.Equal(1.5m, (await Units(app))[0].Weight);
    }

    [Theory]
    [InlineData("۳۰", "30")]
    [InlineData("مغازه", "مغازه")]
    [InlineData("۳", "3")] // Saving its own number again is not a second unit.
    public async Task A_unit_can_be_renumbered_and_keeps_its_identity_and_weight(string typed, string stored)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Seed(app, ("3", 1.5m));
        var id = (await Units(app))[0].Id;

        var response = await Rename(client, id, typed);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var unit = Assert.Single(await Units(app));
        Assert.Equal((id, stored, 1.5m), (unit.Id, unit.Number, unit.Weight));
        Assert.Contains("✓ شماره ذخیره شد.", await Page(client, TestApp.PathOf(response.Headers.Location)));
    }

    [Theory]
    [InlineData("", "شماره واحد را وارد کنید.")]
    [InlineData("۴", "واحد ۴ قبلاً ثبت شده است.")]
    public async Task A_wrong_number_changes_nothing(string number, string message)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Seed(app, ("3", 1.5m), ("4", 1m));
        var id = (await Units(app)).Single(unit => unit.Number == "3").Id;

        var response = await Rename(client, id, number);

        var html = await TestApp.Read(response);
        Assert.Contains(NumberSummary, html);
        Assert.Contains(message, html);
        Assert.DoesNotContain(WeightSummary, html);
        Assert.Contains("<h1>واحد ۳</h1>", html);
        Assert.Equal(number, ValueOf(html, "Rename.Number"));
        Assert.Equal("۱٫۵", ValueOf(html, "Input.Weight"));
        Assert.Equal(["3", "4"], (await Units(app)).Select(unit => unit.Number).Order());
    }

    [Fact]
    public async Task An_unknown_unit_is_not_found()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var response = await client.GetAsync($"{List}/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("صفحه پیدا نشد", await TestApp.Read(response));
    }

    [Theory]
    [InlineData(TestApp.Resident, HttpStatusCode.Forbidden)]
    [InlineData("", HttpStatusCode.Redirect)]
    public async Task Only_the_manager_can_submit_the_forms(string visitor, HttpStatusCode expected)
    {
        await using var app = new TestApp();
        var client = visitor == "" ? app.Client() : await app.SignedIn(visitor);
        await Seed(app, ("3", 1m));
        var id = (await Units(app))[0].Id;
        // A valid token of the visitor's own, so that only the access rule stands in the way.
        var source = await client.GetStringAsync(visitor == "" ? "/sign-in" : "/account/password");

        foreach (var (address, form, fields) in new[]
        {
            (New, "new-unit", new Dictionary<string, string> { ["Input.Number"] = "4", ["Input.Weight"] = "1" }),
            ($"{List}/{id}", "unit-weight", new Dictionary<string, string> { ["Input.Weight"] = "2" }),
            ($"{List}/{id}", "unit-number", new Dictionary<string, string> { ["Rename.Number"] = "4" }),
        })
        {
            var token = Regex.Match(source, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
            fields["__RequestVerificationToken"] = token;
            fields["_handler"] = form;

            var response = await client.PostAsync(address, new FormUrlEncodedContent(fields));

            Assert.Equal(expected, response.StatusCode);
        }

        var unit = Assert.Single(await Units(app));
        Assert.Equal(("3", 1m), (unit.Number, unit.Weight));
    }

    [Theory]
    [InlineData(New)]
    [InlineData("/manager/units/1")]
    public async Task A_post_without_the_antiforgery_token_changes_nothing(string address)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Seed(app, ("3", 1m));

        var response = await client.PostAsync(address, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = address == New ? "new-unit" : "unit-weight",
            ["Input.Number"] = "4",
            ["Input.Weight"] = "2",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var unit = Assert.Single(await Units(app));
        Assert.Equal(("3", 1m), (unit.Number, unit.Weight));
    }

    private static int owners;

    // A new invented owner each time, so that no number is used twice.
    private static Task<HttpResponseMessage> Add(HttpClient client, string number, string weight) =>
        TestApp.Submit(client, New, new()
        {
            ["Input.Number"] = number,
            ["Input.Weight"] = weight,
            ["Input.Name"] = "مالک نمونه",
            ["Input.Phone"] = $"0913{Interlocked.Increment(ref owners):0000000}",
            ["Input.Password"] = TestApp.Password,
        });

    private static Task<HttpResponseMessage> ChangeWeight(HttpClient client, int id, string weight) =>
        SubmitForm(client, $"{List}/{id}", "unit-weight", "Input.Weight", weight);

    private static Task<HttpResponseMessage> Rename(HttpClient client, int id, string number) =>
        SubmitForm(client, $"{List}/{id}", "unit-number", "Rename.Number", number);

    // The unit page has two forms; the hidden fields of one of them are posted.
    private static async Task<HttpResponseMessage> SubmitForm(
        HttpClient client, string address, string name, string field, string value)
    {
        var page = await client.GetStringAsync(address);
        var form = Regex.Matches(page, "<form.*?</form>", RegexOptions.Singleline)
            .Select(match => match.Value)
            .Single(html => html.Contains($"name=\"{field}\""));
        Assert.Contains($"value=\"{name}\"", form);
        return await TestApp.Post(client, address, form, new() { [field] = value });
    }

    private static async Task<string> Page(HttpClient client, string address)
    {
        var response = await client.GetAsync(address);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestApp.Read(response);
    }

    private static string ValueOf(string html, string name)
    {
        var input = Regex.Match(html, $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*>").Value;
        Assert.NotEqual("", input);
        return Regex.Match(input, " value=\"([^\"]*)\"").Groups[1].Value;
    }

    internal static async Task Seed(TestApp app, params (string Number, decimal Weight)[] units)
    {
        using var scope = app.Factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        foreach (var (number, weight) in units)
        {
            database.Units.Add(new Unit { Number = number, Weight = weight });
            await database.SaveChangesAsync();
        }
    }

    private static async Task<List<Unit>> Units(TestApp app)
    {
        using var scope = app.Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Units.ToListAsync();
    }
}
