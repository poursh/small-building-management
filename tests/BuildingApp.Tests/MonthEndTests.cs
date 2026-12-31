using BuildingApp.Domain;
using BuildingApp.Residents;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// Balances at the end of a month: docs/design/issue-77/notes.md. All names, numbers and amounts are
// invented. The clock of these tests stands at 1405/10/06.
public class MonthEndTests
{
    [Fact]
    public async Task The_balance_at_the_end_of_a_month_leaves_out_what_is_dated_later()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        await world.SaveBalances("", (await world.Holding(unit, AccountKind.Monthly), "50", "owes"));
        await Spend(world, "100", "1405/09/30");
        await Spend(world, "1000", "1405/10/01");
        await Pay(world, unit, "30", "1405/09/30");
        await Pay(world, unit, "7000", "1405/10/01");
        var owner = await Person(world, Owner);

        var (end, now) = await world.InDatabase(database =>
        {
            var ledger = new UnitLedger(database, unit);
            return Task.FromResult((ledger.Balance(owner, AccountKind.Monthly, Day(9, 30)),
                ledger.Balance(owner, AccountKind.Monthly)));
        });

        Assert.Equal((-120, 5880), (end, now));
    }

    [Fact]
    public async Task Everyone_who_had_an_account_by_the_day_is_listed_with_what_they_were_then()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Changing(world);
        var (owner, first, second) = (await Person(world, Owner), await Person(world, Tenant), await Person(world, Next));

        var azar = await At(world, unit, Day(9, 30));
        var dey = await At(world, unit, Day(10, 6));

        Assert.Equal(
            [
                new(second, AccountKind.Monthly, Owner: false, LastDay: null, 0),
                new(first, AccountKind.Monthly, Owner: false, LastDay: Day(9, 19), -200),
                new(owner, AccountKind.Monthly, Owner: true, LastDay: null, -100),
                new(owner, AccountKind.Project, Owner: true, LastDay: null, 0),
            ],
            azar);
        // The second tenant has left since, and has a debt of Dey.
        Assert.Contains(new(second, AccountKind.Monthly, Owner: false, LastDay: Day(10, 3), -400), dey);
    }

    [Fact]
    public async Task A_former_owner_is_named_with_their_last_day_as_the_owner()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        await Spend(world, "100", "1405/09/02");
        // Rented first, sold later: the monthly account ended before the ownership.
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/05", TenantName, Tenant);
        await world.Change($"/manager/units/{unit}/change-owner", "1405/09/20", NextName, Next);

        var end = await At(world, unit, Day(9, 30));

        Assert.Contains(new(await Person(world, Owner), AccountKind.Monthly, Owner: true, Day(9, 19), -100), end);
    }

    // One calculation for the check page and the monthly report, and the same as the running balance.
    [Fact]
    public async Task It_is_the_running_balance_after_the_last_entry_of_the_month()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Changing(world);
        await Pay(world, unit, "70", "1405/09/20", phone: Tenant);
        await Pay(world, unit, "60", "1405/10/02", phone: Tenant);

        await world.InDatabase(database =>
        {
            var ledger = new UnitLedger(database, unit);
            foreach (var day in new[] { Day(9, 5), Day(9, 30), Day(10, 6) })
            {
                foreach (var row in ledger.BalancesAt(day))
                {
                    var statement = ledger.StatementOf(row.Person, row.Kind);
                    var last = statement.Entries.LastOrDefault(
                        entry => (entry.Expense?.Date ?? entry.Payment!.Date) <= day);
                    Assert.Equal(last?.After ?? statement.Opening ?? 0, row.Balance);
                }
            }

            return Task.FromResult(true);
        });
    }

    // The owner, a tenant from 10 Azar to 19 Azar, another to 3 Dey, and an expense in each period.
    private static async Task<int> Changing(SettingsWorld world)
    {
        var unit = await world.Unit("1");
        await Spend(world, "100", "1405/09/05");
        await Spend(world, "200", "1405/09/15");
        await Spend(world, "400", "1405/10/02");
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/10", TenantName, Tenant);
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/09/20", NextName, Next);
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/04", noNew: true);
        return unit;
    }

    private static Task Spend(SettingsWorld world, string amount, string date) =>
        ExpenseScreenTests.Save(world, ExpenseScreenTests.Fields(amount, date));

    private static Task<IReadOnlyList<DatedBalance>> At(SettingsWorld world, int unit, DateOnly day) =>
        world.InDatabase(database => Task.FromResult(new UnitLedger(database, unit).BalancesAt(day)));
}
