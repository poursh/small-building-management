using BuildingApp.Domain;
using BuildingApp.Persistence;

namespace BuildingApp.Tests;

/// <summary>Closes and reopens months of a <see cref="SettingsWorld"/> without the pages.</summary>
internal static class ClosedWorld
{
    /// <summary>Closes every month up to this one of 1405; Azar is the first.</summary>
    public static async Task Close(SettingsWorld world, int through = 9)
    {
        var manager = await PaymentWorld.Person(world, TestApp.Manager);
        while (await Next(world) is { Year: 1405 } month && month.Month <= through)
        {
            Assert.Equal(CloseAnswer.Done, await world.InDatabase(database => database.CloseMonthAsync(
                month, database.HistoryOf(month).Count, manager, world.Clock)));
        }
    }

    /// <summary>Reopens the last closed month.</summary>
    public static async Task Reopen(SettingsWorld world)
    {
        var manager = await PaymentWorld.Person(world, TestApp.Manager);
        Assert.True(await world.InDatabase(database =>
        {
            var month = database.ClosedMonths().Last!;
            return database.ReopenMonthAsync(month, database.HistoryOf(month).Count, manager, world.Clock);
        }));
    }

    private static Task<JalaliMonth> Next(SettingsWorld world) =>
        world.InDatabase(database => Task.FromResult(database.ClosedMonths().Next));
}
