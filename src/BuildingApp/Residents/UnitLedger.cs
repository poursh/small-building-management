using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Residents;

/// <summary>Someone who can have made a payment into an account on a date.</summary>
/// <param name="Holding">Their period of the account that the payment attaches to.</param>
/// <param name="Former">Whether they no longer were on that date what they held the account as.</param>
public sealed record Payer(string Person, int Holding, bool Owner, bool Former);

/// <summary>A former holder with one of their accounts and its balance, or with neither.</summary>
public sealed record FormerRow(FormerHolder Former, AccountKind? Account, long? Balance);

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
    /// of the expenses dated while they held it. Negative means they owe. With no person, on a unit
    /// without an owner, it is the shares that wait for one.
    /// </summary>
    public long Balance(string? person, AccountKind kind)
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
    /// A row for each account of a former holder, with what that person has in it. A balance that
    /// the unit already shows for its owner or tenant, or a row above, is not said again; a former
    /// holder with no other account gets one row without any.
    /// </summary>
    public IReadOnlyList<FormerRow> FormerRows(UnitResidents residents, IReadOnlyList<FormerHolder> formers)
    {
        var shown = new HashSet<(string, AccountKind)>();
        if (residents.Owner is { } owner)
        {
            shown.Add((owner.Id, AccountKind.Project));
            // With a tenant, the monthly account is the owner's only for what is left from before.
            if (residents.Tenant is null || Balance(owner.Id, AccountKind.Monthly) != 0)
            {
                shown.Add((owner.Id, AccountKind.Monthly));
            }
        }

        if (residents.Tenant is { } tenant)
        {
            shown.Add((tenant.Id, AccountKind.Monthly));
        }

        var rows = new List<FormerRow>();
        foreach (var former in formers)
        {
            var own = former.Accounts.Where(account => shown.Add((former.Person, account))).ToList();
            rows.AddRange(own.Count == 0
                ? [new FormerRow(former, null, null)]
                : own.Select(account => new FormerRow(former, account, Balance(former.Person, account))));
        }

        return rows;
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
                .Select(holding => As(holding, day)),
        ];
    }

    /// <summary>Who held the account on a day; null before the unit has an owner.</summary>
    public string? HolderOn(AccountKind kind, DateOnly day) => history.HolderOn(kind, day);

    /// <summary>One person as the payer a stored period names.</summary>
    public Payer Recorded(int holdingId, DateOnly day) =>
        As(holdings.Single(holding => holding.Id == holdingId), day);

    private Payer As(Holding holding, DateOnly day)
    {
        var owner = history.HeldAsOwner(holding, day);
        var former = owner
            ? !history.Owned(holding.PersonId, day)
            : history.HolderOn(holding.Kind, day) != holding.PersonId;

        return new(holding.PersonId, holding.Id, owner, former);
    }
}
