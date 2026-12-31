using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

/// <summary>
/// A manager and the units, owners and tenants they make through the screens. All names and numbers
/// are invented. The clock stands at 1405/10/06.
/// </summary>
internal sealed class SettingsWorld : IAsyncDisposable
{
    public const string Balances = "/manager/settings/opening-balances";
    public const string Instructions = "/manager/settings/payment-instructions";

    public const string Owner = "09120000011";
    public const string Tenant = "09120000012";
    public const string Next = "09120000013";
    public const string OwnerName = "سارا نمونه";
    public const string TenantName = "بابک آزمایشی";
    public const string NextName = "نیما فرضی";
    private const string Pass = "first-pass-1";

    public static readonly DateOnly Start = new JalaliDate(1405, 9, 1).ToDateOnly();

    private SettingsWorld(Action<IServiceCollection>? services) => App = new(Clock, services);

    public TestClock Clock { get; } = new();

    public TestApp App { get; }

    public HttpClient Manager { get; private set; } = null!;

    public static async Task<SettingsWorld> Create(Action<IServiceCollection>? services = null)
    {
        var world = new SettingsWorld(services);
        world.Manager = await world.App.SignedIn(TestApp.Manager);
        return world;
    }

    /// <summary>Adds a unit with an owner and answers its id.</summary>
    public async Task<int> Unit(string number, string name = OwnerName, string phone = Owner)
    {
        var first = await InDatabase(database => database.Users.AllAsync(user => user.UserName != phone));
        await TestApp.Submit(Manager, "/manager/units/new", new()
        {
            ["Input.Number"] = number, ["Input.Weight"] = "1", ["Input.Name"] = name,
            ["Input.Phone"] = phone, ["Input.Password"] = first ? Pass : "",
        });
        return await InDatabase(database => database.Units.Where(unit => unit.Number == number)
            .Select(unit => unit.Id).SingleAsync());
    }

    public async Task<string> Page(string address)
    {
        var response = await Manager.GetAsync(address);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestApp.Read(response);
    }

    /// <summary>The first step of a change on a unit page's form; the page as sent.</summary>
    public async Task<string> Review(
        string address, string date, string name = "", string phone = "", bool noNew = false)
    {
        var fields = new Dictionary<string, string>
        {
            ["Input.Date"] = date, ["Input.Name"] = name, ["Input.Phone"] = phone,
            ["Input.Password"] = name.Length > 0 ? Pass : "",
        };
        if (noNew)
        {
            fields["Input.NoNew"] = "true";
        }

        // The correction pages have two forms; only the first, the page's own, is sent.
        var form = Regex.Match(await Manager.GetStringAsync(address), "<form.*?</form>", RegexOptions.Singleline).Value;
        var response = await TestApp.Post(Manager, address, form, fields);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> ReviewUndo(string address)
    {
        var form = Regex.Matches(await Manager.GetStringAsync(address), "<form.*?</form>", RegexOptions.Singleline)
            .Select(match => match.Value)
            .Single(html => WebUtility.HtmlDecode(html).Contains(">برگرداندن آخرین ثبت</button>"));
        var response = await TestApp.Post(Manager, address, form, new() { ["Input.Step"] = "undo" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    public async Task<HttpResponseMessage> Save(string address, string confirm)
    {
        var response = await TestApp.Post(Manager, address, confirm, new() { ["Input.Step"] = "save" });
        // An open session is checked again once time has passed since it was made.
        Clock.Advance(TimeSpan.FromSeconds(1));
        return response;
    }

    public async Task Change(
        string address, string date, string name = "", string phone = "", bool noNew = false)
    {
        var review = await Review(address, date, name, phone, noNew);
        // A refused form saves nothing, and sending it again redirects as a save does.
        Assert.Contains("name=\"Input.Step\" value=\"save\"", review);
        var response = await Save(address, review);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    /// <summary>The id of the period of this account that covers this day.</summary>
    public Task<int> Holding(int unit, AccountKind kind, DateOnly? day = null)
    {
        var on = day ?? Start;
        return InDatabase(database => database.Holdings
            .Where(h => h.UnitId == unit && h.Kind == kind && h.From <= on && (h.Until == null || on < h.Until))
            .Select(h => h.Id).SingleAsync());
    }

    /// <summary>Sends the opening balances form with these amounts, the rest as not typed.</summary>
    public Task<HttpResponseMessage> SaveBalances(
        string fund, params (int Holding, string Amount, string Status)[] accounts) =>
        TestApp.Submit(Manager, Balances, BalanceFields(fund, accounts));

    public static Dictionary<string, string> BalanceFields(
        string fund, params (int Holding, string Amount, string Status)[] accounts)
    {
        var fields = new Dictionary<string, string> { ["Input.Fund"] = fund };
        foreach (var (holding, amount, status) in accounts)
        {
            fields[$"Input.Amounts[{holding}]"] = amount;
            fields[$"Input.Statuses[{holding}]"] = status;
        }

        return fields;
    }

    /// <summary>What is stored, by holding.</summary>
    public Task<List<(int, long)>> Stored() => InDatabase(async database =>
        (await database.OpeningBalances.OrderBy(balance => balance.HoldingId).ToListAsync())
            .Select(balance => (balance.HoldingId, balance.Amount)).ToList());

    public async Task<T> InDatabase<T>(Func<AppDbContext, Task<T>> read)
    {
        using var scope = App.Factory.Services.CreateScope();
        return await read(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public ValueTask DisposeAsync() => App.DisposeAsync();
}
