using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

// Owners, tenants and their passwords: docs/design/issue-22/notes.md, "units and people".
// All names and numbers are invented.
public class ResidentScreenTests
{
    private const string List = "/manager/units";
    private const string New = "/manager/units/new";
    private const string Owner = "09120000011";
    private const string Tenant = "09120000012";
    private const string OwnerName = "سارا نمونه";
    private const string TenantName = "بابک آزمایشی";
    private const string First = "first-pass-1";
    private const string Fresh = "fresh-pass-2";
    private const string Summary = "ذخیره نشد. موارد زیر را درست کنید.";
    private const string NameMissing = "نام را وارد کنید.";
    private const string PhoneWrong = "شماره موبایل ۱۱ رقم است.";
    private const string PasswordMissing = "رمز اولیه را وارد کنید.";
    private const string PasswordShort = "دست‌کم ۸ نویسه لازم است.";
    private const string HasAccount = "این شماره حساب دارد. رمز اولیه را خالی بگذارید.";
    private const string PasswordSet = "✓ رمز تازه ثبت شد. قفل ورود (اگر بود) برداشته شد.";

    private static readonly DateOnly Start = new(2026, 11, 22);

    [Fact]
    public void The_records_begin_on_the_first_of_Azar_1405() =>
        Assert.Equal(new JalaliDate(1405, 9, 1), JalaliDate.FromDateOnly(Holding.BooksStart));

    [Fact]
    public async Task The_new_unit_form_has_the_approved_owner_section()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var html = await Page(client, New);

