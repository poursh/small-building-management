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

    /// <summary>
    /// Closes Azar 1405 while a form is being saved: the form has read the months and waits for the
    /// write lock.
    /// </summary>
    public static async Task<HttpResponseMessage> CloseDuring(
        SettingsWorld world, Func<Task<HttpResponseMessage>> send)
    {
        var manager = await PaymentWorld.Person(world, TestApp.Manager);
        Task<HttpResponseMessage> sending = null!;
        await world.InDatabase(async database =>
        {
            await using var transaction = await database.Database.BeginTransactionAsync();
            database.MonthClosings.Add(new MonthClosing { LastDay = PaymentWorld.Day(9, 30), By = manager });
            await database.SaveChangesAsync();
            sending = Task.Run(send);
            await Task.Delay(700);
            Assert.False(sending.IsCompleted);
            await transaction.CommitAsync();
            return true;
        });
        return await sending;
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
