using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Residents;

/// <summary>A side of a move of shares.</summary>
/// <param name="AsOwner">An owner who takes the monthly account from a tenant, or gives it up.</param>
public sealed record Mover(string Name, bool AsOwner);

/// <summary>Shares of expenses that pass from one person to another.</summary>
/// <param name="Kinds">One account of the unit, or both.</param>
/// <param name="From">The first day whose shares move.</param>
/// <param name="Until">The first day after them; null when every later day moves too.</param>
public sealed record ShareMove(
    IReadOnlyList<AccountKind> Kinds, DateOnly From, DateOnly? Until, Mover Giver, Mover Receiver);

public static class ShareMoves
{
    private const string Savepoint = "share-moves";

    /// <summary>
    /// What a change of holder would move: the change is made, looked at and taken back. Call it in
    /// a transaction, and save nothing afterwards with what was read before it.
    /// </summary>
    /// <param name="tenantChange">Whether the change is of the tenant, not of the owner.</param>
    /// <param name="first">A part of the change that moves shares without their being named.</param>
    /// <param name="look">Looks at the records as the change would leave them.</param>
    /// <exception cref="PaymentBlockedException">The change would remove a period with a payment.</exception>
    /// <exception cref="ClosedMonthException">The change would change a closed month.</exception>
    public static async Task<IReadOnlyList<ShareMove>> MovesOfAsync(
        this AppDbContext database, int unit, bool tenantChange, Func<Task> change, Func<Task>? first = null,
        Action? look = null)
    {
        var charged = (
            from share in database.ExpenseShares
            join expense in database.Expenses on share.ExpenseId equals expense.Id
            where share.UnitId == unit && share.Amount > 0 && expense.CancelledOn == null
            select new { expense.Kind, expense.Date })
            .ToList()
            .ToLookup(expense => expense.Kind, expense => expense.Date);
        // With a payment, or a closed month, the change is tried even without shares: it may be refused.
        if (charged.Count == 0 && look is null && !database.ClosedMonths().Any
            && !database.Payments.Any(payment => payment.UnitId == unit && payment.CancelledOn == null))
        {
            return [];
        }

        var transaction = database.Database.CurrentTransaction
            ?? throw new InvalidOperationException("Shares are looked at in a transaction.");
        await transaction.CreateSavepointAsync(Savepoint);
        try
        {
            if (first is not null)
            {
                await first();
            }

            var before = database.Holdings.AsNoTracking().Where(holding => holding.UnitId == unit).ToList();
            await change();
            var after = database.Holdings.AsNoTracking().Where(holding => holding.UnitId == unit).ToList();
            look?.Invoke();

            var (old, changed) = (new UnitHistory(before), new UnitHistory(after));
            var moves = Enum.GetValues<AccountKind>().SelectMany(kind =>
                Periods(kind, before.Concat(after), old, changed)
                    .Where(period => charged[kind].Any(date =>
                        date >= period.From && (period.Until == null || date < period.Until)))
                    .Select(period => (Kind: kind, period.From, period.Until, period.Giver, period.Receiver)));
            var people = database.People.AsNoTracking().ToDictionary(person => person.Id, person => person.Name);

            return
            [
                .. moves.GroupBy(move => (move.From, move.Until, move.Giver, move.Receiver))
                    .OrderBy(group => group.Key.From)
                    .Select(group =>
                    {
                        var (from, until, giver, receiver) = group.Key;
                        Mover Side(string person) =>
                            new(people[person], tenantChange && changed.Owned(person, from));
                        return new ShareMove(
                            [.. group.Select(move => move.Kind)], from, until, Side(giver), Side(receiver));
                    }),
            ];
        }
        finally
        {
            await transaction.RollbackToSavepointAsync(Savepoint);
            database.ChangeTracker.Clear();
        }
    }

    // The longest periods over which an account passes from one same person to another.
    private static List<(DateOnly From, DateOnly? Until, string Giver, string Receiver)> Periods(
        AccountKind kind, IEnumerable<Holding> holdings, UnitHistory old, UnitHistory changed)
    {
        var days = holdings.Where(holding => holding.Kind == kind)
            .SelectMany(holding => new[] { holding.From, holding.Until ?? holding.From })
            .Distinct().Order().ToList();
        var periods = new List<(DateOnly From, DateOnly? Until, string Giver, string Receiver)>();
        for (var i = 0; i < days.Count; i++)
        {
            var (giver, receiver) = (old.HolderOn(kind, days[i]), changed.HolderOn(kind, days[i]));
            if (giver is null || receiver is null || giver == receiver)
            {
                continue;
            }

            DateOnly? until = i + 1 < days.Count ? days[i + 1] : null;
            if (periods is [.., var last] && last.Until == days[i]
                && (last.Giver, last.Receiver) == (giver, receiver))
            {
                periods[^1] = last with { Until = until };
            }
            else
            {
                periods.Add((days[i], until, giver, receiver));
            }
        }

        return periods;
    }
}
