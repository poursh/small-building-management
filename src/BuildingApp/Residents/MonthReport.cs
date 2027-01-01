using BuildingApp.Domain;
using BuildingApp.Persistence;

namespace BuildingApp.Residents;

/// <summary>One account of a unit over a closed month, as its holder reads it.</summary>
/// <param name="Theirs">
/// Whether the account was in their name on a day of the month, or something of theirs was on it.
/// Without it there are no figures to show.
/// </param>
/// <param name="Began">The day of the month on which they first held it, with nothing on it before.</param>
/// <param name="Start">Their balance at the end of the month before; negative means they owe.</param>
/// <param name="Shares">The expenses of the month that charged them.</param>
/// <param name="Payments">Their payments of the month.</param>
/// <param name="End">Their balance at the end of the month.</param>
public sealed record ReportAccount(
    SeenAccount Of, bool Theirs, DateOnly? Began, long Start,
    IReadOnlyList<LedgerEntry> Shares, IReadOnlyList<LedgerEntry> Payments, long End)
{
    /// <summary>Whether they held it as the owner of the unit, not as its tenant, at the end of the month.</summary>
    public required bool Owner { get; init; }

    public long Charged => Shares.Sum(entry => entry.Amount);

    public long Paid => Payments.Sum(entry => entry.Amount);
}

/// <summary>An expense of the month, and what it charged the accounts of the report; null when nothing.</summary>
public sealed record ReportExpense(ExpenseEntry Expense, long? Share);

/// <summary>What the report of a closed month says about one unit: docs/design/issue-78/notes.md.</summary>
public sealed record MonthReport(IReadOnlyList<ReportAccount> Accounts, IReadOnlyList<ReportExpense> Expenses)
{
    public bool AnyTheirs => Accounts.Any(account => account.Theirs);
}

/// <summary>When the report of a month became what it is now.</summary>
/// <param name="On">The day of the last closing, in Iran.</param>
/// <param name="Updated">The month was closed before, reopened and closed again.</param>
public sealed record ReportReady(JalaliMonth Month, DateOnly On, bool Updated)
{
    private const int DaysNew = 14;

    public bool IsNew(DateOnly today) => today.DayNumber - On.DayNumber <= DaysNew;
}

/// <summary>
/// The reports are calculated and not stored: a closed month does not change. Read one inside
/// <see cref="ReadTogether"/>, with the closed months, so that all of it is from one moment.
/// </summary>
public static class MonthReports
{
    /// <summary>
    /// The accounts are those of "My account", the old one last, and the expenses those of the building
    /// screen, newest first. The shares of the expenses add up to those of the accounts.
    /// </summary>
    public static MonthReport ReportOf(this AppDbContext database, string person, ResidentUnit unit, JalaliMonth month)
    {
        var (first, last) = (month.FirstDay.ToDateOnly(), month.LastDay.ToDateOnly());
        var ledger = new UnitLedger(database, unit.Unit.Id);
        var history = database.HistoryOf(unit.Unit.Id);

        List<ReportAccount> accounts =
        [
            .. database.ListedAccounts(person, unit).OrderBy(account => account.Old).Select(Read)
                // The old account stays on "My account" when it is settled; here it would only be zeros.
                .Where(account => account is not { Of.Old: true, Start: 0, End: 0, Shares: [], Payments: [] }),
        ];
        var shares = accounts.SelectMany(account => account.Shares).ToDictionary(entry => entry.Expense!.Id, entry => entry.Amount);

        return new(accounts,
        [
            .. database.ListedExpenses(person, unit.Unit.Id)
                .Where(expense => expense.Date >= first && expense.Date <= last)
                .Select(expense => new ReportExpense(expense, shares.TryGetValue(expense.Id, out var share) ? share : null)),
        ]);

        ReportAccount Read(SeenAccount account)
        {
            var entries = ledger.StatementOf(person, account.Kind).Entries
                .Where(entry => (entry.Expense?.Date ?? entry.Payment!.Date) is var date && date >= first && date <= last)
                .ToList();
            var start = ledger.Balance(person, account.Kind, first.AddDays(-1));
            // A period that ended on the day it began had no day.
            var held = (account.Kind == AccountKind.Monthly ? history.Monthly : history.Project)
                .Where(holding => holding.PersonId == person && (holding.Until is null || holding.Until > holding.From))
                .ToList();
            var theirs = start != 0 || entries.Count > 0
                || held.Any(holding => holding.From <= last && (holding.Until is null || holding.Until > first));
            var latest = held.Where(holding => holding.From <= last).MaxBy(holding => holding.From);
            DateOnly? came = held.Count == 0 ? null : held.Min(holding => holding.From);

            return new(account, theirs,
                start == 0 && came > Holding.BooksStart && came >= first && came <= last ? came : null,
                start,
                [.. entries.Where(entry => entry.Expense is not null)],
                [.. entries.Where(entry => entry.Payment is not null)],
                ledger.Balance(person, account.Kind, last))
            {
                Owner = latest is null ? unit.Unit.Owner : history.HeldAsOwner(latest, last),
            };
        }
    }

    /// <summary>When the report of a closed month became what it is now.</summary>
    public static ReportReady ReadyOf(this AppDbContext database, JalaliMonth month)
    {
        var history = database.HistoryOf(month);
        var at = new DateTimeOffset(DateTime.SpecifyKind(history[^1].At, DateTimeKind.Utc));

        return new(month, DateOnly.FromDateTime(JalaliDate.InIran(at)), history.Count(line => !line.Reopened) > 1);
    }
}
