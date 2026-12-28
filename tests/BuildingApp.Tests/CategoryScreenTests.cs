using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

// The expense categories: docs/design/issue-10/notes.md. The added names are invented.
public class CategoryScreenTests
{
    private const string Settings = "/manager/settings";
    private const string List = "/manager/settings/categories";
    private const string AddSummary = "دسته اضافه نشد.";
    private const string RenameSummary = "ذخیره نشد. موارد زیر را درست کنید.";
    private const string Missing = "نام دسته را وارد کنید.";
    private const string Duplicate = "دسته‌ای با این نام هست.";
    private const string TooLong = "نام دسته حداکثر ۵۰ نویسه است.";
    private const string Added = "✓ دسته اضافه شد.";
    private const string Renamed = "✓ نام دسته ذخیره شد.";

    private static readonly string[] First =
    [
        "برق مشاعات", "آب", "گاز", "تلفن", "نظافت", "موتورخانه", "بیمه و سرویس آسانسور", "پمپ‌خانه",
        "روف گاردن", "لابی و محوطه", "چیلر", "سایر",
    ];

    [Fact]
    public async Task A_new_installation_has_the_first_categories_in_order()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var html = await Page(client, List);

        Assert.Equal(First, Shown(html));
        Assert.Equal(First, (await Stored(app)).Select(category => category.Name));
        Assert.Contains("<h1>دسته‌های هزینه</h1>", html);
        Assert.Contains($"<a href=\"{Settings}\">→ بازگشت</a>", html);
        Assert.Contains(">دسته تازه</label>", html);
        Assert.Equal("", ValueOf(html, "Input.Name"));
        Assert.Contains(">افزودن دسته</button>", html);
        Assert.Equal(12, Regex.Matches(html, "تغییر نام <span aria-hidden=\"true\">‹</span>").Count);
        Assert.Contains($"href=\"{List}/1\"", html);
        Assert.DoesNotContain("<nav", html);
        Assert.DoesNotContain("aria-invalid", html);
        Assert.DoesNotContain("✓", html);
    }

    [Fact]
    public async Task The_settings_index_has_one_row_with_the_real_count()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var html = await Page(client, Settings);

        Assert.Contains("<h1>تنظیمات</h1>", html);
        Assert.Contains(">حساب</a>", html);
        Assert.Contains($"href=\"{List}\"", html);
        Assert.Contains("دسته‌های هزینه", html);
        Assert.Contains("۱۲ دسته", html);
        Assert.Contains("باز کردن <span aria-hidden=\"true\">‹</span>", html);
        Assert.Single(Regex.Matches(html, "class=\"list-row\""));
        Assert.Matches("href=\"/manager/settings\" aria-current=\"page\"", html);
        Assert.DoesNotContain("این بخش هنوز آماده نیست.", html);

        await Add(client, "باغبانی");
        Assert.Contains("۱۳ دسته", await Page(client, Settings));
    }

    [Theory]
    [InlineData(Settings, "تنظیمات دریافت نشد. دوباره تلاش کنید.")]
    [InlineData(List, "فهرست دسته‌ها دریافت نشد. دوباره تلاش کنید.")]
    public async Task A_list_that_cannot_be_read_says_so(string address, string message)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Execute(app, "DROP TABLE ExpenseCategories");

        var html = await Page(client, address);

        Assert.Contains($"<div class=\"alert error\" role=\"alert\">{message}</div>", html);
        Assert.Contains($"href=\"{address}\">تلاش دوباره</a>", html);
        Assert.DoesNotContain("<form", html);
        Assert.DoesNotContain("class=\"list-row\"", html);
    }

    [Fact]
    public async Task An_added_category_goes_last()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var response = await Add(client, "  باغبانی  ");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await Page(client, TestApp.PathOf(response.Headers.Location));
        Assert.Contains($"<div class=\"alert success\" role=\"status\">{Added}</div>", html);
        Assert.Equal("", ValueOf(html, "Input.Name"));
        Assert.Equal([.. First, "باغبانی"], Shown(html));
    }

    [Theory]
    [InlineData("", Missing)]
    [InlineData("   ", Missing)]
    [InlineData("\u200C\u200F", Missing)]
    [InlineData("۱۲۳ -", Missing)]
    [InlineData("آب", Duplicate)]
    [InlineData(" آب ", Duplicate)]
    [InlineData("پمپ خانه", Duplicate)]
    [InlineData("پمپخانه", Duplicate)]
    [InlineData("روف\u200Cگاردن", Duplicate)]
    [InlineData("بيمه و سرويس آسانسور", Duplicate)] // Arabic yeh
    [InlineData("الفالفالفالفالفالفالفالفالفالفالفالفالفالفالفالفالف", TooLong)] // 51
    public async Task A_wrong_name_is_not_added_and_stays_in_the_field(string name, string message)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var response = await Add(client, name);

        var html = await TestApp.Read(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"tabindex=\"-1\" autofocus>{AddSummary}</div>", html);
        Assert.Contains($">{message}</p>", html);
        Assert.Contains("aria-invalid=\"true\"", html);
        Assert.Equal(name, ValueOf(html, "Input.Name"));
        Assert.Equal(12, (await Stored(app)).Count);
    }

    [Fact]
    public async Task A_name_of_fifty_characters_and_a_Latin_name_in_another_case()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var longest = new string('ا', 50);

        Assert.Equal(HttpStatusCode.Redirect, (await Add(client, longest)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Add(client, "Garden")).StatusCode);
        var again = await TestApp.Read(await Add(client, "gARDEN"));

        Assert.Contains(Duplicate, again);
        Assert.Equal([.. First, longest, "Garden"], (await Stored(app)).Select(category => category.Name));
    }

    [Fact]
    public async Task The_same_add_sent_twice_is_a_duplicate_the_second_time()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var page = await client.GetStringAsync(List);

        var first = await TestApp.Post(client, List, page, Fields("باغبانی"));
        var second = await TestApp.Post(client, List, page, Fields("باغبانی"));

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Contains(Duplicate, await TestApp.Read(second));
        Assert.Equal(13, (await Stored(app)).Count);
    }

    [Fact]
    public async Task A_refused_add_after_a_saved_one_shows_no_success()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var saved = TestApp.PathOf((await Add(client, "باغبانی")).Headers.Location);

        var html = await TestApp.Read(await TestApp.Submit(client, saved, Fields("باغبانی")));

        Assert.Contains(AddSummary, html);
        Assert.DoesNotContain(Added, html);
    }

    [Fact]
    public async Task The_rename_page_is_the_approved_one()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var html = await Page(client, $"{List}/2");

        Assert.Contains("<h1>تغییر نام دسته</h1>", html);
        Assert.Contains($"<a href=\"{List}\">→ بازگشت</a>", html);
        Assert.Contains(">نام دسته</label>", html);
        Assert.Equal("آب", ValueOf(html, "Input.Name"));
        Assert.Contains("dir=\"auto\"", html);
        Assert.Contains("نام تازه روی هزینه‌های قبلی هم دیده می‌شود.", html);
        Assert.Contains(">ذخیره نام</button>", html);
        Assert.Contains($"<a class=\"button secondary\" href=\"{List}\">انصراف</a>", html);
        Assert.DoesNotContain("<nav", html);
    }

    // Expenses are not built yet. They will name a category by its identifier and keep no copy of
    // the name, so what matters here is that a rename keeps the identifier.
    [Fact]
    public async Task A_renamed_category_keeps_its_identifier_and_place()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var before = await Stored(app);

        var response = await Rename(client, (int)before[1].Id, "آب و فاضلاب");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await Page(client, TestApp.PathOf(response.Headers.Location));
        Assert.Contains($"<div class=\"alert success\" role=\"status\">{Renamed}</div>", html);
        var after = await Stored(app);
        Assert.Equal(before.Select(category => category.Id), after.Select(category => category.Id));
        Assert.Equal("آب و فاضلاب", after[1].Name);
        Assert.Equal(after.Select(category => category.Name), Shown(html));
    }

    [Theory]
    [InlineData("پمپ‌خانه", "پمپ خانه")]
    [InlineData("پمپ‌خانه", "پمپ‌خانه")]
    public async Task A_category_may_be_renamed_to_another_spelling_of_its_own_name(string old, string name)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var id = (await Stored(app)).Single(category => category.Name == old).Id;

        var response = await Rename(client, (int)id, name);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains(Renamed, await Page(client, TestApp.PathOf(response.Headers.Location)));
        Assert.Equal(name, (await Stored(app)).Single(category => category.Id == id).Name);
    }

    [Theory]
    [InlineData("", Missing)]
    [InlineData("12", Missing)]
    [InlineData("گاز", Duplicate)]
    [InlineData("پمپخانه", Duplicate)]
    [InlineData("الفالفالفالفالفالفالفالفالفالفالفالفالفالفالفالفالف", TooLong)]
    public async Task A_wrong_new_name_is_not_saved_and_stays_in_the_field(string name, string message)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var response = await Rename(client, 2, name);

        var html = await TestApp.Read(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"tabindex=\"-1\" autofocus>{RenameSummary}</div>", html);
        Assert.Contains($">{message}</p>", html);
        Assert.Contains("aria-invalid=\"true\"", html);
        Assert.Equal(name, ValueOf(html, "Input.Name"));
        Assert.Equal(First, (await Stored(app)).Select(category => category.Name));
    }

    [Fact]
    public async Task An_unknown_category_is_not_found()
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
        // A valid token of the visitor's own, so that only the access rule stands in the way.
        var source = await client.GetStringAsync(visitor == "" ? "/sign-in" : "/account/password");
        var token = Regex.Match(source, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;

        foreach (var (address, form) in new[] { (List, "new-category"), ($"{List}/2", "rename-category") })
        {
            var fields = Fields("باغبانی");
            fields["__RequestVerificationToken"] = token;
            fields["_handler"] = form;

            var response = await client.PostAsync(address, new FormUrlEncodedContent(fields));

            Assert.Equal(expected, response.StatusCode);
        }

        Assert.Equal(First, (await Stored(app)).Select(category => category.Name));
    }

    [Fact]
    public async Task A_restart_does_not_restore_old_names_or_add_duplicates()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Rename(client, 2, "آب و فاضلاب");
        await Add(client, "باغبانی");
        var before = await Stored(app);

        await using var second = new AppFactory(app.DataFolder);
        using var scope = second.Services.CreateScope();

        Assert.Equal(before, await Stored(scope.ServiceProvider));
        Assert.Equal(13, before.Count);
        Assert.Equal("آب و فاضلاب", before[1].Name);
    }

    [Fact]
    public async Task A_data_folder_from_before_categories_gets_them()
    {
        using var folder = new TempFolder();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={Path.Combine(folder.Path, "building.db")}").Options;
        await using (var old = new AppDbContext(options))
        {
            await old.GetService<IMigrator>().MigrateAsync("20261228094135_AddTenantLeft");
            await old.Database.ExecuteSqlRawAsync("INSERT INTO Units (Number, Key, Weight) VALUES ('3', '3', 150)");
        }

        await using var app = new AppFactory(folder.Path);
        using var scope = app.Services.CreateScope();

        Assert.Equal(First, (await Stored(scope.ServiceProvider)).Select(category => category.Name));
        Assert.Single(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Units.ToListAsync());
    }

    private static Dictionary<string, string> Fields(string name) => new() { ["Input.Name"] = name };

    private static Task<HttpResponseMessage> Add(HttpClient client, string name) =>
        TestApp.Submit(client, List, Fields(name));

    private static Task<HttpResponseMessage> Rename(HttpClient client, int id, string name) =>
        TestApp.Submit(client, $"{List}/{id}", Fields(name));

    private static async Task<string> Page(HttpClient client, string address)
    {
        var response = await client.GetAsync(address);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestApp.Read(response);
    }

    private static IEnumerable<string> Shown(string html) =>
        Regex.Matches(html, "<strong><bdi>([^<]*)</bdi></strong>").Select(match => match.Groups[1].Value);

    private static string ValueOf(string html, string name)
    {
        var input = Regex.Match(html, $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*>").Value;
        Assert.NotEqual("", input);
        return Regex.Match(input, " value=\"([^\"]*)\"").Groups[1].Value;
    }

    private static async Task<List<(long Id, string Name)>> Stored(TestApp app)
    {
        using var scope = app.Factory.Services.CreateScope();
        return await Stored(scope.ServiceProvider);
    }

    // Read with SQL, so that what is checked is what the database holds.
    private static async Task<List<(long Id, string Name)>> Stored(IServiceProvider services)
    {
        var database = services.GetRequiredService<AppDbContext>();
        await using var connection = new SqliteConnection(database.Database.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new SqliteCommand("SELECT Id, Name FROM ExpenseCategories ORDER BY Id", connection);
        await using var reader = await command.ExecuteReaderAsync();
        var categories = new List<(long, string)>();
        while (await reader.ReadAsync())
        {
            categories.Add((reader.GetInt64(0), reader.GetString(1)));
        }

        return categories;
    }

    private static async Task Execute(TestApp app, string sql)
    {
        using var scope = app.Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ExecuteSqlRawAsync(sql);
    }
}
