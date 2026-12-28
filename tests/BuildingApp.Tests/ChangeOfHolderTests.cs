using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

// Change of tenant and of owner: docs/design/issue-22/notes.md. All names and numbers are invented.
// The clock of these tests stands at 1405/10/06.
public class ChangeOfHolderTests
{
    private const string List = "/manager/units";
    private const string Owner = "09120000011";
    private const string Tenant = "09120000012";
    private const string Next = "09120000013";
    private const string OwnerName = "سارا نمونه";
    private const string TenantName = "بابک آزمایشی";
    private const string NextName = "نیما فرضی";
    private const string First = "first-pass-1";
    private const string Fresh = "fresh-pass-2";
    private const string Summary = "ادامه ممکن نیست. موارد زیر را درست کنید.";
    private const string WrongSignIn = "شماره موبایل یا رمز عبور درست نیست.";
    private const string Handover = "۱۴۰۵/۱۰/۰۶";

    private static readonly DateOnly Start = Day(9, 1);
    private static readonly DateOnly Changed = Day(10, 6);

    [Fact]
    public async Task The_unit_page_links_to_the_two_changes()
    {
        await using var world = await World.Create();

        var html = await world.Page(world.Unit);

        Assert.Contains($"href=\"{world.Unit}/change-owner\">تغییر مالک</a>", html);
        Assert.Contains($"href=\"{world.Unit}/change-tenant\">تغییر مستأجر</a>", html);
    }

    [Fact]
    public async Task The_change_tenant_form_is_the_approved_one()
    {
        await using var world = await World.Create();

        var html = await world.Page($"{world.Unit}/change-tenant");

        foreach (var part in new[]
        {
            "<h1>تغییر مستأجر · واحد ۳</h1>", "مستأجر فعلی", $"<bdi>{TenantName}</bdi>", ">تاریخ تحویل</label>",
            "از این تاریخ، هزینه‌ها به نام نفر تازه است.", "مستأجر تازه‌ای نیست (مالک‌نشین یا خالی)",
            "مستأجر تازه</h2>", ">نام</label>", ">شماره موبایل</label>", "placeholder=\"۰۹۰۰۰۰۰۰۰۰۰\"",
            ">رمز اولیه</label>", "دست‌کم ۸ نویسه", ">ادامه و بررسی</button>", $"value=\"{Handover}\"",
        })
        {
            Assert.Contains(part, html);
        }
    }

    [Fact]
    public async Task A_tenant_change_is_confirmed_before_it_is_saved()
    {
        await using var world = await World.Create();
        var before = await world.Holdings();

        var confirm = WebUtility.HtmlDecode(await world.Review("change-tenant", Handover, NextName, Next, Fresh));

        foreach (var part in new[]
        {
            "پیش از ثبت، بررسی کنید.", "تاریخ تحویل", Handover, "مستأجر پیشین", TenantName, "مستأجر تازه", NextName,
            $"مانده حساب نزد <bdi>{TenantName}</bdi> می‌ماند.", "مستأجر تازه با مانده صفر شروع می‌کند.",
            $"<bdi>{TenantName}</bdi> دیگر به واحد ۳ دسترسی ندارد؛ اگر واحد دیگری نداشته باشد نمی‌تواند وارد شود.",
            ">ثبت تغییر</button>", ">برگشت و اصلاح</button>",
        })
        {
            Assert.Contains(part, confirm);
        }

        Assert.DoesNotContain(Fresh, confirm);
        Assert.Equal(before, await world.Holdings());
        Assert.Equal(3, await world.Accounts());
    }

