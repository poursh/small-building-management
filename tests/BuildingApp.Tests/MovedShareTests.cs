using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Tests;

// What the confirmation of a change of holder says about shares of expenses:
// docs/design/issue-12/notes.md. All names and numbers are invented. The clock stands at 1405/10/06.
public class MovedShareTests
{
    private const string Owner = SettingsWorld.OwnerName;
    private const string Tenant = SettingsWorld.TenantName;
    private const string Next = SettingsWorld.NextName;

    [Theory]
    [InlineData("monthly", "1405/10/04", true)]
    [InlineData("monthly", "1405/10/02", false)] // before the handover
    [InlineData("project", "1405/10/04", false)] // stays with the owner
    public async Task Adding_a_tenant_names_the_shares_that_move(string kind, string expense, bool moves)
    {
        await using var world = await World.Create();
        await world.Expense(expense, kind);

        var html = await world.Review("tenant", "1405/10/03", Tenant, SettingsWorld.Tenant);

        Assert.Equal(
            moves ? [Sentence("ماهانه", "از ۱۴۰۵/۱۰/۰۳ به بعد", $"{Owner} (مالک)", Tenant)] : [],
            Sentences(html));
        if (moves)
        {
            // The last line of the consequences.
            Assert.Matches("می‌رود.\\s*</p>\\s*</div>", WebUtility.HtmlDecode(html));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Changing_the_tenant(bool noNew)
    {
        await using var world = await World.WithTenant("1405/09/10");
        await world.Expense("1405/10/04");

        var html = noNew
            ? await world.Review("change-tenant", "1405/10/03", noNew: true)
            : await world.Review("change-tenant", "1405/10/03", Next, SettingsWorld.Next);

        Assert.Equal(
            [Sentence("ماهانه", "از ۱۴۰۵/۱۰/۰۳ به بعد", Tenant, noNew ? $"{Owner} (مالک)" : Next)],
            Sentences(html));
        Assert.Matches("می‌رود.\\s*</li>\\s*</ul>", WebUtility.HtmlDecode(html));
    }

    [Theory]
    [InlineData(true, true, true, "عمرانی")]
    [InlineData(false, true, true, "ماهانه و عمرانی")]
    [InlineData(false, true, false, "ماهانه")]
    public async Task Changing_the_owner(bool tenant, bool monthly, bool project, string accounts)
    {
        await using var world = tenant ? await World.WithTenant("1405/09/10") : await World.Create();
        if (monthly)
        {
            await world.Expense("1405/10/04");
        }

        if (project)
        {
            await world.Expense("1405/10/04", "project");
        }

        var html = await world.Review("change-owner", "1405/10/03", Next, SettingsWorld.Next);

        Assert.Equal([Sentence(accounts, "از ۱۴۰۵/۱۰/۰۳ به بعد", Owner, Next)], Sentences(html));
    }

    [Theory]
    [InlineData("1405/10/01", "1405/10/02", "از ۱۴۰۵/۱۰/۰۱ تا پیش از ۱۴۰۵/۱۰/۰۳", true)] // moved earlier
    [InlineData("1405/10/05", "1405/10/04", "از ۱۴۰۵/۱۰/۰۳ تا پیش از ۱۴۰۵/۱۰/۰۵", false)] // moved later
    public async Task Correcting_the_date_of_a_tenant(string right, string expense, string range, bool earlier)
    {
        await using var world = await World.WithTenant("1405/10/03");
        await world.Expense(expense);

        var html = await world.Review("correct-tenant", right);

        var (from, to) = earlier ? ($"{Owner} (مالک)", Tenant) : (Tenant, $"{Owner} (مالک)");
        Assert.Equal([Sentence("ماهانه", range, from, to)], Sentences(html));
    }

    [Theory]
    [InlineData("1405/10/05", "1405/10/04", "از ۱۴۰۵/۱۰/۰۳ تا پیش از ۱۴۰۵/۱۰/۰۵", true)] // moved later
    [InlineData("1405/10/01", "1405/10/02", "از ۱۴۰۵/۱۰/۰۱ تا پیش از ۱۴۰۵/۱۰/۰۳", false)] // moved earlier
    public async Task Correcting_the_date_of_a_departure(string right, string expense, string range, bool later)
    {
        await using var world = await World.WithTenant("1405/09/10");
        await world.Change("change-tenant", "1405/10/03", noNew: true);
        await world.Expense(expense);

        var html = await world.Review("correct-tenant", right);

        var (from, to) = later ? ($"{Owner} (مالک)", Tenant) : (Tenant, $"{Owner} (مالک)");
        Assert.Equal([Sentence("ماهانه", range, from, to)], Sentences(html));
    }

    [Fact]
    public async Task Correcting_the_person_alone_adds_no_line_and_with_the_date_names_the_right_one()
    {
        await using var world = await World.WithTenant("1405/10/03");
        await world.Expense("1405/10/04");
        await world.Expense("1405/10/02");

        var person = await world.Review("correct-tenant", "1405/10/03", Next, SettingsWorld.Next);
        var both = await world.Review("correct-tenant", "1405/10/01", Next, SettingsWorld.Next);

        Assert.Empty(Sentences(person));
        Assert.Contains("هرچه برای این دوره ثبت شده", person);
        Assert.Equal(
            [Sentence("ماهانه", "از ۱۴۰۵/۱۰/۰۱ تا پیش از ۱۴۰۵/۱۰/۰۳", $"{Owner} (مالک)", Next)],
            Sentences(both));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Correcting_the_date_of_an_owner(bool tenant)
    {
        await using var world = tenant ? await World.WithTenant("1405/09/10") : await World.Create();
        await world.Change("change-owner", "1405/10/03", Next, SettingsWorld.Next);
        await world.Expense("1405/10/04");
        await world.Expense("1405/10/04", "project");

        var html = await world.Review("correct-owner", "1405/10/05");

        Assert.Equal(
            [Sentence(tenant ? "عمرانی" : "ماهانه و عمرانی", "از ۱۴۰۵/۱۰/۰۳ تا پیش از ۱۴۰۵/۱۰/۰۵", Next, Owner)],
            Sentences(html));
    }

    [Fact]
    public async Task Undoing_an_owner_who_had_both_accounts_names_both()
    {
        await using var world = await World.Create();
        await world.Change("change-owner", "1405/10/03", Next, SettingsWorld.Next);
        await world.Expense("1405/10/04");
        await world.Expense("1405/10/05", "project");

        var html = await world.ReviewUndo("correct-owner");

        Assert.Equal([Sentence("ماهانه و عمرانی", "از ۱۴۰۵/۱۰/۰۳ به بعد", Next, Owner)], Sentences(html));
    }

    [Theory]
    [InlineData("added")]
    [InlineData("left")]
    public async Task Undoing_a_tenant_change(string what)
    {
        await using var world = await World.WithTenant("1405/10/03");
        if (what == "left")
        {
            await world.Change("change-tenant", "1405/10/05", noNew: true);
        }

        await world.Expense("1405/10/05");

        var html = await world.ReviewUndo("correct-tenant");

        Assert.Equal(
            [
                what == "added"
                    ? Sentence("ماهانه", "از ۱۴۰۵/۱۰/۰۳ به بعد", Tenant, $"{Owner} (مالک)")
                    : Sentence("ماهانه", "از ۱۴۰۵/۱۰/۰۵ به بعد", $"{Owner} (مالک)", Tenant),
            ],
            Sentences(html));
        Assert.Matches("می‌رود.\\s*</p>\\s*</div>", WebUtility.HtmlDecode(html));
    }

    [Fact]
    public async Task The_confirmation_changes_nothing_and_the_saved_change_moves_the_shares()
    {
        await using var world = await World.Create();
        await world.Expense("1405/10/04");
        var before = await world.State();

        var confirm = await world.Review("tenant", "1405/10/03", Tenant, SettingsWorld.Tenant);

        Assert.Equal(before, await world.State());
        var response = await world.Settings.Save($"{world.Address}/tenant", confirm);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var detail = await world.Settings.Page("/manager/expenses/1");
        Assert.Contains($"<bdi>{Tenant}</bdi> (مستأجر)", detail);

        await world.Settings.Save(
            $"{world.Address}/correct-tenant", await world.ReviewUndo("correct-tenant"));
        Assert.Contains($"<bdi>{Owner}</bdi> (مالک)", await world.Settings.Page("/manager/expenses/1"));
    }

    private static string Sentence(string accounts, string range, string from, string to) =>
        $"سهم هزینه‌های {accounts} واحد {range} از {from} به {to} می‌رود.";

    [Fact]
    public async Task A_cancelled_expense_moves_nothing()
    {
        await using var world = await World.Create();
        await world.Expense("1405/10/04");
        await TestApp.Submit(world.Settings.Manager, "/manager/expenses/1/cancel", []);

        var html = await world.Review("tenant", "1405/10/03", Tenant, SettingsWorld.Tenant);

        Assert.Empty(Sentences(html));
    }

    private static List<string> Sentences(string html) => Regex
        .Matches(WebUtility.HtmlDecode(html), "سهم هزینه‌های [^\n]*?می‌رود\\.")
        .Select(match => Regex.Replace(match.Value, "</?bdi>", ""))
        .ToList();

    private sealed class World : IAsyncDisposable
    {
        private int unit;

        public SettingsWorld Settings { get; private set; } = null!;

        public string Address => $"/manager/units/{unit}";

        public static async Task<World> Create()
        {
            var world = new World { Settings = await SettingsWorld.Create() };
            world.unit = await world.Settings.Unit("3");
            return world;
        }

        public static async Task<World> WithTenant(string date)
        {
            var world = await Create();
            await world.Change("tenant", date, Tenant, SettingsWorld.Tenant);
            return world;
        }

        public async Task Expense(string date, string kind = "monthly")
        {
            var response = await ExpenseScreenTests.Save(
                Settings, ExpenseScreenTests.Fields(amount: "1000", date: date, kind: kind));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        public Task<string> Review(
            string page, string date, string name = "", string phone = "", bool noNew = false) =>
            Settings.Review($"{Address}/{page}", date, name, phone, noNew);

        public Task<string> ReviewUndo(string page) => Settings.ReviewUndo($"{Address}/{page}");

        public Task Change(
            string page, string date, string name = "", string phone = "", bool noNew = false) =>
            Settings.Change($"{Address}/{page}", date, name, phone, noNew);

        public async Task<string> State() => await Settings.InDatabase(async database => string.Join(';',
            (await database.Holdings.AsNoTracking().OrderBy(h => h.Id).ToListAsync())
                .Select(h => $"{h.Id}:{h.PersonId}:{h.From:O}:{h.Until:O}:{h.TenantLeft}")
                .Concat(await database.Users.OrderBy(u => u.UserName).Select(u => u.UserName!).ToListAsync())
                .Concat(await database.People.OrderBy(p => p.Name).Select(p => p.Name).ToListAsync())));

        public ValueTask DisposeAsync() => Settings.DisposeAsync();
    }
}
