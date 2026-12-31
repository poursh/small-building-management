using BuildingApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Persistence;

/// <summary>
/// The closed months, which are all months up to one: docs/design/issue-77/notes.md. What is dated in
/// them does not change.
/// </summary>
/// <param name="Through">The last day of the last closed month; null while every month is open.</param>
public sealed record ClosedMonths(DateOnly? Through)
{
    /// <summary>The month the records begin with, the first to be closed.</summary>
    public static readonly JalaliMonth First = JalaliDate.FromDateOnly(Holding.BooksStart).YearMonth;

    public bool Any => Through is not null;

    public JalaliMonth? Last => Through is { } day ? JalaliDate.FromDateOnly(day).YearMonth : null;

    /// <summary>The only month that can be closed now.</summary>
    public JalaliMonth Next => Last?.Next ?? First;

    public DateOnly FirstOpenDay => Through?.AddDays(1) ?? Holding.BooksStart;

    public bool Has(DateOnly day) => day <= Through;

    /// <summary>Every closed month, the newest first.</summary>
    public IReadOnlyList<JalaliMonth> Closed
    {
        get
        {
            var closed = new List<JalaliMonth>();
            for (var month = First; month != Next; month = month.Next)
            {
                closed.Insert(0, month);
            }

            return closed;
        }
    }

    /// <summary>The months that are over and not closed, the next one first.</summary>
    public IReadOnlyList<JalaliMonth> Ready(DateOnly today)
    {
        var ready = new List<JalaliMonth>();
        for (var month = Next; month.LastDay.ToDateOnly() < today; month = month.Next)
        {
            ready.Add(month);
        }

        return ready;
    }
}

public enum CloseAnswer
{
    /// <summary>Closed now, or by the same form sent before.</summary>
    Done,

    /// <summary>The form was made for another state of the months. Nothing was changed.</summary>
    Old,

    /// <summary>A unit has no owner. Nothing was changed.</summary>
    NoOwner,
}

public static class MonthClosings
{
    /// <summary>
    /// The closed months as they are now. A change that depends on them asks inside its own
    /// transaction, which holds the write lock, so that no month is closed between the answer and
    /// the save.
    /// </summary>
    public static ClosedMonths ClosedMonths(this AppDbContext database)
    {
        var last = database.MonthClosings.AsNoTracking().OrderByDescending(line => line.Id).FirstOrDefault();
        if (last is not { Reopened: true })
        {
            return new(last?.LastDay);
        }

        // The last closed month was reopened, so the one before it is the last now.
        var before = JalaliDate.FromDateOnly(last.LastDay).YearMonth.FirstDay.ToDateOnly().AddDays(-1);
        return new(before < Holding.BooksStart ? null : before);
    }

    /// <summary>The units without an owner, which prevent closing, in unit order.</summary>
    public static IReadOnlyList<Unit> UnitsWithoutOwner(this AppDbContext database) => UnitNumber.InOrder(
        database.Units.AsNoTracking().Where(unit => !database.Holdings.Any(holding => holding.UnitId == unit.Id)).ToList(),
        unit => unit.Number, unit => unit.Id);

    /// <summary>What was done with a month, the oldest first.</summary>
    public static IReadOnlyList<MonthClosing> HistoryOf(this AppDbContext database, JalaliMonth month)
    {
        var day = month.LastDay.ToDateOnly();
        return database.MonthClosings.AsNoTracking().Where(line => line.LastDay == day).OrderBy(line => line.Id).ToList();
    }

    /// <summary>Closes the month after the last closed one, once it is over.</summary>
    /// <param name="state">How many lines the month had when the form was shown.</param>
    public static async Task<CloseAnswer> CloseMonthAsync(
        this AppDbContext database, JalaliMonth month, int? state, string by, TimeProvider clock)
    {
        await using var transaction = await database.Database.BeginTransactionAsync();
        var history = database.HistoryOf(month);
        if (WasSent(history, state, reopened: false))
        {
            return CloseAnswer.Done;
        }

        if (history.Count != state || database.ClosedMonths().Next != month
            || month.LastDay.ToDateOnly() >= JalaliDate.Today(clock).ToDateOnly())
        {
            return CloseAnswer.Old;
        }

        if (database.UnitsWithoutOwner().Count > 0)
        {
            return CloseAnswer.NoOwner;
        }

        await database.AddLineAsync(month, reopened: false, by, clock);
        await transaction.CommitAsync();
        return CloseAnswer.Done;
    }

    /// <summary>Opens the last closed month again. False when the form is old; then nothing was changed.</summary>
    /// <param name="state">How many lines the month had when the form was shown.</param>
    public static async Task<bool> ReopenMonthAsync(
        this AppDbContext database, JalaliMonth month, int? state, string by, TimeProvider clock)
    {
        await using var transaction = await database.Database.BeginTransactionAsync();
        var history = database.HistoryOf(month);
        if (WasSent(history, state, reopened: true))
        {
            return true;
        }

        if (history.Count != state || database.ClosedMonths().Last != month)
        {
            return false;
        }

        await database.AddLineAsync(month, reopened: true, by, clock);
        await transaction.CommitAsync();
        return true;
    }

    // Sent twice: what this form asked for is the one thing that was done since it was shown.
    private static bool WasSent(IReadOnlyList<MonthClosing> history, int? state, bool reopened) =>
        history.Count == state + 1 && history[^1].Reopened == reopened;

    private static async Task AddLineAsync(
        this AppDbContext database, JalaliMonth month, bool reopened, string by, TimeProvider clock)
    {
        database.MonthClosings.Add(new MonthClosing
        {
            LastDay = month.LastDay.ToDateOnly(), Reopened = reopened, At = clock.GetUtcNow().UtcDateTime, By = by,
        });
        await database.SaveChangesAsync();
    }
}
