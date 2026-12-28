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

    public List<ExpenseShare> Shares { get; set; } = [];

    public long Amount => Shares.Sum(share => share.Amount);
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
