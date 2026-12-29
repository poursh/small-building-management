using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using static BuildingApp.Tests.ResidentHomeTests;

namespace BuildingApp.Tests;

// The month acceptance check of issue 21: an invented Azar 1405 is entered through the screens and the
// balances are compared with ones worked out by hand. No expected number here is worked out by the
// application's code. All names, numbers and amounts are invented. The clock stands at 1405/10/06.
public class AcceptanceMonthTests
{
    private const string Project = "project";

    private static readonly string[] Letters =
        ["الف", "ب", "پ", "ت", "ث", "ج", "چ", "ح", "خ", "د", "ذ", "ر"];

    // Weights: units 1 to 10 have 1, unit 11 has 1.5 and unit 12 has 2.5. Together 14.
    //
    // The expenses of the month, each share rounded down and the rials left over given one each to the
    // first units in unit order:
    //
    //  A  monthly, shared, paid: 1,000,000.  /14 = 71,428.57 -> 71,428; x1.5 -> 107,142; x2.5 -> 178,571.
    //     Sum 10 x 71,428 + 107,142 + 178,571 = 999,993; 7 left -> units 1-7 pay 71,429, units 8-10 71,428.
    //  B  monthly, shared, not paid: 5,000,000.  /14 -> 357,142; x1.5 -> 535,714; x2.5 -> 892,857.
    //     Sum 4,999,991; 9 left -> units 1-9 pay 357,143, unit 10 357,142.
    //  C  project, shared, paid: 100,000,000.  /14 -> 7,142,857; x1.5 -> 10,714,285; x2.5 -> 17,857,142.
    //     Sum 99,999,997; 3 left -> units 1-3 pay 7,142,858, units 4-10 7,142,857.
    //  D  monthly, unit 4 only, not paid: 250,000.
    //  E  project, unit 12 only, paid: 3,000,000.
    //  F  monthly, shared, paid: 9,999,999, then cancelled: counts for nothing.
    //
    // Balance = opening + payments - shares. Unit 3 is rented, so its monthly account is the tenant's.
    private static readonly (long Monthly, long Project)[] Expected =
    [
        // 1: -500,000 + 928,572 - 71,429 - 357,143 = 0;  -10,000,000 - 7,142,858 = -17,142,858
        (0, -17_142_858),
        // 2: 200,000 + 1,000,000 - 71,429 - 357,143 = 771,428;  -7,142,858
        (771_428, -7_142_858),
        // 3: -1,234,567 + 2,000,000 - 71,429 - 357,143 = 336,861;  7,000,000 - 7,142,858 = -142,858
        (336_861, -142_858),
        // 4: -71,429 - 357,143 - 250,000 = -678,572;  2,500,000 - 7,142,857 = -4,642,857
        (-678_572, -4_642_857),
        // 5: -71,429 - 357,143 = -428,572;  7,142,857 - 7,142,857 = 0
        (-428_572, 0),
        // 6: -428,572, the cancelled payment of 400,000 not counted;  -7,142,857
        (-428_572, -7_142_857),
        // 7: -71,429 - 357,143 = -428,572;  -7,142,857
        (-428_572, -7_142_857),
        // 8: -71,428 - 357,143 = -428,571;  -7,142,857
        (-428_571, -7_142_857),
        // 9: the same as 8
        (-428_571, -7_142_857),
        // 10: -71,428 - 357,142 = -428,570;  -7,142,857
        (-428_570, -7_142_857),
        // 11: 600,000 - 107,142 - 535,714 = -42,856;  -10,714,285
        (-42_856, -10_714_285),
        // 12: -178,571 - 892,857 = -1,071,428;  20,000,000 - 17,857,142 - 3,000,000 = -857,142
        (-1_071_428, -857_142),
    ];

    // Payments that count: 928,572 + 1,000,000 + 2,000,000 + 7,000,000 + 600,000 + 7,142,857
    // + 20,000,000 = 38,671,429. Paid expenses: A 1,000,000 + C 100,000,000 + E 3,000,000 = 104,000,000.
    // Fund = 80,000,000 + 38,671,429 - 104,000,000 = 14,671,429.
    private const long Fund = 14_671_429;

    [Fact]
    public async Task An_invented_Azar_1405_gives_the_balances_worked_out_by_hand()
    {
        await using var world = await SettingsWorld.Create();
        var units = await Enter(world);

        var overview = await world.Page("/manager");

        for (var number = 1; number <= 12; number++)
        {
            var (monthly, project) = Expected[number - 1];
            Assert.Equal(
                (number, $"ماهانه {monthly}، عمرانی {project}"),
                (number, Balances(overview, units[number])));
        }

        Assert.Equal(Fund, FundOf(overview));

        // What the people of the rented unit see: each only the account that is theirs.
        var tenant = await Get(await Resident(world, SettingsWorld.Tenant), "/");
        Assert.Equal([336_861L], Cards(tenant));
        var owner = await Get(await Resident(world, Phone(3)), "/");
        Assert.Equal([-142_858L], Cards(owner));
        Assert.Equal(Fund, FundOf(await Get(await Resident(world, Phone(1)), "/building")));
    }

