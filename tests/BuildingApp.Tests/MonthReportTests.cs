using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.ReportWorld;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// The figures of the monthly report: docs/design/issue-78/notes.md. All names and amounts are invented.
// The clock of these tests starts at 1405/10/06.
public class MonthReportTests
{
    [Fact]
    public async Task The_worked_example_of_Azar_gives_its_figures_to_all_three_people()
    {
        await using var world = await SettingsWorld.Create();
        var (three, four, seven) = await Azar(world);

        var owner = await Report(world, Owner, three);
        var tenant = await Report(world, Tenant, four);
        var buyer = await Report(world, Next, seven);

        Assert.Equal(
            [
                (AccountKind.Monthly, -1_150_000, 2_210_000, 6, 2_500_000, 2, -860_000),
                (AccountKind.Project, 2_000_000, 1_500_000, 1, 0, 0, 500_000),
            ],
            owner.Accounts.Select(Sum));
        Assert.All(owner.Accounts, account => Assert.True(account is { Theirs: true, Began: null }));
        Assert.Equal([350_000, 640_000, 270_000, 210_000, 1_500_000, 500_000, 240_000], owner.Expenses.Select(row => row.Share));
        Assert.Equal(37_480_000, Total(owner));

        Assert.Equal([(AccountKind.Monthly, 0, 830_000, 3, 1_000_000, 1, 170_000)], tenant.Accounts.Select(Sum));
        Assert.Equal(Day(9, 15), tenant.Accounts[0].Began);
        Assert.Equal([350_000, 270_000, 210_000, null, null, null], tenant.Expenses.Select(row => row.Share));
        Assert.Equal(36_840_000, Total(tenant));

        Assert.False(buyer.AnyTheirs);
        Assert.Equal(2, buyer.Accounts.Count);
        Assert.Equal(tenant.Expenses.Select(row => row.Expense.Id), buyer.Expenses.Select(row => row.Expense.Id));
        Assert.All(buyer.Expenses, row => Assert.Null(row.Share));
    }

    [Fact]
    public async Task The_worked_example_of_Dey_has_the_project_account_and_then_the_old_monthly_one()
    {
        await using var world = await SettingsWorld.Create();
        var five = await Dey(world);

        var report = await Report(world, Owner, five, 10);

        Assert.Equal(
            [
                (AccountKind.Project, 500_000, 1_200_000, 1, 0, 0, -700_000),
                (AccountKind.Monthly, -300_000, 0, 0, 300_000, 1, 0),
            ],
            report.Accounts.Select(Sum));
        Assert.Equal([false, true], report.Accounts.Select(account => account.Of.Old));
        Assert.Equal([null, null, 1_200_000], report.Expenses.Select(row => row.Share));
        Assert.Equal(23_520_000, Total(report));
    }

    // The old account stays on "My account" for ever; a report of a month it has no part in leaves it out.
    [Fact]
    public async Task A_settled_old_account_is_left_out_of_a_month_without_an_entry_only()
    {
        await using var world = await SettingsWorld.Create();
        var five = await Dey(world);
        await Later(world, 30);
        await ClosedWorld.Close(world, 11);

        // Azar: no entry, but something left on it. Dey: settled at the end by a payment. Bahman: nothing.
        Assert.Equal([false, true], await Olds(9));
        Assert.Equal([false, true], await Olds(10));
        Assert.Equal([false], await Olds(11));
        var person = await Person(world, Owner);
        Assert.Contains(await world.InDatabase(database => Task.FromResult(
            database.ListedAccounts(person, database.ResidentUnits(person).Single()))), account => account.Old);

        async Task<IEnumerable<bool>> Olds(int month) =>
            (await Report(world, Owner, five, month)).Accounts.Select(account => account.Of.Old);
    }

    // Owner, tenant from 10 Azar, the owner again from 20 Azar, another tenant from 3 Dey.
    [Fact]
    public async Task Every_report_adds_up_agrees_with_my_account_and_goes_on_from_the_one_before()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/10", TenantName, Tenant);
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/09/20", noNew: true);
        await world.Change($"/manager/units/{unit}/tenant", "1405/10/03", NextName, Next);
        await world.Unit("2", TenantName, Tenant);
        await world.SaveBalances("", (await world.Holding(unit, AccountKind.Monthly), "50", "owes"));
        foreach (var (amount, date) in new[] { ("200", "1405/09/05"), ("400", "1405/09/15"), ("800", "1405/09/25"), ("1600", "1405/10/01"), ("3200", "1405/10/05") })
        {
            await Spend(world, "آب", amount, date);
        }