    [Fact]
    public async Task Back_from_the_confirmation_keeps_what_was_typed_but_the_password()
    {
        await using var world = await World.Create();
        var before = await world.Holdings();
        var confirm = await world.Review("change-tenant", "1405/10/02", NextName, Next, Fresh);

        var html = await TestApp.Read(await TestApp.Post(
            world.Manager, $"{world.Unit}/change-tenant", confirm, new() { ["Input.Step"] = "back" }));

        Assert.Contains(">ادامه و بررسی</button>", html);
        Assert.Contains($"value=\"{NextName}\"", html);
        Assert.Contains($"value=\"{Next}\"", html);
        Assert.Contains("value=\"1405/10/02\"", html);
        Assert.DoesNotContain(Fresh, html);
        Assert.Equal(before, await world.Holdings());
    }

    [Fact]
    public async Task The_old_tenancy_ends_on_the_date_and_the_new_one_starts_then()
    {
        await using var world = await World.Create();
        var (owner, tenant) = (await world.Id(Owner), await world.Id(Tenant));

        var response = await world.Change("change-tenant", Handover, NextName, Next, Fresh);

        Assert.Equal($"{world.Unit}?saved=change-tenant", TestApp.PathOf(response.Headers.Location));
        var next = await world.Id(Next);
        // The old tenancy is kept as it was, only ended; the owner's holding is untouched.
        Assert.Equal(
            [
                (AccountKind.Monthly, tenant, Start, Changed), (AccountKind.Monthly, next, Changed, null),
                (AccountKind.Project, owner, Start, (DateOnly?)null),
            ],
            await world.Holdings());
        var html = await world.Page($"{world.Unit}?saved=change-tenant");
        Assert.Contains("✓ مستأجر واحد ۳ تغییر کرد.", html);
        Assert.Contains($"<bdi>{NextName}</bdi>", html);
        // The last day held is the day before the handover.
        Assert.Matches($"<bdi>{TenantName}</bdi></strong>\\s*<span class=\"detail\">مستأجر تا ۱۴۰۵/۱۰/۰۵</span>", html);
        Assert.Equal(HttpStatusCode.Redirect, (await world.SignIn(Next, Fresh)).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sending_the_confirmation_twice_changes_once(bool noNew)
    {
        await using var world = await World.Create();
        var confirm = noNew
            ? await world.Review("change-tenant", Handover, "", "", "", noNew: true)
            : await world.Review("change-tenant", Handover, NextName, Next, Fresh);
        var address = $"{world.Unit}/change-tenant";

        await TestApp.Post(world.Manager, address, confirm, new() { ["Input.Step"] = "save" });
        var again = await TestApp.Post(world.Manager, address, confirm, new() { ["Input.Step"] = "save" });

        Assert.Equal($"{world.Unit}?saved=change-tenant", TestApp.PathOf(again.Headers.Location));
        Assert.Equal(3, (await world.Holdings()).Count);
    }

    [Fact]
    public async Task The_old_tenant_cannot_sign_in_and_an_open_session_stops()
    {
        await using var world = await World.Create();
        var open = world.App.Client();
        await TestApp.SignIn(open, Tenant, First);
        Assert.Equal(HttpStatusCode.OK, (await open.GetAsync("/account")).StatusCode);

        await world.Change("change-tenant", Handover, NextName, Next, Fresh);

        Assert.StartsWith("/sign-in", TestApp.PathOf((await open.GetAsync("/account")).Headers.Location));
        var response = await world.SignIn(Tenant, First);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(WrongSignIn, await TestApp.Read(response));
    }

    [Fact]
    public async Task The_new_tenant_has_only_their_own_holding()
    {
        await using var world = await World.Create();

        await world.Change("change-tenant", Handover, NextName, Next, Fresh);

        var next = await world.Id(Next);
        var own = Assert.Single(await world.Holdings(), holding => holding.Person == next);
        Assert.Equal(Changed, own.From);
        var client = world.App.Client();
        await TestApp.SignIn(client, Next, Fresh);
        Assert.DoesNotContain(TenantName, await TestApp.Read(await client.GetAsync("/account")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_former_tenant_with_another_unit_or_as_manager_still_signs_in(bool manager)
    {
        await using var world = await World.Create();
        if (manager)
        {
            await world.MakeManager(Tenant);
        }
        else
        {
            await world.AddUnit("4", TenantName, Tenant, "");
        }

        var open = world.App.Client();
        await TestApp.SignIn(open, Tenant, First);

        await world.Change("change-tenant", Handover, NextName, Next, Fresh);

        Assert.Equal(HttpStatusCode.OK, (await open.GetAsync("/account")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await world.SignIn(Tenant, First)).StatusCode);
        var menu = await TestApp.Read(await open.GetAsync("/account?view=resident"));
        Assert.DoesNotContain("واحد ۳", menu);
        if (!manager)
        {
            Assert.Contains("مالک واحد ۴", menu);
        }
    }

    [Fact]
    public async Task With_no_new_tenant_the_monthly_account_goes_to_the_owner_from_the_date()
    {
        await using var world = await World.Create();
        var (owner, tenant) = (await world.Id(Owner), await world.Id(Tenant));

        var confirm = WebUtility.HtmlDecode(await world.Review("change-tenant", Handover, "", "", "", noNew: true));
        var response = await world.Change("change-tenant", Handover, "", "", "", noNew: true);

        Assert.Contains("حساب ماهانه از این تاریخ به نام مالک است و از صفر شروع می‌شود.", confirm);
        Assert.DoesNotContain("مستأجر تازه با مانده صفر شروع می‌کند.", confirm);
        Assert.Equal($"{world.Unit}?saved=change-tenant", TestApp.PathOf(response.Headers.Location));
        Assert.Equal(
            [
                (AccountKind.Monthly, tenant, Start, Changed), (AccountKind.Monthly, owner, Changed, null),
                (AccountKind.Project, owner, Start, (DateOnly?)null),
            ],
            await world.Holdings());
        var html = await world.Page(world.Unit);
        Assert.Contains("مستأجر ندارد. مالک ساکن است.", html);
        // A first tenant from the start of the records would now overlap the old one.
        Assert.DoesNotContain("افزودن مستأجر", html);
        Assert.Equal(3, await world.Accounts());
    }

    [Theory]
    [InlineData("", "تاریخ را وارد کنید.")]
    [InlineData("۱۴۰۵/۱۳/۰۱", "تاریخ را مانند ۱۴۰۵/۱۰/۰۶ بنویسید.")]
    [InlineData("۱۴۰۵/۰۸/۳۰", "تاریخ پیش از ۱ آذر ۱۴۰۵ پذیرفته نمی‌شود.")]
    [InlineData("۱۴۰۵/۱۰/۰۷", "تاریخ آینده پذیرفته نمی‌شود.")]
    [InlineData("۱۴۰۵/۰۹/۰۱", "تاریخ باید پس از ۱۴۰۵/۰۹/۰۱ باشد.")]
    public async Task A_wrong_date_goes_no_further(string date, string message)
    {
        await using var world = await World.Create();
        var before = await world.Holdings();

        var html = WebUtility.HtmlDecode(await world.Review("change-tenant", date, NextName, Next, Fresh));

        Assert.Contains(Summary, html);
        Assert.Contains(message, html);
        Assert.DoesNotContain("ثبت تغییر", html);
        Assert.Equal(before, await world.Holdings());
    }

    [Theory]
    [InlineData("", Next, Fresh, "نام را وارد کنید.")]
    [InlineData(NextName, "123", Fresh, "شماره موبایل ۱۱ رقم است.")]
    [InlineData(NextName, Next, "", "رمز اولیه را وارد کنید.")]
    [InlineData(TenantName, Tenant, "", "این شماره مستأجر همین واحد است.")]
    [InlineData(OwnerName, Owner, "", "این شماره مالک همین واحد است.")]
    public async Task A_wrong_new_tenant_goes_no_further(string name, string phone, string password, string message)
    {
        await using var world = await World.Create();

        var html = WebUtility.HtmlDecode(await world.Review("change-tenant", Handover, name, phone, password));

        Assert.Contains(Summary, html);
        Assert.Contains(message, html);
        Assert.DoesNotContain("ثبت تغییر", html);
    }

    [Fact]
    public async Task A_tenant_change_needs_a_tenant()
    {
        await using var world = await World.Create(tenant: false);

        var response = await world.Manager.GetAsync($"{world.Unit}/change-tenant");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_change_owner_form_is_the_approved_one()
    {
        await using var world = await World.Create();

        var html = await world.Page($"{world.Unit}/change-owner");

        foreach (var part in new[]
        {
            "<h1>تغییر مالک · واحد ۳</h1>", "مالک فعلی", $"<bdi>{OwnerName}</bdi>", ">تاریخ انتقال</label>",
            "مانده مالک پیشین نزد او می‌ماند.", "مالک تازه</h2>", ">ادامه و بررسی</button>",
        })
        {
            Assert.Contains(part, html);
        }

        Assert.DoesNotContain("type=\"checkbox\"", html);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_new_owner_takes_what_the_old_owner_held(bool tenant)
    {
        await using var world = await World.Create(tenant);
        var owner = await world.Id(Owner);
        var open = world.App.Client();
        await TestApp.SignIn(open, Owner, First);

        var confirm = WebUtility.HtmlDecode(await world.Review("change-owner", Handover, NextName, Next, Fresh));
        var response = await world.Change("change-owner", Handover, NextName, Next, Fresh);

        foreach (var part in new[]
        {
            "تاریخ انتقال", "مالک پیشین", "مالک تازه با مانده صفر شروع می‌کند.",
            $"مانده حساب نزد <bdi>{OwnerName}</bdi> می‌ماند.",
        })
        {
            Assert.Contains(part, confirm);
        }

        Assert.Equal($"{world.Unit}?saved=change-owner", TestApp.PathOf(response.Headers.Location));
        var next = await world.Id(Next);
        var holdings = await world.Holdings();
        Assert.Contains((AccountKind.Project, owner, Start, Changed), holdings);
        Assert.Contains((AccountKind.Project, next, Changed, null), holdings);
        if (tenant)
        {
            Assert.Contains((AccountKind.Monthly, await world.Id(Tenant), Start, null), holdings);
            Assert.Equal(3, holdings.Count);
        }
        else
        {
            Assert.Contains((AccountKind.Monthly, owner, Start, Changed), holdings);
            Assert.Contains((AccountKind.Monthly, next, Changed, null), holdings);
            Assert.Equal(4, holdings.Count);
        }

        Assert.StartsWith("/sign-in", TestApp.PathOf((await open.GetAsync("/account")).Headers.Location));
        Assert.Contains(WrongSignIn, await TestApp.Read(await world.SignIn(Owner, First)));
        var html = await world.Page($"{world.Unit}?saved=change-owner");
        Assert.Contains("✓ مالک واحد ۳ تغییر کرد.", html);
        // Both accounts of the old owner are one line.
        var former = Assert.Single(Regex.Matches(html, "<li class=\"list-row\">.*?</li>", RegexOptions.Singleline));
        Assert.Contains("مالک تا ۱۴۰۵/۱۰/۰۵", former.Value);
    }

    [Fact]
    public async Task A_tenant_who_buys_the_unit_keeps_the_monthly_account()
    {
        await using var world = await World.Create();
        var tenant = await world.Id(Tenant);

        await world.Change("change-owner", Handover, TenantName, Tenant, "");

        Assert.Contains((AccountKind.Monthly, tenant, Start, null), await world.Holdings());
        Assert.Contains((AccountKind.Project, tenant, Changed, null), await world.Holdings());
        var html = await world.Page(world.Unit);
        // Adding a first tenant would take the monthly account they have held from the start.
        Assert.DoesNotContain("افزودن مستأجر", html);
        Assert.Equal(HttpStatusCode.NotFound, (await world.Manager.GetAsync($"{world.Unit}/tenant")).StatusCode);
    }

    [Fact]
    public async Task The_owner_is_not_their_own_successor()
    {
        await using var world = await World.Create();

        var html = WebUtility.HtmlDecode(await world.Review("change-owner", Handover, OwnerName, Owner, ""));

        Assert.Contains("این شماره مالک همین واحد است.", html);
    }

    // Adding a tenant with a date has no screen yet.
    [Fact]
    public async Task Tenancies_of_a_unit_never_overlap()
    {
        await using var world = await World.Create(tenant: false);
        await world.AddUser(Tenant, TenantName);
        await world.AddUser(Next, NextName);
        var (owner, first, second) = (await world.Id(Owner), await world.Id(Tenant), await world.Id(Next));

        await world.Register((registry, unit) => registry.ChangeTenantAsync(unit, first, Day(9, 10)));
        await world.Register((registry, unit) => registry.ChangeTenantAsync(unit, null, Day(9, 20)));

        foreach (var date in new[] { Start.AddDays(-1), Day(9, 15), Day(9, 19) })
        {
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => world.Register((registry, unit) => registry.ChangeTenantAsync(unit, second, date)));
        }

        await world.Register((registry, unit) => registry.ChangeTenantAsync(unit, second, Day(9, 20).AddDays(1)));
        Assert.Equal(
            [
                (AccountKind.Monthly, owner, Start, Day(9, 10)), (AccountKind.Monthly, first, Day(9, 10), Day(9, 20)),
                (AccountKind.Monthly, owner, Day(9, 20), Day(9, 21)), (AccountKind.Monthly, second, Day(9, 21), null),
                (AccountKind.Project, owner, Start, (DateOnly?)null),
            ],
            await world.Holdings());
        // The owner's months before the tenants are not a former tenancy of theirs.
        Assert.DoesNotContain($"<bdi>{OwnerName}</bdi></strong>", await world.Page(world.Unit));
    }

    // The monthly account would otherwise pass to someone who did not yet, or no longer, own the unit.
    [Fact]
    public async Task A_change_is_not_dated_across_a_change_of_the_other_account()
    {
        await using var world = await World.Create();
        await world.Change("change-owner", "۱۴۰۵/۱۰/۰۱", NextName, Next, Fresh);

        var html = WebUtility.HtmlDecode(
            await world.Review("change-tenant", "۱۴۰۵/۰۹/۲۰", "", "", "", noNew: true));

        Assert.Contains("تاریخ باید پس از ۱۴۰۵/۰۹/۳۰ باشد.", html);
    }

    [Fact]
    public async Task An_owner_change_is_not_dated_before_the_owners_monthly_history()
    {
        await using var world = await World.Create(tenant: false);
        await world.AddUser(Tenant, TenantName);
        var tenant = await world.Id(Tenant);
        await world.Register((registry, unit) => registry.ChangeTenantAsync(unit, tenant, Day(9, 20)));

        var html = WebUtility.HtmlDecode(await world.Review("change-owner", "۱۴۰۵/۰۹/۱۰", NextName, Next, Fresh));

        Assert.Contains("تاریخ باید پس از ۱۴۰۵/۰۹/۱۹ باشد.", html);
    }

    [Theory]
    [InlineData("change-tenant")]
    [InlineData("change-owner")]
    public async Task Only_the_manager_reaches_the_changes(string page)
    {
        await using var world = await World.Create();
        var resident = world.App.Client();
        await TestApp.SignIn(resident, Owner, First);

        var response = await resident.GetAsync($"{world.Unit}/{page}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static DateOnly Day(int month, int day) => new JalaliDate(1405, month, day).ToDateOnly();

    // Unit 3 with an owner and, unless asked otherwise, a tenant since the start of the records.
    private sealed class World : IAsyncDisposable
    {
        private readonly TestClock clock = new();

        public World() => App = new(clock);

        public TestApp App { get; }

        public HttpClient Manager { get; private set; } = null!;

        public string Unit { get; private set; } = "";

        private int unitId;

        public static async Task<World> Create(bool tenant = true)
        {
            var world = new World();
            world.Manager = await world.App.SignedIn(TestApp.Manager);
            await world.AddUnit("3", OwnerName, Owner, First);
            world.unitId = await world.InDatabase(database => database.Units.Select(unit => unit.Id).SingleAsync());
            world.Unit = $"{List}/{world.unitId}";
            if (tenant)
            {
                await TestApp.Submit(world.Manager, $"{world.Unit}/tenant", new()
                {
                    ["Input.Name"] = TenantName, ["Input.Phone"] = Tenant, ["Input.Password"] = First,
                    ["Input.Confirmed"] = "true",
                });
            }

            return world;
        }

        public Task AddUnit(string number, string name, string phone, string password) =>
            TestApp.Submit(Manager, $"{List}/new", new()
            {
                ["Input.Number"] = number, ["Input.Weight"] = "1", ["Input.Name"] = name,
                ["Input.Phone"] = phone, ["Input.Password"] = password,
            });

        public async Task AddUser(string phone, string name)
        {
            await App.AddUser(phone, First, "Resident");
            using var scope = App.Factory.Services.CreateScope();
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            database.People.Add(new Person { Id = await Id(phone), Name = name });
            await database.SaveChangesAsync();
        }

        public async Task MakeManager(string phone)
        {
            using var scope = App.Factory.Services.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            await users.AddToRoleAsync((await users.FindByNameAsync(phone))!, "Manager");
        }

        public async Task Register(Func<ResidentRegistry, Unit, Task> change)
        {
            using var scope = App.Factory.Services.CreateScope();
            var unit = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Units.FindAsync(unitId);
            await change(scope.ServiceProvider.GetRequiredService<ResidentRegistry>(), unit!);
        }

        public async Task<string> Page(string address)
        {
            var response = await Manager.GetAsync(address);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await TestApp.Read(response);
        }

        // The page the first step answers, as sent.
        public async Task<string> Review(
            string page, string date, string name, string phone, string password, bool noNew = false)
        {
            var fields = new Dictionary<string, string>
            {
                ["Input.Date"] = date, ["Input.Name"] = name, ["Input.Phone"] = phone, ["Input.Password"] = password,
            };
            if (noNew)
            {
                fields["Input.NoNew"] = "true";
            }

            var response = await TestApp.Submit(Manager, $"{Unit}/{page}", fields);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.ReadAsStringAsync();
        }

        public async Task<HttpResponseMessage> Change(
            string page, string date, string name, string phone, string password, bool noNew = false)
        {
            var response = await TestApp.Post(
                Manager, $"{Unit}/{page}", await Review(page, date, name, phone, password, noNew),
                new() { ["Input.Step"] = "save" });
            // An open session is checked again once time has passed since it was made.
            clock.Advance(TimeSpan.FromSeconds(1));
            return response;
        }

        public Task<HttpResponseMessage> SignIn(string phone, string password) =>
            TestApp.SignIn(App.Client(), phone, password);

        public Task<string> Id(string phone) =>
            InDatabase(database => database.Users.Where(user => user.UserName == phone).Select(user => user.Id).SingleAsync());

        public Task<int> Accounts() => InDatabase(database => database.Users.CountAsync());

        public async Task<List<(AccountKind Kind, string Person, DateOnly From, DateOnly? Until)>> Holdings() =>
        [
            .. (await InDatabase(database => database.Holdings.OrderBy(h => h.Kind).ThenBy(h => h.From).ToListAsync()))
                .Select(h => (h.Kind, h.PersonId, h.From, h.Until)),
        ];

        private async Task<T> InDatabase<T>(Func<AppDbContext, Task<T>> read)
        {
            using var scope = App.Factory.Services.CreateScope();
            return await read(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        public ValueTask DisposeAsync() => App.DisposeAsync();
    }
}
