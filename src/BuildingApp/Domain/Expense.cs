namespace BuildingApp.Domain;

/// <summary>An expense of the building with its stored split.</summary>
public sealed record Expense(
    AccountKind Kind,
    JalaliDate Date,
    ExpenseSplit Split,
    bool Paid = false,
    bool Cancelled = false)
{
    public long Amount => Split.Amount;

    public JalaliMonth Month => Date.YearMonth;
}