        Assert.Contains(">مالک</h2>", html);
        Assert.Contains(">نام</label>", html);
        Assert.Contains(">شماره موبایل</label>", html);
        Assert.Contains(">رمز اولیه</label>", html);
        Assert.Contains("placeholder=\"۰۹۰۰۰۰۰۰۰۰۰\"", html);
        Assert.Contains("اگر این شماره قبلاً ثبت شده، همان حساب استفاده می‌شود.", html);
        Assert.Contains("دست‌کم ۸ نویسه. برای حساب موجود خالی بگذارید.", html);
        Assert.Matches("<input[^>]*name=\"Input.Password\"[^>]*type=\"password\"", html);
    }

    [Fact]
    public async Task A_new_unit_gets_an_owner_who_holds_both_accounts_and_can_sign_in()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var response = await AddUnit(client, "۱", OwnerName, "۰۹۱۲۰۰۰۰۰۱۱", First);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var owner = await Account(app, Owner);
        Assert.Equal(
            [(AccountKind.Monthly, owner.Id, Start, null), (AccountKind.Project, owner.Id, Start, (DateOnly?)null)],
            await Holdings(app));
        Assert.Equal(["Resident"], await Roles(app, Owner));
        Assert.Contains($"مالک و ساکن: <bdi>{OwnerName}</bdi>", await Page(client, List));
        var signedIn = await TestApp.SignIn(app.Client(), Owner, First);
        Assert.Equal("/", TestApp.PathOf(signedIn.Headers.Location));
    }

    [Theory]
    [InlineData("", Owner, First, NameMissing)]
    [InlineData(" \u200C ", Owner, First, NameMissing)]
    [InlineData(OwnerName, "", First, PhoneWrong)]
    [InlineData(OwnerName, "0912000001", First, PhoneWrong)]
    [InlineData(OwnerName, Owner, "", PasswordMissing)]
    [InlineData(OwnerName, Owner, "short12", PasswordShort)]
    public async Task A_wrong_owner_saves_nothing(string name, string phone, string password, string message)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var response = await AddUnit(client, "1", name, phone, password);

        var html = await TestApp.Read(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(Summary, html);
        Assert.Contains(message, html);
        Assert.Contains("aria-invalid=\"true\"", html);
        if (password.Length > 0)
        {
            Assert.DoesNotContain(password, html);
        }

        await AssertNothingSaved(app);
    }

    [Fact]
    public async Task A_wrong_unit_creates_no_account()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        await AddUnit(client, "1", OwnerName, Owner, First, weight: "0");

        await AssertNothingSaved(app);
    }

    [Theory]
    [InlineData(Owner)]
    [InlineData("۰۹۱۲ ۰۰۰ ۰۰۱۱")]
    public async Task A_known_number_reuses_the_account_for_a_second_unit(string again)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "1", OwnerName, Owner, First);

        var response = await AddUnit(client, "2", OwnerName, again, "");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var owner = await Account(app, Owner);
        Assert.Equal(2, await Count(app, database => database.Users));
        Assert.All(await Holdings(app), holding => Assert.Equal(owner.Id, holding.Person));
        Assert.Equal(4, (await Holdings(app)).Count);
        var resident = app.Client();
        await TestApp.SignIn(resident, Owner, First);
        var menu = await Page(resident, "/account");
        Assert.Contains("مالک واحد ۱ و مالک واحد ۲", menu);
    }

    [Theory]
    [InlineData(OwnerName, Fresh, HasAccount)]
    [InlineData("نام دیگر", "", "این شماره به نام «سارا نمونه» ثبت شده است. همان نام را بنویسید.")]
    public async Task A_known_number_takes_no_password_and_no_other_name(string name, string password, string message)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "1", OwnerName, Owner, First);

        var response = await AddUnit(client, "2", name, Owner, password);

        Assert.Contains(message, await TestApp.Read(response));
        Assert.Equal(1, await Count(app, database => database.Units));
        Assert.Equal(HttpStatusCode.Redirect, (await TestApp.SignIn(app.Client(), Owner, First)).StatusCode);
    }

    [Fact]
    public async Task A_unit_without_an_owner_can_be_given_one()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await UnitScreenTests.Seed(app, ("3", 1m));
        var id = await UnitId(app, "3");

        Assert.Contains("مالک ثبت نشده", await Page(client, List));
        var unit = await Page(client, $"{List}/{id}");
        Assert.Contains("مالک ثبت نشده است.", unit);
        Assert.Contains($"href=\"{List}/{id}/owner\">ثبت مالک</a>", unit);
        Assert.DoesNotContain("افزودن مستأجر", unit);
        Assert.Contains("<h1>ثبت مالک · واحد ۳</h1>", await Page(client, $"{List}/{id}/owner"));

        var response = await AddPerson(client, $"{List}/{id}/owner", OwnerName, Owner, First);

        Assert.Equal($"{List}/{id}?saved=owner", TestApp.PathOf(response.Headers.Location));
        Assert.Contains("✓ مالک ذخیره شد.", await Page(client, $"{List}/{id}?saved=owner"));
        Assert.Equal(2, (await Holdings(app)).Count);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{List}/{id}/owner")).StatusCode);
    }

    [Fact]
    public async Task A_tenant_takes_the_monthly_account_and_the_owner_keeps_the_project_account()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "3", OwnerName, Owner, First);
        var id = await UnitId(app, "3");
        var page = await Page(client, $"{List}/{id}/tenant");
        Assert.Contains("<h1>افزودن مستأجر · واحد ۳</h1>", page);
        Assert.Contains("<h2>مستأجر تازه</h2>", page);
        Assert.Contains("دست‌کم ۸ نویسه", page);

        var response = await AddPerson(client, $"{List}/{id}/tenant", TenantName, Tenant, First);

        Assert.Equal($"{List}/{id}?saved=tenant", TestApp.PathOf(response.Headers.Location));
        var (owner, tenant) = (await Account(app, Owner), await Account(app, Tenant));
        Assert.Equal(
            [(AccountKind.Monthly, tenant.Id, Start, null), (AccountKind.Project, owner.Id, Start, (DateOnly?)null)],
            await Holdings(app));
        Assert.Equal(["Resident"], await Roles(app, Tenant));
        Assert.Contains($"مالک: <bdi>{OwnerName}</bdi> · مستأجر: <bdi>{TenantName}</bdi>", await Page(client, List));
        var unit = await Page(client, $"{List}/{id}?saved=tenant");
        Assert.Contains("✓ مستأجر ذخیره شد.", unit);
        Assert.Contains(">مستأجر</h2>", unit);
        Assert.Contains(TenantName, unit);
        Assert.DoesNotContain("افزودن مستأجر", unit);
        Assert.DoesNotContain("ثبت خالی بودن واحد", unit);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{List}/{id}/tenant")).StatusCode);

        var resident = app.Client();
        await TestApp.SignIn(resident, Tenant, First);
        var menu = await Page(resident, "/account");
        Assert.Contains($"<bdi>{TenantName}</bdi>", menu);
        Assert.Contains("مستأجر واحد ۳", menu);
    }

    [Fact]
    public async Task The_tenant_form_warns_and_asks_for_a_tick_that_is_not_there_yet()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "3", OwnerName, Owner, First);

        var html = await Page(client, $"{List}/{await UnitId(app, "3")}/tenant");

        var box = Regex.Match(html, "<div id=\"tenant-warning\" class=\"alert warning\">.*?</div>", RegexOptions.Singleline).Value;
        Assert.Equal(
            [
                "مستأجر از ۱۴۰۵/۰۹/۰۱ ثبت می‌شود.",
                "حساب ماهانه واحد از این تاریخ به نام مستأجر است و حساب عمرانی با مالک می‌ماند.",
                "اگر مستأجر بعد از این تاریخ آمده است، هنوز او را ثبت نکنید.",
                "پس از ذخیره، برداشتن مستأجر فعلاً ممکن نیست؛ فقط نام و موبایل را می‌شود ویرایش کرد.",
            ],
            Regex.Matches(box, "<p>(.*?)</p>").Select(match => match.Groups[1].Value));
        Assert.True(html.IndexOf("مستأجر تازه</h2>", StringComparison.Ordinal) < html.IndexOf("tenant-warning", StringComparison.Ordinal));
        Assert.True(html.IndexOf("id=\"tenant-warning\"", StringComparison.Ordinal) < html.IndexOf("name=\"Input.Name\"", StringComparison.Ordinal));
        Assert.Contains("<label class=\"check\">", html);
        Assert.Contains("بررسی کردم: مستأجر از ۱۴۰۵/۰۹/۰۱ در این واحد است.", html);
        var tick = Tick(html);
        Assert.Contains("aria-describedby=\"tenant-warning\"", tick);
        Assert.DoesNotContain("checked", tick);
        Assert.DoesNotContain("aria-invalid", tick);
        Assert.True(html.IndexOf("name=\"Input.Password\"", StringComparison.Ordinal) < html.IndexOf("name=\"Input.Confirmed\"", StringComparison.Ordinal));
        Assert.DoesNotContain("برای ذخیره، این گزینه را علامت بزنید.", html);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    public async Task A_tenant_is_not_saved_without_the_tick(string? sent)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "3", OwnerName, Owner, First);
        var address = $"{List}/{await UnitId(app, "3")}/tenant";
        var before = await Holdings(app);
        var fields = new Dictionary<string, string>
        {
            ["Input.Name"] = TenantName, ["Input.Phone"] = Tenant, ["Input.Password"] = First,
        };
        if (sent is not null)
        {
            fields["Input.Confirmed"] = sent;
        }

        var html = await TestApp.Read(await TestApp.Submit(client, address, fields));

        Assert.Contains(Summary, html);
        Assert.Contains("<p id=\"confirmed-error\" class=\"field-error\">برای ذخیره، این گزینه را علامت بزنید.</p>", html);
        Assert.Contains("aria-describedby=\"tenant-warning confirmed-error\"", Tick(html));
        Assert.Contains("aria-invalid=\"true\"", Tick(html));
        Assert.Contains($"value=\"{TenantName}\"", html);
        Assert.Equal(before, await Holdings(app));
        Assert.Equal(2, await Count(app, database => database.Users));
    }

    [Fact]
    public async Task A_tick_stays_after_another_error()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "3", OwnerName, Owner, First);

        var response = await AddPerson(client, $"{List}/{await UnitId(app, "3")}/tenant", "", Tenant, First);

        var html = await TestApp.Read(response);
        Assert.Contains(NameMissing, html);
        Assert.Contains("checked", Tick(html));
        Assert.DoesNotContain("برای ذخیره، این گزینه را علامت بزنید.", html);
    }

    [Fact]
    public async Task The_owner_and_edit_forms_say_what_they_do()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await UnitScreenTests.Seed(app, ("5", 1m));
        var id = await UnitId(app, "5");

        var owner = await Page(client, $"{List}/{id}/owner");
        await AddPerson(client, $"{List}/{id}/owner", OwnerName, Owner, First);
        var edit = await Page(client, $"{List}/{id}/people/{(await Account(app, Owner)).Id}/edit");

        Assert.Contains("مالک از ۱۴۰۵/۰۹/۰۱ ثبت می‌شود. عوض کردن مالک فعلاً ممکن نیست؛ نام و موبایل را می‌شود ویرایش کرد.", owner);
        var help = edit.IndexOf("این نام و موبایل در همه واحدهای این شخص به‌کار می‌رود.", StringComparison.Ordinal);
        Assert.InRange(help, 0, edit.IndexOf("name=\"Input.Name\"", StringComparison.Ordinal));
        Assert.Contains("با تغییر شماره، ورود با شماره تازه است. رمز عوض نمی‌شود.", edit);
    }

    [Fact]
    public async Task The_owner_and_tenant_are_cards_with_their_buttons_and_only_adding_an_owner_is_primary()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await UnitScreenTests.Seed(app, ("5", 1m));
        var address = $"{List}/{await UnitId(app, "5")}";

        var without = await Page(client, address);

        var card = Assert.Single(Cards(without));
        Assert.Contains("مالک</h2>", card);
        Assert.Contains("مالک ثبت نشده است.", card);
        Assert.Contains("ثبت مالک</a>", card);
        Assert.Equal(["ثبت مالک"], Primary(without));

        await AddPerson(client, $"{address}/owner", OwnerName, Owner, First);
        var owned = await Page(client, address);

        var cards = Cards(owned);
        Assert.Equal(2, cards.Count);
        foreach (var part in new[] { "مالک</h2>", "<dl class=\"facts\">", "<dt>نام</dt>", "<dt>موبایل</dt>", "تعیین رمز</a>", "ویرایش نام و موبایل</a>" })
        {
            Assert.Contains(part, cards[0]);
        }

        foreach (var part in new[] { "مستأجر</h2>", "مستأجر ندارد. مالک ساکن است.", "افزودن مستأجر</a>", "ثبت خالی بودن واحد</button>" })
        {
            Assert.Contains(part, cards[1]);
        }

        Assert.Empty(Primary(owned));
        Assert.Contains("<button type=\"submit\" class=\"button secondary\">ذخیره وزن</button>", owned);
    }

    [Fact]
    public async Task A_unit_without_an_owner_is_marked_in_the_warning_colour()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await UnitScreenTests.Seed(app, ("5", 1m));

        Assert.Contains("<span class=\"detail warning\">مالک ثبت نشده</span>", await Page(client, List));
    }

    // Colours are properties, so that each has a light and a dark value.
    [Theory]
    [InlineData(@"\.alert\.warning", "background: var(--warn-soft);")]
    [InlineData(@"\.alert\.warning", "color: var(--warn);")]
    [InlineData(@"\.alert\.warning", "border: 1px solid var(--warn);")]
    [InlineData(@"\.list-row \.detail\.warning", "color: var(--warn);")]
    [InlineData(@"\.check", "min-height: 2.75rem;")]
    [InlineData(@"\.check input", "accent-color: var(--primary);")]
    public void The_stylesheet_has_the_warning_and_checkbox_styles(string selector, string declaration)
    {
        var css = File.ReadAllText(Path.Combine(RepositoryFolder.Root, "src", "BuildingApp", "wwwroot", "app.css"));

        Assert.Contains(declaration, Regex.Match(css, selector + @"\s*\{[^}]*\}").Value);
    }

    private static string Tick(string html) => Regex.Match(html, "<input[^>]*type=\"checkbox\"[^>]*>").Value;

    private static List<string> Cards(string html) =>
    [
        .. Regex.Matches(html, "<section class=\"card party\">.*?</section>", RegexOptions.Singleline)
            .Select(match => match.Value),
    ];

    private static List<string> Primary(string html) =>
    [
        .. Regex.Matches(html, "class=\"button primary\"[^>]*>([^<]*)<").Select(match => match.Groups[1].Value),
    ];

    [Fact]
    public async Task The_owner_of_a_unit_is_not_added_as_its_tenant()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "3", OwnerName, Owner, First);
        var id = await UnitId(app, "3");

        var response = await AddPerson(client, $"{List}/{id}/tenant", OwnerName, Owner, "");

        var html = await TestApp.Read(response);
        Assert.Contains(Summary, html);
        Assert.Contains("این شماره مالک همین واحد است.", html);
        var owner = await Account(app, Owner);
        Assert.All(await Holdings(app), holding => Assert.Equal(owner.Id, holding.Person));
    }

    [Fact]
    public async Task A_tenant_page_needs_an_owner()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await UnitScreenTests.Seed(app, ("3", 1m));

        var response = await client.GetAsync($"{List}/{await UnitId(app, "3")}/tenant");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_unit_without_a_tenant_can_be_marked_empty_and_lived_in_again()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "3", OwnerName, Owner, First);
        var id = await UnitId(app, "3");
        var before = await Holdings(app);

        var response = await Occupancy(client, id, "ثبت خالی بودن واحد");

        Assert.Equal($"{List}/{id}?saved=occupancy", TestApp.PathOf(response.Headers.Location));
        var unit = await Page(client, $"{List}/{id}?saved=occupancy");
        Assert.Contains("✓ وضعیت واحد ذخیره شد.", unit);
        Assert.Contains("واحد خالی است.", unit);
        Assert.Contains($"مالک: <bdi>{OwnerName}</bdi> · خالی", await Page(client, List));
        Assert.Equal(before, await Holdings(app));

        await Occupancy(client, id, "ثبت سکونت مالک");

        Assert.Contains($"مالک و ساکن: <bdi>{OwnerName}</bdi>", await Page(client, List));

        await Occupancy(client, id, "ثبت خالی بودن واحد");
        await AddPerson(client, $"{List}/{id}/tenant", TenantName, Tenant, First);

        Assert.Contains($"مستأجر: <bdi>{TenantName}</bdi>", await Page(client, List));
        Assert.Equal(0, await Count(app, database => database.Units.Where(u => u.IsEmpty)));
    }

    [Fact]
    public async Task The_unit_page_shows_name_and_phone_and_never_a_password()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "3", OwnerName, Owner, First);
        var id = await UnitId(app, "3");
        var owner = await Account(app, Owner);

        var html = await Page(client, $"{List}/{id}");

        Assert.Contains(">مالک</h2>", html);
        Assert.Contains("<dt>نام</dt>", html);
        Assert.Contains("<dt>موبایل</dt>", html);
        Assert.Contains("<bdi dir=\"ltr\">۰۹۱۲۰۰۰۰۰۱۱</bdi>", html);
        Assert.Contains($"href=\"{List}/{id}/people/{owner.Id}/password\">تعیین رمز</a>", html);
        Assert.Contains($"href=\"{List}/{id}/people/{owner.Id}/edit\">ویرایش نام و موبایل</a>", html);
        Assert.Contains($"href=\"{List}/{id}/tenant\">افزودن مستأجر</a>", html);
        Assert.DoesNotContain("پیشین‌ها", html);
        Assert.DoesNotContain("type=\"password\"", html);
        Assert.DoesNotContain(owner.PasswordHash!, html);
        Assert.DoesNotContain(First, html);
    }

    [Fact]
    public async Task Former_holders_are_listed_and_hold_nothing_now()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "3", OwnerName, Owner, First);
        await app.AddUser(Tenant, First, "Resident");
        var former = await Account(app, Tenant);
        using (var scope = app.Factory.Services.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            database.People.Add(new Person { Id = former.Id, Name = TenantName });
            database.Holdings.Add(new Holding
            {
                UnitId = await UnitId(app, "3"), Kind = AccountKind.Monthly, PersonId = former.Id,
                From = Start, Until = new JalaliDate(1405, 10, 1).ToDateOnly(),
            });
            await database.SaveChangesAsync();
        }

        var html = await Page(client, $"{List}/{await UnitId(app, "3")}");

        Assert.Contains(">پیشین‌ها</h2>", html);
        Assert.Contains($"<bdi>{TenantName}</bdi>", html);
        var row = Regex.Match(html, "<li class=\"list-row\">.*?</li>", RegexOptions.Singleline).Value;
        Assert.Contains(TenantName, row);
        Assert.Contains("<span class=\"detail\">مستأجر تا ۱۴۰۵/۱۰/۰۱</span>", row);
        Assert.DoesNotContain("<a ", row);
        var resident = app.Client();
        await TestApp.SignIn(resident, Tenant, First);
        Assert.DoesNotContain("واحد", Regex.Match(await Page(resident, "/account"), "<dl.*?</dl>", RegexOptions.Singleline)
            .Value.Replace("شماره موبایل", ""));
    }

    [Fact]
    public async Task The_set_password_page_is_the_approved_one()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var address = await PersonPage(app, client, "password");

        var html = await Page(client, address);

        Assert.Contains("<h1>تعیین رمز</h1>", html);
        Assert.Contains($"<bdi>{OwnerName}</bdi>", html);
        Assert.Contains("<dt>نام</dt>", html);
        Assert.Contains("<dt>موبایل</dt>", html);
        Assert.Contains(">رمز تازه</label>", html);
        Assert.Contains("دست‌کم ۸ نویسه. آن را خودتان به ساکن بدهید.", html);
        Assert.Contains(">ثبت رمز</button>", html);
        Assert.DoesNotContain("aria-invalid", html);
    }

    [Theory]
    [InlineData("")]
    [InlineData("short12")]
    [InlineData("        ")]
    public async Task A_short_new_password_changes_nothing(string password)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var address = await PersonPage(app, client, "password");

        var html = await TestApp.Read(await SetPassword(client, address, password));

        Assert.Contains("رمز ثبت نشد.", html);
        Assert.Contains(PasswordShort, html);
        Assert.Equal(HttpStatusCode.Redirect, (await TestApp.SignIn(app.Client(), Owner, First)).StatusCode);
    }

    [Fact]
    public async Task A_password_set_by_the_manager_works_ends_a_lock_and_can_be_changed_by_the_user()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var address = await PersonPage(app, client, "password");
        var before = app.Client();
        await TestApp.SignIn(before, Owner, First);
        var guesses = app.Client();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await TestApp.SignIn(guesses, Owner, "not-the-password");
        }

        var response = await SetPassword(client, address, Fresh);

        Assert.Equal($"{address}?saved=true", TestApp.PathOf(response.Headers.Location));
        var done = await Page(client, $"{address}?saved=true");
        Assert.Contains(PasswordSet, done);
        Assert.DoesNotContain(Fresh, done);
        // The other person's open session is over at its next request.
        Assert.StartsWith("/sign-in", TestApp.PathOf((await before.GetAsync("/account")).Headers.Location));
        Assert.Equal(HttpStatusCode.OK, (await TestApp.SignIn(app.Client(), Owner, First)).StatusCode);
        var resident = app.Client();
        Assert.Equal(HttpStatusCode.Redirect, (await TestApp.SignIn(resident, Owner, Fresh)).StatusCode);

        var changed = await TestApp.Submit(resident, "/account/password", new()
        {
            ["Input.Current"] = Fresh, ["Input.Replacement"] = "third-pass-3", ["Input.Repeat"] = "third-pass-3",
        });

        Assert.Equal(HttpStatusCode.Redirect, changed.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await TestApp.SignIn(app.Client(), Owner, "third-pass-3")).StatusCode);
    }

    [Fact]
    public async Task A_new_name_and_number_keep_the_account_its_units_and_its_role()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var address = await PersonPage(app, client, "edit");
        var id = (await Account(app, Owner)).Id;
        var before = app.Client();
        await TestApp.SignIn(before, Owner, First);
        var page = await Page(client, address);
        Assert.Contains("<h1>ویرایش نام و موبایل</h1>", page);
        Assert.Contains($"value=\"{OwnerName}\"", page);
        Assert.Contains("value=\"۰۹۱۲۰۰۰۰۰۱۱\"", page);

        var response = await Edit(client, address, "سارا تازه", "۰۹۱۲۰۰۰۰۰۱۹");

        Assert.Equal($"{List}/{await UnitId(app, "3")}?saved=person", TestApp.PathOf(response.Headers.Location));
        var account = await Account(app, "09120000019");
        Assert.Equal((id, "09120000019"), (account.Id, account.PhoneNumber));
        Assert.Equal(["Resident"], await Roles(app, "09120000019"));
        Assert.All(await Holdings(app), holding => Assert.Equal(id, holding.Person));
        Assert.Contains("سارا تازه", await Page(client, List));
        Assert.StartsWith("/sign-in", TestApp.PathOf((await before.GetAsync("/account")).Headers.Location));
        Assert.Equal(HttpStatusCode.OK, (await TestApp.SignIn(app.Client(), Owner, First)).StatusCode);
        var resident = app.Client();
        Assert.Equal(HttpStatusCode.Redirect, (await TestApp.SignIn(resident, "09120000019", First)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await resident.GetAsync("/")).StatusCode);
    }

    [Fact]
    public async Task A_new_name_alone_keeps_the_person_signed_in()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var address = await PersonPage(app, client, "edit");
        var resident = app.Client();
        await TestApp.SignIn(resident, Owner, First);

        await Edit(client, address, "سارا تازه", Owner);

        Assert.Contains("سارا تازه", await Page(resident, "/account"));
    }

    [Fact]
    public async Task A_changed_number_leaves_no_lock_on_the_old_one()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var address = await PersonPage(app, client, "edit");
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await TestApp.SignIn(app.Client(), Owner, "not-the-password");
        }

        await Edit(client, address, OwnerName, "09120000019");

        Assert.Equal(0, await Count(app, database => database.SignInFailures));
    }

    // Wrong passwords can be given for a number before anyone has it.
    [Fact]
    public async Task A_new_account_is_not_locked_by_guesses_made_before_it_existed()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await Lock(app, Owner);

        await AddUnit(client, "1", OwnerName, Owner, First);

        Assert.Equal(HttpStatusCode.Redirect, (await TestApp.SignIn(app.Client(), Owner, First)).StatusCode);
    }

    [Fact]
    public async Task A_lock_on_an_existing_account_stays_when_it_gets_another_unit()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "1", OwnerName, Owner, First);
        await Lock(app, Owner);

        await AddUnit(client, "2", OwnerName, Owner, "");

        Assert.Equal(HttpStatusCode.OK, (await TestApp.SignIn(app.Client(), Owner, First)).StatusCode);
    }

    [Fact]
    public async Task A_person_moved_to_a_locked_number_can_sign_in_with_it()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var address = await PersonPage(app, client, "edit");
        await Lock(app, "09120000019");

        await Edit(client, address, OwnerName, "09120000019");

        var response = await TestApp.SignIn(app.Client(), "09120000019", First);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Theory]
    [InlineData("", Owner, NameMissing)]
    [InlineData(OwnerName, "123", PhoneWrong)]
    [InlineData(OwnerName, TestApp.Manager, "این شماره برای حساب دیگری ثبت شده است.")]
    public async Task A_wrong_name_or_number_changes_nothing(string name, string phone, string message)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var address = await PersonPage(app, client, "edit");

        var html = await TestApp.Read(await Edit(client, address, name, phone));

        Assert.Contains(Summary, html);
        Assert.Contains(message, html);
        await Account(app, Owner);
        Assert.Contains(OwnerName, await Page(client, List));
    }

    [Fact]
    public async Task The_manager_is_linked_with_one_account()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);

        var response = await AddUnit(client, "1", OwnerName, TestApp.Manager, "");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(1, await Count(app, database => database.Users));
        Assert.Equal(["Manager", "Resident"], await Roles(app, TestApp.Manager));
        // Already signed in: the new role applies at once.
        var menu = await Page(client, "/account");
        Assert.Contains("مدیر و مالک واحد ۱", menu);
        Assert.Contains($"<bdi>{OwnerName}</bdi>", menu);
        Assert.Contains("رفتن به نمای واحد من", menu);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);
    }

    [Fact]
    public async Task The_manager_stays_signed_in_after_changing_their_own_password_and_number_here()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "1", OwnerName, TestApp.Manager, "");
        var unit = await UnitId(app, "1");
        var id = (await Account(app, TestApp.Manager)).Id;

        await SetPassword(client, $"{List}/{unit}/people/{id}/password", Fresh);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/manager")).StatusCode);
        await Edit(client, $"{List}/{unit}/people/{id}/edit", OwnerName, Owner);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/manager")).StatusCode);
        Assert.Equal(["Manager", "Resident"], await Roles(app, Owner));
    }

    [Fact]
    public async Task The_server_command_keeps_the_units_of_a_resident_number()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "1", OwnerName, Owner, First);
        var before = await Holdings(app);

        var code = await ManagerCommand.RunAsync(app.Factory.Services, [Owner, Fresh], new StringWriter());

        Assert.Equal(0, code);
        Assert.Equal(before, await Holdings(app));
        Assert.Equal(["Manager", "Resident"], await Roles(app, Owner));
    }

    [Theory]
    [InlineData("password")]
    [InlineData("edit")]
    public async Task A_person_is_reached_only_through_their_own_unit(string page)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "1", OwnerName, Owner, First);
        await AddUnit(client, "2", TenantName, Tenant, First);
        var other = (await Account(app, Tenant)).Id;
        var manager = (await Account(app, TestApp.Manager)).Id;
        var unit = await UnitId(app, "1");

        foreach (var person in new[] { other, manager, "no-such-person" })
        {
            var response = await client.GetAsync($"{List}/{unit}/people/{person}/{page}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }

    [Theory]
    [InlineData(TestApp.Resident, HttpStatusCode.Forbidden)]
    [InlineData("", HttpStatusCode.Redirect)]
    public async Task Only_the_manager_can_submit_the_forms(string visitor, HttpStatusCode expected)
    {
        await using var app = new TestApp();
        var manager = await app.SignedIn(TestApp.Manager);
        await AddUnit(manager, "1", OwnerName, Owner, First);
        await UnitScreenTests.Seed(app, ("2", 1m));
        var (one, two) = (await UnitId(app, "1"), await UnitId(app, "2"));
        var id = (await Account(app, Owner)).Id;
        var client = visitor == "" ? app.Client() : await app.SignedIn(visitor);
        var source = await client.GetStringAsync(visitor == "" ? "/sign-in" : "/account/password");
        var token = Regex.Match(source, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
        var before = await Holdings(app);
        var person = new Dictionary<string, string>
        {
            ["Input.Name"] = "نام دیگر", ["Input.Phone"] = "09120000019", ["Input.Password"] = Fresh,
            ["Input.Confirmed"] = "true",
        };

        foreach (var (address, form, fields) in new[]
        {
            ($"{List}/{two}/owner", "owner", person),
            ($"{List}/{one}/tenant", "tenant", person),
            ($"{List}/{one}/people/{id}/password", "set-password", person),
            ($"{List}/{one}/people/{id}/edit", "edit-person", person),
            ($"{List}/{one}", "unit-occupancy", new Dictionary<string, string> { ["Occupancy.Empty"] = "true" }),
        })
        {
            fields["__RequestVerificationToken"] = token;
            fields["_handler"] = form;

            var response = await client.PostAsync(address, new FormUrlEncodedContent(fields));

            Assert.Equal(expected, response.StatusCode);
        }

        Assert.Equal(before, await Holdings(app));
        Assert.Contains($"مالک و ساکن: <bdi>{OwnerName}</bdi>", await Page(manager, List));
        Assert.Equal(HttpStatusCode.Redirect, (await TestApp.SignIn(app.Client(), Owner, First)).StatusCode);
    }

    [Fact]
    public async Task A_post_without_the_antiforgery_token_changes_nothing()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        var address = await PersonPage(app, client, "password");

        var response = await client.PostAsync(address, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = "set-password", ["Input.Password"] = Fresh,
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await TestApp.SignIn(app.Client(), Owner, First)).StatusCode);
    }

    [Fact]
    public async Task The_database_refuses_a_second_current_holder_and_a_wrong_period()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Manager);
        await AddUnit(client, "1", OwnerName, Owner, First);
        var id = (await Account(app, Owner)).Id;
        var unit = await UnitId(app, "1");

        foreach (var (from, until) in new (DateOnly, DateOnly?)[]
        {
            (Start, null), // A second current holder.
            (Start.AddDays(-1), Start.AddDays(5)), // Before the records begin.
            (Start.AddDays(5), Start.AddDays(5)), // Holds nothing.
        })
        {
            using var scope = app.Factory.Services.CreateScope();
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            database.Holdings.Add(new Holding
            {
                UnitId = unit, Kind = AccountKind.Monthly, PersonId = id, From = from, Until = until,
            });

            await Assert.ThrowsAsync<DbUpdateException>(() => database.SaveChangesAsync());
        }
    }

    private static async Task Lock(TestApp app, string phone)
    {
        var guesses = app.Client();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await TestApp.SignIn(guesses, phone, "not-the-password");
        }
    }

    // A unit with an owner; the address of one of the owner's pages.
    private static async Task<string> PersonPage(TestApp app, HttpClient client, string page)
    {
        await AddUnit(client, "3", OwnerName, Owner, First);
        return $"{List}/{await UnitId(app, "3")}/people/{(await Account(app, Owner)).Id}/{page}";
    }

    private static Task<HttpResponseMessage> AddUnit(
        HttpClient client, string number, string name, string phone, string password, string weight = "1") =>
        TestApp.Submit(client, New, new()
        {
            ["Input.Number"] = number, ["Input.Weight"] = weight, ["Input.Name"] = name,
            ["Input.Phone"] = phone, ["Input.Password"] = password,
        });

    private static Task<HttpResponseMessage> AddPerson(
        HttpClient client, string address, string name, string phone, string password) =>
        TestApp.Submit(client, address, new()
        {
            ["Input.Name"] = name, ["Input.Phone"] = phone, ["Input.Password"] = password,
            ["Input.Confirmed"] = "true", // The box of the tenant form; the owner form has none.
        });

    private static Task<HttpResponseMessage> SetPassword(HttpClient client, string address, string password) =>
        TestApp.Submit(client, address, new() { ["Input.Password"] = password });

    private static Task<HttpResponseMessage> Edit(HttpClient client, string address, string name, string phone) =>
        TestApp.Submit(client, address, new() { ["Input.Name"] = name, ["Input.Phone"] = phone });

    // The unit page has several forms; the hidden fields of the one with this button are posted.
    private static async Task<HttpResponseMessage> Occupancy(HttpClient client, int id, string button)
    {
        var address = $"{List}/{id}";
        var page = await client.GetStringAsync(address);
        var form = Regex.Matches(page, "<form.*?</form>", RegexOptions.Singleline)
            .Select(match => match.Value)
            .Single(html => WebUtility.HtmlDecode(html).Contains($">{button}</button>"));
        return await TestApp.Post(client, address, form, new());
    }

    private static async Task<string> Page(HttpClient client, string address)
    {
        var response = await client.GetAsync(address);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestApp.Read(response);
    }

    private static async Task<T> InDatabase<T>(TestApp app, Func<AppDbContext, Task<T>> read)
    {
        using var scope = app.Factory.Services.CreateScope();
        return await read(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private static Task<int> Count<T>(TestApp app, Func<AppDbContext, IQueryable<T>> rows) =>
        InDatabase(app, database => rows(database).CountAsync());

    private static async Task AssertNothingSaved(TestApp app)
    {
        Assert.Equal(0, await Count(app, database => database.Units));
        Assert.Equal(1, await Count(app, database => database.Users)); // The manager.
        Assert.Equal(0, await Count(app, database => database.People));
        Assert.Equal(0, await Count(app, database => database.Holdings));
    }

    private static Task<IdentityUser> Account(TestApp app, string phone) =>
        InDatabase(app, database => database.Users.SingleAsync(user => user.UserName == phone));

    private static Task<int> UnitId(TestApp app, string number) =>
        InDatabase(app, database => database.Units.Where(unit => unit.Number == number).Select(unit => unit.Id).SingleAsync());

    private static async Task<List<(AccountKind Kind, string Person, DateOnly From, DateOnly? Until)>> Holdings(TestApp app) =>
    [
        .. (await InDatabase(app, database => database.Holdings.OrderBy(h => h.UnitId).ThenBy(h => h.Kind).ToListAsync()))
            .Select(h => (h.Kind, h.PersonId, h.From, h.Until)),
    ];

    private static Task<List<string>> Roles(TestApp app, string phone) =>
        InDatabase(app, database => (
            from user in database.Users
            join held in database.UserRoles on user.Id equals held.UserId
            join role in database.Roles on held.RoleId equals role.Id
            where user.UserName == phone
            orderby role.Name
            select role.Name!).ToListAsync());
}