    /// <summary>Enters the month through the screens and answers the unit ids by number.</summary>
    private static async Task<Dictionary<int, int>> Enter(SettingsWorld world)
    {
        var units = new Dictionary<int, int>();
        // The last unit first, so that unit order differs from the order of the ids.
        for (var number = 12; number >= 1; number--)
        {
            var response = await TestApp.Submit(world.Manager, "/manager/units/new", new()
            {
                ["Input.Number"] = number.ToString(),
                ["Input.Weight"] = number switch { 11 => "1.5", 12 => "2.5", _ => "1" },
                ["Input.Name"] = $"مالک نمونه {Letters[number - 1]}",
                ["Input.Phone"] = Phone(number),
                ["Input.Password"] = "first-pass-1",
            });
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            var typed = number.ToString();
            units[number] = await world.InDatabase(database => Task.FromResult(
                database.Units.Single(unit => unit.Number == typed).Id));
        }

        await world.Change($"/manager/units/{units[3]}/tenant", "1405/09/01",
            SettingsWorld.TenantName, SettingsWorld.Tenant);

        async Task<(int, string, string)> Opening(int number, AccountKind kind, string amount, string status) =>
            (await world.Holding(units[number], kind), amount, status);

        var saved = await world.SaveBalances("80000000",
            await Opening(1, AccountKind.Monthly, "500000", "owes"),
            await Opening(1, AccountKind.Project, "10000000", "owes"),
            await Opening(2, AccountKind.Monthly, "200000", "credit"),
            await Opening(3, AccountKind.Monthly, "1234567", "owes"),
            await Opening(4, AccountKind.Project, "2500000", "credit"));
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);

        var water = await Category(world, "آب");
        var cleaning = await Category(world, "نظافت");
        var other = await Category(world, "سایر");
        // Ids 1 to 6 are A to F.
        await Expense(world, water, "1000000", "1405/09/05", paid: true);
        await Expense(world, cleaning, "5000000", "1405/09/10");
        await Expense(world, other, "100000000", "1405/09/12", kind: Project, paid: true);
        await Expense(world, other, "250000", "1405/09/18", unit: units[4]);
        await Expense(world, other, "3000000", "1405/09/20", kind: Project, paid: true, unit: units[12]);
        await Expense(world, cleaning, "9999999", "1405/09/25", paid: true);
        await CancelExpense(world, 6);

        await PaymentWorld.Pay(world, units[1], "928572", "1405/09/15");
        await PaymentWorld.Pay(world, units[2], "1000000", "1405/09/15");
        await PaymentWorld.Pay(world, units[3], "2000000", "1405/09/20");
        await PaymentWorld.Pay(world, units[3], "7000000", "1405/09/20", kind: Project);
        await PaymentWorld.Pay(world, units[11], "600000", "1405/09/22");
        await PaymentWorld.Pay(world, units[5], "7142857", "1405/09/28", kind: Project);
        await PaymentWorld.Pay(world, units[12], "20000000", "1405/09/30", kind: Project);
        await PaymentWorld.Cancel(world, await PaymentWorld.Pay(world, units[6], "400000", "1405/09/30"));

        return units;
    }

    private static string Phone(int number) => $"091200001{number:00}";

    private static async Task<string> Get(HttpClient client, string address)
    {
        var response = await client.GetAsync(address);
        Assert.Equal((address, HttpStatusCode.OK), (address, response.StatusCode));
        return await TestApp.Read(response);
    }

    // A shown balance as a number again: below zero is "owes". Read here, not by the application.
    private static long Signed(string shown)
    {
        var digits = string.Concat(shown.Where(c => c is >= '۰' and <= '۹').Select(c => c - '۰'));
        var amount = long.Parse(digits);
        return shown.Contains("بدهکار") || shown.Contains("کسری") ? -amount : amount;
    }

    private static string Balances(string overview, int unit)
    {
        var card = Regex.Match(overview,
            $"(?s)<a class=\"list-row unit-card\" href=\"/manager/units/{unit}\">.*?</a>").Value;
        return string.Join("، ", Regex.Matches(card,
                "<span class=\"pair\">\\s*<span>(.*?)</span>\\s*<span class=\"whole [a-z]+\">(.*?)</span>")
            .Select(pair => $"{pair.Groups[1].Value} {Signed(pair.Groups[2].Value)}"));
    }

    private static long FundOf(string page)
    {
        var card = Regex.Match(page, "(?s)<section class=\"card fund\".*?</section>").Value;
        var total = Regex.Match(card, "<p class=\"total\"><span class=\"whole\">(.*?)</span>").Groups[1].Value;
        return Signed(card.Contains("کسری") ? total + "کسری" : total);
    }

    private static List<long> Cards(string home) =>
    [
        .. Regex.Matches(home,
                "(?s)<div class=\"card balance\"[^>]*>.*?<p class=\"amount\">(.*?)</p>\\s*<p class=\"status [a-z]+\">(.*?)</p>")
            .Select(card => Signed(card.Groups[1].Value + card.Groups[2].Value)),
    ];
}
