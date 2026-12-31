using System.Data.Common;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

/// <summary>
/// Saves two forms of a <see cref="SettingsWorld"/> at the same instant, in the same order every time: the
/// first has the write lock and has written everything but is not saved yet, while the second has read the
/// old records and waits for the lock.
/// </summary>
internal sealed class SameInstant : DbTransactionInterceptor
{
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(30);

    private TaskCompletionSource? written;
    private TaskCompletionSource? waiting;

    public void AddTo(IServiceCollection services) =>
        services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(this));

    public async Task<(HttpResponseMessage First, HttpResponseMessage Second)> Save(
        Func<Task<HttpResponseMessage>> first, Func<Task<HttpResponseMessage>> second)
    {
        waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);
        written = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var saving = Task.Run(first);
        await written.Task.WaitAsync(Longest);
        var other = Task.Run(second);
        await waiting.Task.WaitAsync(Longest);
        return (await saving, await other);
    }

    public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
        DbTransaction transaction, TransactionEventData eventData, InterceptionResult result,
        CancellationToken cancellationToken = default)
    {
        if (written?.TrySetResult() == true)
        {
            await waiting!.Task.WaitAsync(Longest, cancellationToken);
        }

        return result;
    }

    public override ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
        DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result,
        CancellationToken cancellationToken = default)
    {
        if (written?.Task.IsCompleted == true)
        {
            waiting!.TrySetResult();
        }

        return new(result);
    }
}

/// <summary>Makes a change between the reading of the holdings and of the people, whichever is read first.</summary>
internal sealed class BetweenReads : DbCommandInterceptor
{
    private Func<Task>? change;
    private bool readOne;

    public void AddTo(IServiceCollection services) =>
        services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(this));

    /// <summary>Waits for the next request that reads both.</summary>
    public void Make(Func<Task> next) => (change, readOne) = (next, false);

    /// <summary>Whether the change was made.</summary>
    public bool Made { get; private set; }

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        if (change is { } next && (command.CommandText.Contains("FROM \"Holdings\"", StringComparison.Ordinal)
            || command.CommandText.Contains("FROM \"People\"", StringComparison.Ordinal)))
        {
            if (readOne)
            {
                change = null;
                Task.Run(next).GetAwaiter().GetResult();
                Made = true;
            }

            readOne = true;
        }

        return result;
    }
}
