using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

// The rule of the closed months: one date, the last day of the last closed month
// (docs/design/issue-77/notes.md). All names and amounts are invented.
public class ClosedMonthRuleTests
{
    private static readonly JalaliMonth Azar = new(1405, 9);
    private static readonly JalaliMonth Dey = new(1405, 10);

    [Fact]
    public void Without_a_closed_month_every_day_is_open()
    {
        var closed = new ClosedMonths(null);

        Assert.False(closed.Any);
        Assert.False(closed.Has(Holding.BooksStart));
        Assert.Null(closed.Last);
        Assert.Equal(Azar, closed.Next);
    }

    [Fact]
    public void The_last_day_of_the_last_closed_month_is_closed_and_the_next_day_is_open()
    {
        var closed = new ClosedMonths(Azar.LastDay.ToDateOnly());

        Assert.True(closed.Has(PaymentWorld.Day(9, 30)));
        Assert.False(closed.Has(PaymentWorld.Day(10, 1)));
        Assert.Equal(PaymentWorld.Day(10, 1), closed.FirstOpenDay);
        Assert.Equal((Azar, Dey), (closed.Last, closed.Next));
    }

    [Fact]
    public void The_month_after_the_last_one_of_a_year_is_the_first_of_the_next()
    {
        Assert.Equal(new JalaliMonth(1406, 1), new JalaliMonth(1405, 12).Next);
    }

    [Theory]
    [InlineData(9, 30, new int[0])]
    [InlineData(10, 1, new[] { 9 })]
    [InlineData(10, 30, new[] { 9 })]
    [InlineData(12, 1, new[] { 9, 10, 11 })]
    public void A_month_is_ready_from_the_day_after_its_last_one(int month, int day, int[] ready)
    {
        Assert.Equal(ready, new ClosedMonths(null).Ready(PaymentWorld.Day(month, day)).Select(m => m.Month));
    }

    [Fact]
    public async Task A_month_is_closed_only_once_it_is_over_in_Iran()
    {
        await using var world = await SettingsWorld.Create();
        // 1405/10/01 begins in Iran at 20:30 UTC; the clock starts at 1405/10/06, 8:00 UTC.
        world.Clock.Advance(TimeSpan.FromMinutes(-(5 * 24 * 60 + 11 * 60 + 30 + 1)));

        Assert.Equal(CloseAnswer.Old, await Close(world, Azar, 0));
        Assert.Null(await Through(world));

        world.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(CloseAnswer.Done, await Close(world, Azar, 0));
        Assert.Equal(PaymentWorld.Day(9, 30), await Through(world));
    }

    [Fact]
    public async Task Only_the_next_month_is_closed_and_only_the_last_one_reopened()
    {
        await using var world = await SettingsWorld.Create();
        world.Clock.Advance(TimeSpan.FromDays(60));

        Assert.Equal(CloseAnswer.Old, await Close(world, Dey, 0));
        Assert.False(await Reopen(world, Azar, 0));
        await Close(world, Azar, 0);
        await Close(world, Dey, 0);
        Assert.False(await Reopen(world, Azar, 1));
        Assert.Equal(PaymentWorld.Day(10, 30), await Through(world));

        Assert.True(await Reopen(world, Dey, 1));
        Assert.Equal(PaymentWorld.Day(9, 30), await Through(world));
        Assert.True(await Reopen(world, Azar, 1));
        Assert.Null(await Through(world));
    }

    [Fact]
    public async Task Every_closing_and_reopening_is_kept_with_who_and_when()
    {
        await using var world = await SettingsWorld.Create();
        await Close(world, Azar, 0);
        world.Clock.Advance(TimeSpan.FromHours(1));
        await Reopen(world, Azar, 1);
        await Close(world, Azar, 2);

        var lines = await world.InDatabase(database => database.MonthClosings.OrderBy(line => line.Id).ToListAsync());

        Assert.Equal([false, true, false], lines.Select(line => line.Reopened));
        Assert.All(lines, line => Assert.Equal(PaymentWorld.Day(9, 30), line.LastDay));
        var manager = await PaymentWorld.Person(world, TestApp.Manager);
        Assert.All(lines, line => Assert.Equal(manager, line.By));
        Assert.Equal(TimeSpan.FromHours(1), lines[1].At - lines[0].At);
    }

