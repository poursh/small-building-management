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

// What the screens show to a person who chose tomans: docs/design/issue-83/notes.md. All names and
// amounts are invented. The clock stands at 1405/10/06.
public class CurrencyReadingTests
{
    private const string Former = "09120000015";

    // Each page is read in both units. The one in tomans has to be the one in rials with every amount
    // converted here, by moving the last digit, and the word changed: nothing more and nothing less.
    [Fact]
    public async Task Every_screen_shows_the_same_amounts_in_tomans()
    {
        await using var world = await World();
        var (rented, own) = (await UnitId(world, "3"), await UnitId(world, "4"));
        var manager = world.Manager;
        await Same(world, manager,
            "/manager", "/manager/expenses?month=1405-09", "/manager/expenses?month=1405-10",
            "/manager/expenses/1", "/manager/expenses/2", "/manager/expenses/3", "/manager/expenses/1/bill",
            "/manager/expenses/1/cancel", "/manager/expenses/new", "/manager/expenses/new?saved=2",
            "/manager/expenses/1/correct",
            "/manager/payments?month=1405-09", "/manager/payments?month=1405-10&saved=2", "/manager/payments/1",
            "/manager/payments/3", "/manager/payments/1/cancel", "/manager/payments/new", "/manager/payments/new?saved=2",
            "/manager/payments/1/correct",
            $"/manager/units/{rented}", $"/manager/units/{own}", $"/manager/units/{rented}/change-tenant",
            $"/manager/units/{rented}/change-owner", $"/manager/units/{own}/change-owner",
            Balances, "/manager/settings/months/1405-09/close");
        await Same(world, manager, () => world.Review($"/manager/units/{own}/tenant", "1405/10/03", "امید فرضی", "09120000019"));
        await Same(world, manager, () => world.Review($"/manager/units/{rented}/change-tenant", "1405/10/05", noNew: true));
        await Same(world, manager, () => world.Review($"/manager/units/{own}/change-owner", "1405/10/05", "امید فرضی", "09120000019"));

        var owner = await Resident(world, Owner);
        string[] residents =
        [
            "/", $"/?unit={own}", "/my-account", "/my-account?account=monthly", $"/my-account?unit={own}", "/units",
            "/building", "/building?month=1405-09", $"/building/bill/1?unit={own}",
        ];
        await Same(world, owner, residents);

        await ClosedWorld.Close(world);
        world.Clock.Advance(TimeSpan.FromSeconds(1));
        await Same(world, manager, Balances, "/manager/expenses/1", "/manager/payments/1");
        await Same(world, owner, "/", "/report", $"/report?unit={own}", "/building");
        await Same(world, await Resident(world, Tenant), "/", "/my-account", "/building", "/report");
    }

    [Fact]
    public async Task A_manager_without_units_has_the_fund_in_tomans()
    {
        await using var world = await SettingsWorld.Create();
        await world.SaveBalances("1234567");
        await Toman(world, world.Manager);

        Assert.Contains("<span class=\"whole\">۱۲۳٬۴۵۶٫۷ تومان</span>", await world.Page("/manager"));
    }

    // The rows of the table in the design for numbers that had no unit, in both units.
    [Theory]
    [InlineData("rial", "ریال", "۳٬۲۴۵٬۶۷۳", "۳٬۲۴۵٬۶۷۳")]
    [InlineData("toman", "تومان", "۳۲۴٬۵۶۷٫۳", "۳۲۴٬۵۶۷٫۳")]
    public async Task Every_number_has_its_unit(string choice, string word, string amount, string owed)
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var second = await world.Unit("4");
        await world.SaveBalances("3245673",
            (await world.Holding(unit, AccountKind.Monthly), "3245673", "owes"),
            (await world.Holding(second, AccountKind.Monthly), "3245673", "credit"));
        await Expense(world, await Category(world, "آب"), "3245673", "1405/10/05", kind: "project");
        await Pay(world, unit, "3245673", date: "1405/10/05", kind: "project");
        var manager = world.Manager;
        var resident = await Resident(world, Owner);
        await Choose(manager, choice);
        await Choose(resident, choice);
        world.Clock.Advance(TimeSpan.FromSeconds(1));
        var owes = $"<dd class=\"owes\"><span class=\"whole\">{owed} {word} بدهکار</span></dd>";

        Assert.Contains($"<span class=\"detail\">از {amount} {word}</span>", await Get(resident, "/"));

        var mine = await Get(resident, "/my-account?account=project");
        Assert.Contains($"تازه‌ترین در بالا. «مانده» وضعیت حساب پس از همان ردیف است. مبلغ‌ها به {word} است.</p>", mine);
        Assert.Contains($"از {amount}<span class=\"visually-hidden\"> {word} کل هزینه</span>", mine);

        var building = await Get(resident, "/building");
        Assert.Contains($"<dd><span class=\"whole\">{amount} {word}</span></dd>", building);
        Assert.Contains($"<dd><span class=\"whole\">۰ {word}</span></dd>", building);

