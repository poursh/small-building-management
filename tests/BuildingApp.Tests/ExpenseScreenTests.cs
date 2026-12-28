using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Tests;

// Adding and reading expenses: docs/design/issue-12/notes.md. All names, numbers and amounts are
// invented. The clock of these tests stands at 1405/10/06.
public class ExpenseScreenTests
{
    private const string List = "/manager/expenses";
    private const string New = "/manager/expenses/new";
    private const string Water = "2";
    private const string Today = "۱۴۰۵/۱۰/۰۶";
    private const string Summary = "ذخیره نشد. موارد زیر را درست کنید.";
    private const string Saved = "✓ هزینه ذخیره شد.";

    private static readonly DateOnly Start = SettingsWorld.Start;

    [Fact]
    public async Task The_form_is_the_approved_one()
    {
        await using var world = await World();

        var html = await world.Page(New);

        foreach (var part in new[]
        {
            "<h1>هزینه تازه</h1>", $"<a href=\"{List}\">→ بازگشت</a>", ">دسته</label>", "انتخاب کنید",
            "<legend>حساب</legend>", ">ماهانه</span>", ">عمرانی</span>", "<legend>تقسیم</legend>",
            ">همه واحدها</span>", ">فقط یک واحد</span>", ">واحد</label>", ">مبلغ (ریال)</label>",
            ">تاریخ</label>", "سال/ماه/روز", $"value=\"{Today}\"", ">توضیح (اختیاری)</label>", "maxlength=\"200\"",
            ">پرداخت شده است</span>", ">ذخیره</button>", ">ذخیره و ثبت بعدی</button>",
        })
        {
            Assert.Contains(part, html);
        }

        Assert.Matches("value=\"monthly\" checked", html);
        Assert.Matches("value=\"all\" checked", html);
        Assert.DoesNotMatch("name=\"Input.Paid\"[^>]*checked", html);
        Assert.Matches("<select id=\"category\"[^>]*autofocus", html);
        Assert.DoesNotContain("<nav", html);
        Assert.DoesNotContain("type=\"file\"", html);
        Assert.DoesNotContain("aria-invalid", html);
    }

    // After a link is followed with scripts on, the router moves the focus. It must take the field
    // with autofocus where a page has one, and must not take that field out of the Tab order.
    [Fact]
    public async Task The_router_leaves_the_focus_to_a_field_that_asks_for_it()
    {
        await using var world = await World();

        var html = await world.Page(New);

        Assert.Contains(
            "<blazor-focus-on-navigate selector=\"[autofocus], body:not(:has([autofocus])) h1\">", html);
        Assert.Matches("<select id=\"category\"[^>]*tabindex=\"0\"", html);
    }

    [Fact]
    public async Task With_no_units_there_is_no_form()
    {
        await using var world = await SettingsWorld.Create();

        var html = await world.Page(New);

        Assert.Contains("هنوز واحدی ثبت نشده است", html);
        Assert.Contains("برای ثبت هزینه، اول واحدها را ثبت کنید.", html);
        Assert.Contains("href=\"/manager/units\">رفتن به واحدها</a>", html);
        Assert.DoesNotContain("<form", html);
    }