        await Spend(world, "لابی و محوطه", "6400", "1405/09/15", kind: "project");
        await Spend(world, "سایر", "7", "1405/09/16", unit: unit);
        await Pay(world, unit, "70", "1405/09/22", phone: Owner);
        await Pay(world, unit, "60", "1405/10/02", phone: Owner);
        await Later(world, 60);
        await ClosedWorld.Close(world, 11);

        var ends = new Dictionary<(string, int, AccountKind), long>();
        foreach (var phone in new[] { Owner, Tenant, Next })
        {
            var person = await Person(world, phone);
            var held = await world.InDatabase(database => Task.FromResult(database.ResidentUnits(person)));
            foreach (var (of, month) in held.SelectMany(of => new[] { 9, 10, 11 }.Select(month => (of, month))))
            {
                var report = await Report(world, phone, of.Unit.Id, month);
                var last = new JalaliMonth(1405, month).LastDay.ToDateOnly();
                foreach (var account in report.Accounts)
                {
                    Assert.Equal(account.End, account.Start + account.Paid - account.Charged);
                    var statement = await world.InDatabase(database => Task.FromResult(
                        new UnitLedger(database, of.Unit.Id).StatementOf(person, account.Of.Kind)));
                    var running = statement.Entries.LastOrDefault(
                        entry => (entry.Expense?.Date ?? entry.Payment!.Date) <= last)?.After ?? statement.Opening ?? 0;
                    Assert.Equal(running, account.End);
                    var key = (phone, of.Unit.Id, account.Of.Kind);
                    Assert.Equal(ends.GetValueOrDefault(key, statement.Opening ?? 0), account.Start);
                    ends[key] = account.End;
                }

                Assert.Equal(report.Accounts.Sum(account => account.Charged), report.Expenses.Sum(row => row.Share ?? 0));
            }
        }

        Assert.Equal((-50 - 100 - 400 + 70) - 800 + 60, ends[(Owner, unit, AccountKind.Monthly)]);
    }

    // The tenant left and another came on that day: the owner's period between them has no day.
    [Fact]
    public async Task A_period_without_a_day_does_not_make_the_account_theirs()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world, "1405/09/01");
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/09/20", noNew: true);
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/20", NextName, Next);
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/02", noNew: true);
        await ClosedWorld.Close(world);

        var report = await Report(world, Owner, unit);

        Assert.Equal([(AccountKind.Monthly, false), (AccountKind.Project, true)],
            report.Accounts.Select(account => (account.Of.Kind, account.Theirs)));
    }

    [Theory]
    [InlineData("1405/10/01", true)]
    [InlineData("1405/10/04", true)]
    [InlineData("1405/09/30", false)]
    public async Task An_account_that_began_in_the_month_says_so_also_on_its_first_day(string from, bool began)
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world, from);
        await Later(world, 30);
        await ClosedWorld.Close(world, 10);

        Assert.Equal(began, (await Report(world, Tenant, unit, 10)).Accounts.Single().Began is not null);
    }

    // The records begin on 1 Azar 1405; who held the account then did not begin with it.
    [Fact]
    public async Task Nobody_begins_on_the_day_the_records_begin()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        await ClosedWorld.Close(world);

        Assert.All((await Report(world, Owner, unit)).Accounts,
            account => Assert.True(account is { Theirs: true, Began: null }));
    }

    [Fact]
    public async Task A_report_is_ready_on_the_day_in_Iran_and_updated_when_closed_again()
    {
        await using var world = await SettingsWorld.Create();
        // 1405/10/06, 23:59 in Iran, which is ahead of the stored moment by three and a half hours.
        world.Clock.Advance(TimeSpan.FromMinutes(12 * 60 + 29));
        await ClosedWorld.Close(world);
        Assert.Equal(new(new(1405, 9), Day(10, 6), false), await Ready());

        world.Clock.Advance(TimeSpan.FromMinutes(1));
        await ClosedWorld.Reopen(world);
        await ClosedWorld.Close(world);
        var ready = await Ready();

        Assert.Equal(new(new(1405, 9), Day(10, 7), true), ready);
        Assert.True(ready.IsNew(Day(10, 21)));
        Assert.False(ready.IsNew(Day(10, 22)));

        Task<ReportReady> Ready() => world.InDatabase(database => Task.FromResult(database.ReadyOf(new(1405, 9))));
    }

    private static (AccountKind, long, long, int, long, int, long) Sum(ReportAccount account) => (account.Of.Kind,
        account.Start, account.Charged, account.Shares.Count, account.Paid, account.Payments.Count, account.End);

    private static long Total(MonthReport report) => report.Expenses.Sum(row => row.Expense.Amount);
}
