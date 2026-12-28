using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Residents;

/// <summary>Someone who can have made a payment into an account on a date.</summary>
/// <param name="Holding">Their period of the account that the payment attaches to.</param>
/// <param name="Former">Whether they no longer were on that date what they held the account as.</param>
public sealed record Payer(string Person, int Holding, bool Owner, bool Former);

/// <summary>Who held the accounts of one unit, and what each of them owes or has in credit.</summary>
public sealed class UnitLedger
{
    private readonly int unit;
    private readonly IReadOnlyList<Holding> holdings;
    private readonly UnitHistory history;
    private readonly Dictionary<int, long> opening;
    private readonly IReadOnlyList<Expense> expenses;
    private readonly IReadOnlyList<PaymentEntry> payments;

    public UnitLedger(AppDbContext database, int unit)
    {
        this.unit = unit;
        holdings = database.Holdings.AsNoTracking().Where(holding => holding.UnitId == unit).ToList();
        history = new(holdings);
        opening = (
            from balance in database.OpeningBalances.AsNoTracking()
            join holding in database.Holdings on balance.HoldingId equals holding.Id
            where holding.UnitId == unit
            select balance).ToDictionary(balance => balance.HoldingId, balance => balance.Amount);
        expenses = database.Expenses.AsNoTracking().Include(expense => expense.Shares)
            .Where(expense => expense.CancelledOn == null && expense.Shares.Any(share => share.UnitId == unit))
            .AsEnumerable()
            .Select(expense => expense.ToExpense())
            .ToList();
        payments = database.Payments.AsNoTracking()
            .Where(payment => payment.UnitId == unit && payment.CancelledOn == null)
            .ToList();
    }

    /// <summary>
    /// The holder's own balance of one account: their opening balance and payments, less the shares
    /// of the expenses dated while they held it. Negative means they owe.
    /// </summary>
    public long Balance(string person, AccountKind kind)
    {
        var own = holdings.Where(holding => holding.Kind == kind && holding.PersonId == person)
            .Select(holding => holding.Id).ToHashSet();

        return Money.Balance(
            new Account(unit, kind),
            own.Sum(id => opening.GetValueOrDefault(id)),
            expenses.Where(expense => history.HolderOn(kind, expense.Date.ToDateOnly()) == person),
            payments.Where(payment => payment.HoldingId is { } id && own.Contains(id))
                .Select(payment => payment.ToPayment()));
    }

    /// <summary>
    /// Everyone who had held the account by this day, the holder of the day first. Those who came
    /// later are left out.
    /// </summary>
    public IReadOnlyList<Payer> Payers(AccountKind kind, DateOnly day)
    {
        var holder = history.HolderOn(kind, day);

        return
        [
            .. holdings.Where(holding => holding.Kind == kind && holding.From <= day)
                .GroupBy(holding => holding.PersonId)
                .Select(group => group.MaxBy(holding => holding.From)!)
                .OrderByDescending(holding => holding.PersonId == holder)
                .ThenByDescending(holding => holding.From)
                .Select(holding =>
                {
                    var owner = history.Owned(holding.PersonId, holding.From);
                    var former = owner ? !history.Owned(holding.PersonId, day) : holding.PersonId != holder;
                    return new Payer(holding.PersonId, holding.Id, owner, former);
                }),
        ];
    }

    /// <summary>Who held the account on a day; null before the unit has an owner.</summary>
    public string? HolderOn(AccountKind kind, DateOnly day) => history.HolderOn(kind, day);

    /// <summary>One person as the payer a stored period names.</summary>
    public Payer Recorded(int holdingId, DateOnly day)
    {
        var holding = holdings.Single(holding => holding.Id == holdingId);
        var owner = history.Owned(holding.PersonId, holding.From);
        var former = owner
            ? !history.Owned(holding.PersonId, day)
            : history.HolderOn(holding.Kind, day) != holding.PersonId;

        return new(holding.PersonId, holding.Id, owner, former);
    }
}
