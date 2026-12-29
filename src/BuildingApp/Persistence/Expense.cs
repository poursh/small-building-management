using BuildingApp.Domain;

namespace BuildingApp.Persistence;

/// <summary>
/// An expense of the building as it is stored. Its amount is what its shares add up to.
/// </summary>
/// <remarks>Named apart from <see cref="Expense"/>, which is what the sums of money work with.</remarks>
public class ExpenseEntry
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public AccountKind Kind { get; set; }

    public DateOnly Date { get; set; }

    public bool Paid { get; set; }

    public string? Description { get; set; }

    /// <summary>The token of the form it was entered in, so that the form saves once.</summary>
    public Guid Token { get; set; }

    /// <summary>
    /// The values of the form as it saved this expense, to tell whether it is sent again with others.
    /// They stay when the expense changes. Null for one saved before they were kept.
    /// </summary>
    public string? Sent { get; set; }

    /// <summary>The fingerprint of the bill file of that form; null when it had none.</summary>
    public string? SentFile { get; set; }

    /// <summary>The day it was cancelled. A cancelled expense counts nowhere and is never removed.</summary>
    public DateOnly? CancelledOn { get; set; }

    /// <summary>The cancelled expense that this one corrects.</summary>
    public int? ReplacesId { get; set; }

    /// <summary>
    /// The name of the bill file in the data folder, made by the application; null without a bill. A
    /// correction keeps the name, so that two expenses can have one file.
    /// </summary>
    public string? Bill { get; set; }

    public List<ExpenseShare> Shares { get; set; } = [];

    public long Amount => Shares.Sum(share => share.Amount);

    /// <summary>The expense as the sums of money take it, with units named by their id.</summary>
    public Expense ToExpense() => new(Kind, JalaliDate.FromDateOnly(Date),
        new ExpenseSplit(Shares.Select(share => new Share(share.UnitId, share.Weight, share.Amount))),
        Paid, CancelledOn is not null);
}

/// <summary>
/// What one unit is charged, worked out when the expense was saved. Who pays it is not kept: it is
/// whoever holds the account of the unit on the date of the expense, as the holdings say now. So a
/// later change of holder with a past date moves the share, and a unit without owner gets one.
/// </summary>
public class ExpenseShare
{
    public int ExpenseId { get; set; }

    public int UnitId { get; set; }

    /// <summary>The weight it was split with; null for an expense of this unit alone.</summary>
    public decimal? Weight { get; set; }

    public long Amount { get; set; }
}
