using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Residents;

/// <summary>An account of a unit that a resident sees, with their own balance on it.</summary>
/// <param name="Old">
/// The monthly account of an owner whose unit is rented: what was left from before the tenant came.
/// </param>
public sealed record SeenAccount(AccountKind Kind, long Balance, bool Old);

/// <summary>A unit a person holds an account of now, and what they see of it.</summary>
/// <param name="Rented">Someone else than the owner holds the monthly account.</param>
public sealed record ResidentUnit(HeldUnit Unit, bool Rented, IReadOnlyList<SeenAccount> Accounts);

/// <summary>What a resident may see: docs/design/issue-16/notes.md.</summary>
public static class ResidentAccess
{
    /// <summary>
    /// The units of a person, in unit order, with the accounts they see on each: the monthly account
    /// for a tenant; the project account for the owner of a rented unit, with the monthly one only
    /// while something is left on it; both for any other owner. A unit that is not here is not theirs.
    /// </summary>
    public static IReadOnlyList<ResidentUnit> ResidentUnits(this AppDbContext database, string person) =>
    [
        .. database.HeldUnits(person).Select(unit =>
        {
            var history = database.HistoryOf(unit.Id);
            var ledger = new UnitLedger(database, unit.Id);
            var rented = history.Current(AccountKind.Monthly).PersonId != history.Owner;
            SeenAccount Own(AccountKind kind, bool old = false) => new(kind, ledger.Balance(person, kind), old);

            List<SeenAccount> accounts = !unit.Owner ? [Own(AccountKind.Monthly)]
                : !rented ? [Own(AccountKind.Monthly), Own(AccountKind.Project)]
                : [Own(AccountKind.Project)];
            if (unit.Owner && rented && Own(AccountKind.Monthly, old: true) is { Balance: not 0 } left)
            {
                accounts.Add(left);
            }

            return new ResidentUnit(unit, rented, accounts);
        }),
    ];

    /// <summary>
    /// The accounts of one of their units that have a list of entries: those they see, and for the
    /// owner of a rented unit also an old monthly account that is settled but has entries. In the
    /// order monthly, project.
    /// </summary>
    public static IReadOnlyList<SeenAccount> ListedAccounts(
        this AppDbContext database, string person, ResidentUnit unit)
    {
        var accounts = unit.Accounts.ToList();
        if (unit.Unit.Owner && unit.Rented && !accounts.Any(account => account.Old)
            && new UnitLedger(database, unit.Unit.Id).StatementOf(person, AccountKind.Monthly)
                is { Opening: not null } or { Entries.Count: > 0 })
        {
            accounts.Add(new(AccountKind.Monthly, 0, Old: true));
        }

        return [.. accounts.OrderBy(account => account.Kind != AccountKind.Monthly)];
    }

    /// <summary>
    /// Which expenses a person sees as a resident, on the list and as a bill: every one that is not
    /// cancelled, but one of a single unit only when they are a resident of that unit now and were one
    /// on its date, holding either account. The expenses asked about need their shares.
    /// </summary>
    public static Func<ExpenseEntry, bool> ExpensesSeenBy(this AppDbContext database, string person)
    {
        var held = database.Holdings.AsNoTracking().Where(holding => holding.PersonId == person).ToList();

        return expense =>
        {
            if (expense.CancelledOn is not null)
            {
                return false;
            }

            if (expense.Shares is not [{ Weight: null } only])
            {
                return true;
            }

            var of = held.Where(holding => holding.UnitId == only.UnitId).ToList();
            return of.Any(holding => holding.Until == null)
                && of.Any(holding => holding.From <= expense.Date
                    && (holding.Until == null || expense.Date < holding.Until));
        };
    }

    /// <summary>
    /// The expenses a person sees on the screens of one of their units, newest first: those of
    /// <see cref="ExpensesSeenBy"/>, with the expenses of a single unit only for this one.
    /// </summary>
    public static IReadOnlyList<ExpenseEntry> ListedExpenses(this AppDbContext database, string person, int unit)
    {
        var seen = database.ExpensesSeenBy(person);

        return
        [
            .. database.Expenses.AsNoTracking().Include(expense => expense.Shares)
                .OrderByDescending(expense => expense.Date).ThenByDescending(expense => expense.Id)
                .AsEnumerable()
                .Where(expense => seen(expense)
                    && (expense.Shares is not [{ Weight: null } only] || only.UnitId == unit)),
        ];
    }
}