        Assert.Contains(owes, await Get(resident, "/units"));
        Assert.Contains(owes, await world.Page($"/manager/units/{unit}"));
        Assert.Contains(owes, await world.Page($"/manager/units/{unit}/change-owner"));
        Assert.Contains($"<span class=\"whole\">۰ {word} تسویه</span>",
            WebUtility.HtmlDecode(await world.Review($"/manager/units/{unit}/tenant", "1405/10/06", TenantName, Tenant)));

        await world.Change($"/manager/units/{unit}/change-owner", "1405/10/06", NextName, Next);
        Assert.Matches($"<strong>{amount} {word}</strong>\\s*<span class=\"detail owes\">بدهکار</span>",
            await world.Page($"/manager/units/{unit}"));

        await ClosedWorld.Close(world);
        Assert.Contains(owes, await world.Page(Balances));
    }

    [Fact]
    public async Task What_people_wrote_is_shown_as_it_was_written()
    {
        const string written = "ماهی ۵۰۰٬۰۰۰ ریال تا دهم";
        await using var world = await SettingsWorld.Create();
        await world.Unit("3");
        await TestApp.Submit(world.Manager, Instructions, new() { ["Input.Text"] = written, ["Input.Card"] = "", ["Input.Name"] = "" });
        await Expense(world, await Category(world, "آب"), "1234567", "1405/10/05", description: written);
        var resident = await Resident(world, Owner);
        await Toman(world, world.Manager);
        await Toman(world, resident);

        var home = await Get(resident, "/");

        Assert.Contains($">{written}</p>", home);
        Assert.Contains($"<bdi>{written}</bdi>", home);
        foreach (var page in new[]
        {
            await Get(resident, "/my-account"), await Get(resident, "/building"),
            await world.Page("/manager/expenses"), await world.Page("/manager/expenses/1"),
        })
        {
            Assert.Contains($"<bdi>{written}</bdi>", page);
            Assert.DoesNotContain("ریال", page.Replace(written, ""));
        }

        Assert.Contains($"{written}</textarea>", await world.Page(Instructions));
    }

    [Fact]
    public async Task Two_people_who_ask_at_the_same_time_each_see_their_own_unit()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Change($"/manager/units/{unit}/tenant", "1405/10/02", TenantName, Tenant);
        await Expense(world, await Category(world, "آب"), "1234567", "1405/10/05");
        var toman = await Resident(world, Tenant);
        await Toman(world, toman);

        await Task.WhenAll(Enumerable.Range(0, 60).Select(async number =>
        {
            var (client, own, other) = number % 2 == 0
                ? (toman, "۱۲۳٬۴۵۶٫۷ تومان", "ریال")
                : (world.Manager, "۱٬۲۳۴٬۵۶۷ ریال", "تومان");
            var html = await Get(client, client == toman ? "/building" : "/manager/expenses");
            Assert.Contains(own, html);
            Assert.DoesNotContain(other, html);
        }));
    }

    [Fact]
    public async Task Switching_changes_nothing_that_is_stored()
    {
        await using var world = await World();
        await ClosedWorld.Close(world);
        var before = await Stored(world);

        await Toman(world, world.Manager);
        foreach (var page in new[] { "/manager", "/manager/expenses/1", Balances })
        {
            await world.Page(page);
        }

        Assert.Equal(before, await Stored(world));
        await Choose(world.Manager, "rial");
        Assert.Equal(before, await Stored(world));
    }

    private static Task<string> Stored(SettingsWorld world) => world.InDatabase(async database => string.Join('\n',
        new object[]
        {
            string.Join('|', await database.Expenses.Include(e => e.Shares).OrderBy(e => e.Id)
                .Select(e => $"{e.Id} {e.Amount} {e.Sent} {string.Join(',', e.Shares.Select(s => s.Amount))}").ToListAsync()),
            string.Join('|', await database.Payments.OrderBy(p => p.Id).Select(p => $"{p.Id} {p.Amount} {p.Sent}").ToListAsync()),
            string.Join('|', await database.OpeningBalances.OrderBy(b => b.HoldingId).Select(b => $"{b.HoldingId} {b.Amount}").ToListAsync()),
            string.Join('|', await database.MonthClosings.OrderBy(m => m.Id).Select(m => $"{m.Id} {m.LastDay} {m.At} {m.Reopened}").ToListAsync()),
            string.Join('|', await database.Settings.OrderBy(s => s.Key).Select(s => $"{s.Key} {s.Value}").ToListAsync()),
            database.FundBalance(),
        }));

    private static async Task Toman(SettingsWorld world, HttpClient client)
    {
        await Choose(client, "toman");
        world.Clock.Advance(TimeSpan.FromSeconds(1));
    }

    private static async Task Same(SettingsWorld world, HttpClient client, params string[] addresses)
    {
        foreach (var address in addresses)
        {
            await Same(world, client, () => Get(client, address), address);
        }
    }

    private static async Task Same(
        SettingsWorld world, HttpClient client, Func<Task<string>> read, string name = "a confirmation")
    {
        var rial = Steady(WebUtility.HtmlDecode(await read()));
        await Toman(world, client);
        var toman = Steady(WebUtility.HtmlDecode(await read()));
        await Choose(client, "rial");
        world.Clock.Advance(TimeSpan.FromSeconds(1));

        Assert.Contains("ریال", rial);
        Assert.DoesNotContain("تومان", rial);
        Assert.DoesNotContain("ریال", toman);
        Assert.Equal($"{name}\n{InTomans(rial)}", $"{name}\n{toman}");
    }

    private static string InTomans(string rial)
    {
        // Before its word, before the word of a balance in a list whose heading has the unit, or in a field.
        const string amount = "[۰-۹][۰-۹٬]*";
        var html = Regex.Replace(rial,
            $"(?<![۰-۹٬/])({amount})(?= ریال| بدهکار| بستانکار| تسویه|<span class=\"visually-hidden\"> ریال)",
            match => Tomans(match.Value));
        html = Regex.Replace(html,
            $"(<input id=\"(?:amount|amount-[0-9]+|fund)\"[^>]* value=\")({amount})\"",
            match => $"{match.Groups[1].Value}{Tomans(match.Groups[2].Value)}\"");
        html = Regex.Replace(html, "(<input id=\"(?:amount|amount-[0-9]+|fund)\"[^>]* inputmode=\")numeric\"", "$1decimal\"");
        return html.Replace("name=\"Input.Currency\" value=\"rial\"", "name=\"Input.Currency\" value=\"toman\"")
            .Replace("ریال", "تومان");
    }

    // Written apart from the application: the last digit goes behind the decimal sign.
    private static string Tomans(string rials)
    {
        var digits = rials.Replace("٬", "").PadLeft(2, '۰');
        var (whole, last) = (digits[..^1], digits[^1]);
        for (var at = whole.Length - 3; at > 0; at -= 3)
        {
            whole = whole.Insert(at, "٬");
        }

        return last == '۰' ? whole : $"{whole}٫{last}";
    }

    // Without what is new each time a page is made.
    private static string Steady(string html) => Regex.Replace(html,
        "(name=\"(?:__RequestVerificationToken|Input\\.Token|Input\\.Confirmation|Input\\.Secret)\" value=\")[^\"]*", "$1");

    private static Task<int> UnitId(SettingsWorld world, string number) => world.InDatabase(database =>
        database.Units.Where(unit => unit.Number == number).Select(unit => unit.Id).SingleAsync());

    /// <summary>
    /// Unit 3 rented out since 1405/10/02 and unit 4, both of one owner; unit 5 with a former tenant.
    /// Every kind of entry, with amounts that do not end in a zero.
    /// </summary>
    private static async Task<SettingsWorld> World()
    {
        var world = await SettingsWorld.Create();
        var three = await world.Unit("3");
        var four = await world.Unit("4");
        var five = await world.Unit("5", NextName, Next);
        await world.SaveBalances("98765432",
            (await world.Holding(three, AccountKind.Monthly), "1150003", "owes"),
            (await world.Holding(three, AccountKind.Project), "2000007", "credit"),
            (await world.Holding(five, AccountKind.Monthly), "5", "credit"));
        await world.Change($"/manager/units/{five}/tenant", "1405/09/10", "لیلا ساختگی", Former);
        await world.Change($"/manager/units/{five}/change-tenant", "1405/10/03", noNew: true);
        await world.Change($"/manager/units/{three}/tenant", "1405/10/02", TenantName, Tenant);
        await Expense(world, await Category(world, "آب"), "1234567", "1405/09/20");
        await Expense(world, await Category(world, "سایر"), "7654321", "1405/10/04", kind: "project", paid: true, description: "عایق بام");
        await Expense(world, await Category(world, "تلفن"), "150009", "1405/10/05", unit: four);
        await Expense(world, await Category(world, "نظافت"), "610", "1405/10/05");
        await CancelExpense(world, 4);
        await world.InDatabase(database => database.Expenses.Where(entry => entry.Id == 1)
            .ExecuteUpdateAsync(set => set.SetProperty(entry => entry.Bill, "invented.jpg")));
        var bills = Path.Combine(world.App.DataFolder, "bills");
        Directory.CreateDirectory(bills);
        await File.WriteAllBytesAsync(Path.Combine(bills, "invented.jpg"), [0xFF, 0xD8, 0xFF]);
        await Pay(world, three, "400001", "1405/09/25");
        await Pay(world, four, "33333", "1405/10/05", kind: "project");
        await Cancel(world, await Pay(world, four, "77", "1405/10/05"));
        world.Clock.Advance(TimeSpan.FromSeconds(1));
        return world;
    }
}