    [Fact]
    public async Task Sent_twice_it_is_done_once_and_an_old_form_does_nothing()
    {
        await using var world = await SettingsWorld.Create();

        Assert.Equal(CloseAnswer.Done, await Close(world, Azar, 0));
        Assert.Equal(CloseAnswer.Done, await Close(world, Azar, 0));
        Assert.True(await Reopen(world, Azar, 1));
        Assert.True(await Reopen(world, Azar, 1));
        // The close form of before the reopening.
        Assert.Equal(CloseAnswer.Old, await Close(world, Azar, 0));
        Assert.Equal(CloseAnswer.Old, await Close(world, Azar, null));

        Assert.Equal(2, await world.InDatabase(database => database.MonthClosings.CountAsync()));
        Assert.Null(await Through(world));
    }

    [Fact]
    public async Task Two_closings_at_the_same_moment_make_one_line()
    {
        await using var world = await SettingsWorld.Create();

        var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(() => Close(world, Azar, 0))));

        Assert.All(answers, answer => Assert.Equal(CloseAnswer.Done, answer));
        Assert.Equal(1, await world.InDatabase(database => database.MonthClosings.CountAsync()));
    }

    [Fact]
    public async Task A_unit_without_an_owner_prevents_closing()
    {
        await using var world = await SettingsWorld.Create();
        await UnitScreenTests.Seed(world.App, ("7", 1m));

        Assert.Equal(CloseAnswer.NoOwner, await Close(world, Azar, 0));
        Assert.Null(await Through(world));
    }

    [Fact]
    public async Task An_upgraded_data_folder_keeps_its_records_and_starts_with_every_month_open()
    {
        using var folder = new TempFolder();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={Path.Combine(folder.Path, "building.db")}").Options;
        await using (var old = new AppDbContext(options))
        {
            await old.GetService<IMigrator>().MigrateAsync("20261228200756_AddSentValues");
            await old.Database.ExecuteSqlRawAsync("""
                INSERT INTO AspNetUsers (Id, UserName, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
                    VALUES ('invented', '09120000011', 0, 0, 0, 0, 0);
                INSERT INTO People (Id, Name) VALUES ('invented', 'سارا نمونه');
                INSERT INTO Units (Id, Number, Key, Weight, IsEmpty) VALUES (1, '3', '3', 100, 0);
                INSERT INTO Holdings (Id, UnitId, Kind, PersonId, "From", TenantLeft)
                    VALUES (1, 1, 0, 'invented', '2026-11-22', 0), (2, 1, 1, 'invented', '2026-11-22', 0);
                INSERT INTO OpeningBalances (HoldingId, Amount) VALUES (1, -50);
                INSERT INTO Expenses (Id, CategoryId, Kind, Date, Paid, Token)
                    VALUES (1, 1, 0, '2026-12-01', 1, '00000000-0000-0000-0000-000000000001');
                INSERT INTO ExpenseShares (ExpenseId, UnitId, Weight, Amount) VALUES (1, 1, 100, 200);
                INSERT INTO Payments (Id, UnitId, Kind, HoldingId, AsOwner, Date, Amount, Token)
                    VALUES (1, 1, 0, 1, 0, '2026-12-02', 1000, '00000000-0000-0000-0000-000000000002');
                """);
        }

        await using var app = new AppFactory(folder.Path);
        using var scope = app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.False(database.ClosedMonths().Any);
        Assert.Empty(await database.MonthClosings.ToListAsync());
        Assert.Equal(750, new BuildingApp.Residents.UnitLedger(database, 1).Balance("invented", AccountKind.Monthly));
        Assert.Equal(800, database.FundBalance());
        Assert.Equal((1, 1, 2, 1), (await database.Expenses.CountAsync(), await database.Payments.CountAsync(),
            await database.Holdings.CountAsync(), await database.OpeningBalances.CountAsync()));
    }

    private static async Task<CloseAnswer> Close(SettingsWorld world, JalaliMonth month, int? state)
    {
        var manager = await PaymentWorld.Person(world, TestApp.Manager);
        return await world.InDatabase(database => database.CloseMonthAsync(month, state, manager, world.Clock));
    }

    private static async Task<bool> Reopen(SettingsWorld world, JalaliMonth month, int? state)
    {
        var manager = await PaymentWorld.Person(world, TestApp.Manager);
        return await world.InDatabase(database => database.ReopenMonthAsync(month, state, manager, world.Clock));
    }

    private static Task<DateOnly?> Through(SettingsWorld world) =>
        world.InDatabase(database => Task.FromResult(database.ClosedMonths().Through));
}