    [Fact]
    public async Task A_shared_expense_stores_one_share_for_every_unit_with_the_leftover_in_unit_order()
    {
        await using var world = await SettingsWorld.Create();
        // Added last first, so that unit order differs from the order of the ids.
        await UnitScreenTests.Seed(world.App, ("10", 1m), ("2", 1m), ("1", 1m));

        var response = await Save(world, Fields(amount: "۱۰۰", date: "1405/10/02", description: "  قبض آبان  "));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"{List}?month=1405-10&saved=true", TestApp.PathOf(response.Headers.Location));
        var expense = Assert.Single(await Expenses(world));
        Assert.Equal((2, AccountKind.Monthly, Day(10, 2), false, "قبض آبان"),
            (expense.CategoryId, expense.Kind, expense.Date, expense.Paid, expense.Description));
        Assert.Equal([("1", 1m, 34L), ("2", 1m, 33L), ("10", 1m, 33L)], await Shares(world, expense.Id));
    }

    [Fact]
    public async Task A_later_change_of_weight_leaves_the_shares()
    {
        await using var world = await World();
        await Save(world, Fields(amount: "100"));
        var unit = await UnitId(world, "1");

        var address = $"/manager/units/{unit}";
        var weightForm = Regex.Match(await world.Manager.GetStringAsync(address), "<form.*?</form>",
            RegexOptions.Singleline).Value;
        await TestApp.Post(world.Manager, address, weightForm, new() { ["Input.Weight"] = "3" });

        Assert.Equal(3m, await world.InDatabase(database => database.Units.Where(u => u.Id == unit)
            .Select(u => u.Weight).SingleAsync()));
        var expense = Assert.Single(await Expenses(world));
        Assert.Equal([("1", 1m, 50L), ("2", 1m, 50L)], await Shares(world, expense.Id));
        Assert.Contains("۵۰ ریال", await world.Page($"{List}/{expense.Id}"));
    }

    [Fact]
    public async Task An_expense_of_one_unit_charges_that_unit_only()
    {
        await using var world = await World();
        var fields = Fields(amount: "1,000", kind: "project", paid: true);
        fields["Input.Split"] = "one";
        fields["Input.Unit"] = (await UnitId(world, "2")).ToString();

        await Save(world, fields);

        var expense = Assert.Single(await Expenses(world));
        Assert.Equal((AccountKind.Project, true, (string?)null), (expense.Kind, expense.Paid, expense.Description));
        Assert.Equal([("2", (decimal?)null, 1000L)], await Shares(world, expense.Id));
        var detail = await world.Page($"{List}/{expense.Id}");
        Assert.Contains("فقط واحد ۲", detail);
        Assert.DoesNotContain("واحد ۱<", detail);
    }

    [Theory]
    [InlineData("Input.Category", "", "دسته را انتخاب کنید.")]
    [InlineData("Input.Category", "999", "دسته را انتخاب کنید.")]
    [InlineData("Input.Amount", "", "مبلغ را به ریال و بدون اعشار وارد کنید.")]
    [InlineData("Input.Amount", "12.5", "مبلغ را به ریال و بدون اعشار وارد کنید.")]
    [InlineData("Input.Amount", "abc", "مبلغ را به ریال و بدون اعشار وارد کنید.")]
    [InlineData("Input.Amount", "0", "مبلغ باید بیشتر از صفر باشد.")]
    [InlineData("Input.Amount", "-5", "مبلغ باید بیشتر از صفر باشد.")]
    [InlineData("Input.Amount", "۰", "مبلغ باید بیشتر از صفر باشد.")]
    [InlineData("Input.Date", "", "تاریخ را به شکل ۱۴۰۵/۱۰/۰۶ بنویسید.")]
    [InlineData("Input.Date", "1405/13/01", "تاریخ را به شکل ۱۴۰۵/۱۰/۰۶ بنویسید.")]
    [InlineData("Input.Date", "1405/08/30", "تاریخ پیش از ۱ آذر ۱۴۰۵ پذیرفته نمی‌شود.")]
    [InlineData("Input.Date", "1405/10/07", "تاریخ آینده پذیرفته نمی‌شود.")]
    public async Task A_wrong_field_saves_nothing_and_keeps_what_was_typed(string field, string typed, string message)
    {
        await using var world = await World();
        var fields = Fields(amount: "100", date: "1405/10/02", description: "توضیح نمونه", kind: "project");
        fields[field] = typed;

        var response = await Save(world, fields);

        var html = await TestApp.Read(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"tabindex=\"-1\" autofocus>{Summary}</div>", html);
        Assert.Contains($">{message}</p>", html);
        Assert.Single(Regex.Matches(html, "class=\"field-error\""));
        Assert.Single(Regex.Matches(html, "aria-invalid=\"true\""));
        Assert.Contains("value=\"توضیح نمونه\"", html);
        Assert.Matches("value=\"project\" checked", html);
        if (field != "Input.Category")
        {
            Assert.Matches($"<option value=\"{Water}\" selected", html);
        }

        Assert.Empty(await Expenses(world));
        Assert.Equal(0, await world.InDatabase(database => database.ExpenseShares.CountAsync()));
    }

    [Fact]
    public async Task One_unit_needs_a_unit()
    {
        await using var world = await World();
        var fields = Fields(amount: "100");
        fields["Input.Split"] = "one";

        var html = await TestApp.Read(await Save(world, fields));

        Assert.Contains(">واحد را انتخاب کنید.</p>", html);
        Assert.Empty(await Expenses(world));
    }

    [Fact]
    public async Task The_first_day_of_the_records_is_accepted()
    {
        await using var world = await World();

        await Save(world, Fields(amount: "100", date: "1405/09/01"));

        Assert.Equal(Start, Assert.Single(await Expenses(world)).Date);
    }

    [Fact]
    public async Task A_form_sent_twice_stores_one_expense_and_shows_the_same_result()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(New);

        var first = await TestApp.Post(world.Manager, New, form, Fields(amount: "100"));
        var second = await TestApp.Post(world.Manager, New, form, Fields(amount: "100"));
        // Back and resend with other values.
        var third = await TestApp.Post(world.Manager, New, form, Fields(amount: ""));

        Assert.Single(await Expenses(world));
        foreach (var response in new[] { second, third })
        {
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(TestApp.PathOf(first.Headers.Location), TestApp.PathOf(response.Headers.Location));
        }
    }

    [Fact]
    public async Task The_same_values_on_two_fresh_forms_are_two_expenses()
    {
        await using var world = await World();

        await Save(world, Fields(amount: "100"));
        await Save(world, Fields(amount: "100"));

        Assert.Equal(2, (await Expenses(world)).Count);
    }

    [Fact]
    public async Task Save_and_next_keeps_only_the_date()
    {
        await using var world = await World();
        var fields = Fields(amount: "5000000", date: "1405/10/02", description: "توضیح نمونه", kind: "project",
            paid: true);
        fields["Input.Next"] = "true";
        var form = await world.Manager.GetStringAsync(New);

        var response = await TestApp.Post(world.Manager, New, form, new(fields));
        var again = await TestApp.Post(world.Manager, New, form, new(fields));

        var address = TestApp.PathOf(response.Headers.Location);
        Assert.StartsWith($"{New}?saved=", address);
        Assert.Equal(address, TestApp.PathOf(again.Headers.Location));
        Assert.Single(await Expenses(world));
        var html = await world.Page(address);
        Assert.Contains("role=\"status\"", html);
        Assert.Contains("✓ هزینه ذخیره شد: <bdi>آب</bdi>، ۵٬۰۰۰٬۰۰۰ ریال.", html);
        Assert.Contains("هزینه بعدی را وارد کنید.", html);
        Assert.Contains("value=\"۱۴۰۵/۱۰/۰۲\"", html);
        Assert.Matches("value=\"monthly\" checked", html);
        Assert.DoesNotContain("توضیح نمونه", html);
        Assert.DoesNotMatch("<option value=\"[0-9]+\" selected", html);
        Assert.DoesNotMatch("name=\"Input.Paid\"[^>]*checked", html);
        Assert.Matches("<select id=\"category\"[^>]*autofocus", html);

        var refused = await TestApp.Read(await TestApp.Submit(world.Manager, address, Fields(amount: "")));
        Assert.DoesNotContain("✓", refused);
    }

    [Fact]
    public async Task The_form_says_that_a_unit_has_no_owner()
    {
        await using var world = await World();
        await UnitScreenTests.Seed(world.App, ("5", 1m));
        var unit = await UnitId(world, "5");
        const string text = "مالک واحد ۵ ثبت نشده است. سهم ذخیره می‌شود و با ثبت مالک به نام او می‌رود.";

        var fresh = await world.Page(New);
        var fields = Fields(amount: "");
        fields["Input.Split"] = "one";
        fields["Input.Unit"] = unit.ToString();
        var refused = await TestApp.Read(await Save(world, fields));

        Assert.Matches($"data-note=\"{unit}\" hidden[^>]*>{text}", fresh);
        Assert.Matches($"data-note=\"{unit}\">{text}", refused);
        // Units 1 and 2 have no owner either.
        Assert.Equal(3, Regex.Matches(fresh, "data-note=").Count);
        Assert.Contains("data-notes", fresh);
    }

    [Fact]
    public async Task The_list_shows_one_month_at_a_time_newest_first()
    {
        await using var world = await World();
        await Save(world, Fields(amount: "100", date: "1405/09/12", category: "1"));
        await Save(world, Fields(amount: "200", date: "1405/10/02", category: "3"));
        await Save(world, Fields(amount: "1000", date: "1405/10/04", description: "قبض نمونه", paid: true));
        var one = Fields(amount: "400", date: "1405/10/02", category: "4", kind: "project");
        one["Input.Split"] = "one";
        one["Input.Unit"] = (await UnitId(world, "2")).ToString();
        await Save(world, one);

        var html = await world.Page(List);

        Assert.Contains("<h1>هزینه‌ها</h1>", html);
        Assert.Contains(">حساب</a>", html);
        Assert.Matches("href=\"/manager/expenses\" aria-current=\"page\"", html);
        Assert.Contains($"href=\"{New}\">ثبت هزینه تازه</a>", html);
        Assert.Contains(">ماه</label>", html);
        Assert.Contains(">نمایش این ماه</button>", html);
        Assert.Contains("<h2 class=\"section\">هزینه‌های دی ۱۴۰۵</h2>", html);
        Assert.Matches("<option value=\"1405-10\" selected[^>]*>دی ۱۴۰۵</option>\\s*<option value=\"1405-09\"[^>]*>آذر ۱۴۰۵", html);
        Assert.Equal(["آب", "تلفن", "گاز"], Rows(html));
        Assert.Contains("۱۴۰۵/۱۰/۰۴ · ماهانه · همه واحدها", html);
        Assert.Contains("۱۴۰۵/۱۰/۰۲ · عمرانی · واحد ۲", html);
        Assert.Contains("قبض نمونه", html);
        Assert.Contains("۱٬۰۰۰ ریال", html);
        Assert.Contains("پرداخت‌شده", html);
        Assert.Contains("پرداخت‌نشده", html);
        Assert.Contains($"class=\"list-row\" href=\"{List}/3\"", html);
        Assert.DoesNotContain("✓", html);

        var earlier = await world.Page($"{List}?month=1405-09");
        Assert.Contains("هزینه‌های آذر ۱۴۰۵", earlier);
        Assert.Equal(["برق مشاعات"], Rows(earlier));
        Assert.Contains($"<a href=\"{List}?month=1405-09\">→ بازگشت</a>", await world.Page($"{List}/1"));
    }

    [Fact]
    public async Task A_saved_expense_of_an_earlier_month_is_shown_after_the_save()
    {
        await using var world = await World();

        var response = await Save(world, Fields(amount: "100", date: "1405/09/12"));

        var html = await world.Page(TestApp.PathOf(response.Headers.Location));
        Assert.Contains($"<div class=\"alert success\" role=\"status\">{Saved}</div>", html);
        Assert.Contains("هزینه‌های آذر ۱۴۰۵", html);
        Assert.Equal(["آب"], Rows(html));
    }

    [Theory]
    [InlineData("")]
    [InlineData("?month=nonsense")]
    [InlineData("?month=1405-13")]
    public async Task An_empty_month_says_so(string query)
    {
        await using var world = await World();

        var html = await world.Page(List + query);

        Assert.Contains("هزینه‌ای در این ماه ثبت نشده", html);
        Assert.Contains("با دکمه «ثبت هزینه تازه» اولین هزینه ماه را وارد کنید.", html);
        Assert.Contains("هزینه‌های دی ۱۴۰۵", html);
    }

    [Theory]
    [InlineData(List, "هزینه‌ها دریافت نشد. دوباره تلاش کنید.")]
    [InlineData(List + "/1", "هزینه دریافت نشد. دوباره تلاش کنید.")]
    public async Task A_page_that_cannot_be_read_says_so(string address, string message)
    {
        await using var world = await World();
        await world.InDatabase(database => database.Database.ExecuteSqlRawAsync("DROP TABLE ExpenseShares"));

        var html = await world.Page(address);

        Assert.Contains($"<div class=\"alert error\" role=\"alert\">{message}</div>", html);
        Assert.Contains($"href=\"{address}\">تلاش دوباره</a>", html);
    }

    [Fact]
    public async Task An_unknown_expense_is_not_found()
    {
        await using var world = await World();

        Assert.Equal(HttpStatusCode.NotFound, (await world.Manager.GetAsync($"{List}/99")).StatusCode);
    }

    [Fact]
    public async Task The_detail_names_who_each_share_is_charged_to_on_the_expense_date()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await UnitScreenTests.Seed(world.App, ("5", 1m));
        await world.Change($"/manager/units/{unit}/tenant", "1405/10/02",
            SettingsWorld.TenantName, SettingsWorld.Tenant);
        await Save(world, Fields(amount: "1001", date: "1405/10/01", description: "توضیح نمونه"));
        await Save(world, Fields(amount: "1000", date: "1405/10/02", paid: true));
        await Save(world, Fields(amount: "1000", date: "1405/10/02", kind: "project"));

        var before = await world.Page($"{List}/1");
        var monthly = await world.Page($"{List}/2");
        var project = await world.Page($"{List}/3");

        foreach (var part in new[]
        {
            "<h1>جزئیات هزینه</h1>", "<bdi>آب</bdi></h2>", "<dt>مبلغ</dt>", "۱٬۰۰۱ ریال", "<dt>تاریخ</dt>",
            "۱۴۰۵/۱۰/۰۱", "<dt>حساب</dt>", "ماهانه", "<dt>تقسیم</dt>", "همه واحدها", "<dt>وضعیت</dt>",
            "پرداخت‌نشده", "<dt>توضیح</dt>", "توضیح نمونه", "سهم واحدها</h2>",
        })
        {
            Assert.Contains(part, before);
        }

        Assert.DoesNotContain("<button", before);
        Assert.DoesNotContain("<nav", before);
        Assert.Equal(
            [("واحد ۳", $"{SettingsWorld.OwnerName} (مالک)", "۵۰۱ ریال"), ("واحد ۵", "مالک ثبت نشده", "۵۰۰ ریال")],
            ShareRows(before));
        Assert.Contains("class=\"detail warning\">مالک ثبت نشده", before);
        // Charged whether paid or not: the paid expense has its shares like the others.
        Assert.Equal($"{SettingsWorld.TenantName} (مستأجر)", ShareRows(monthly)[0].Holder);
        Assert.Equal($"{SettingsWorld.OwnerName} (مالک)", ShareRows(project)[0].Holder);
        Assert.DoesNotContain("<dt>توضیح</dt>", monthly);
    }

    [Fact]
    public async Task The_share_of_a_unit_without_owner_goes_to_the_owner_once_recorded()
    {
        await using var world = await SettingsWorld.Create();
        await UnitScreenTests.Seed(world.App, ("5", 1m));
        await Save(world, Fields(amount: "1000", date: "1405/09/01"));
        var unit = await UnitId(world, "5");

        await TestApp.Submit(world.Manager, $"/manager/units/{unit}/owner", new()
        {
            ["Input.Name"] = SettingsWorld.OwnerName, ["Input.Phone"] = SettingsWorld.Owner,
            ["Input.Password"] = "first-pass-1",
        });

        Assert.Equal($"{SettingsWorld.OwnerName} (مالک)",
            Assert.Single(ShareRows(await world.Page($"{List}/1"))).Holder);
    }

    [Fact]
    public async Task A_renamed_category_shows_its_new_name_on_the_expense()
    {
        await using var world = await World();
        await Save(world, Fields(amount: "100"));

        await TestApp.Submit(world.Manager, "/manager/settings/categories/2", new() { ["Input.Name"] = "آب شرب" });

        foreach (var address in new[] { List, $"{List}/1" })
        {
            Assert.Contains("<bdi>آب شرب</bdi>", await world.Page(address));
        }
    }

    [Fact]
    public async Task A_resident_cannot_open_the_screens_or_send_the_form()
    {
        await using var world = await World();
        var form = await world.Manager.GetStringAsync(New);
        var resident = await world.App.SignedIn(TestApp.Resident);

        Assert.Equal(HttpStatusCode.Forbidden, (await resident.GetAsync(New)).StatusCode);
        // With an antiforgery token of their own, so that the refusal is for the role.
        var own = await resident.GetStringAsync("/account/password");
        var response = await TestApp.Post(resident, New, own, Fields(amount: "100"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(await Expenses(world));
    }

    private static async Task<SettingsWorld> World()
    {
        var world = await SettingsWorld.Create();
        await UnitScreenTests.Seed(world.App, ("1", 1m), ("2", 1m));
        return world;
    }

    private static DateOnly Day(int month, int day) => new JalaliDate(1405, month, day).ToDateOnly();

    internal static Dictionary<string, string> Fields(
        string amount, string date = "1405/10/06", string description = "", string kind = "monthly",
        bool paid = false, string category = Water)
    {
        var fields = new Dictionary<string, string>
        {
            ["Input.Category"] = category, ["Input.Kind"] = kind, ["Input.Split"] = "all", ["Input.Unit"] = "",
            ["Input.Amount"] = amount, ["Input.Date"] = date, ["Input.Description"] = description,
        };
        if (paid)
        {
            fields["Input.Paid"] = "true";
        }

        return fields;
    }

    internal static Task<HttpResponseMessage> Save(SettingsWorld world, Dictionary<string, string> fields) =>
        TestApp.Submit(world.Manager, New, new(fields));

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

    private static List<string> Rows(string html) =>
        Regex.Matches(html, "<strong><bdi>([^<]*)</bdi></strong>").Select(match => match.Groups[1].Value).ToList();

    private static List<(string Unit, string Holder, string Amount)> ShareRows(string html) =>
        Regex.Matches(html, "<li[^>]*>\\s*<span[^>]*>\\s*<strong>([^<]*)</strong>\\s*<span class=\"detail[^\"]*\">(.*?)</span>\\s*</span>\\s*<span[^>]*>([^<]*)</span>")
            .Select(match => (match.Groups[1].Value,
                Regex.Replace(match.Groups[2].Value, "</?bdi>", ""), match.Groups[3].Value))
            .ToList();
}
