using System.Text.Json;
using BuildingApp.Domain;
using BuildingApp.Persistence;

namespace BuildingApp.Components.Shared;

/// <summary>The fields of an expense as typed, on the form that adds one and the one that corrects one.</summary>
public sealed class ExpenseInput
{
    public const int DescriptionLength = 200;

    public string? Token { get; set; }

    public string? Category { get; set; }

    public string? Kind { get; set; }

    public string? Split { get; set; }

    public string? Unit { get; set; }

    public string? Amount { get; set; }

    public string? Date { get; set; }

    public string? Description { get; set; }

    public bool Paid { get; set; }

    public bool Next { get; set; }

    public AccountKind Account => Kind == "project" ? AccountKind.Project : AccountKind.Monthly;

    public bool OneUnit => Split == "one";

    /// <summary>The fields filled with what is stored.</summary>
    public static ExpenseInput Of(ExpenseEntry expense)
    {
        var one = expense.Shares is [{ Weight: null }];
        return new()
        {
            Category = expense.CategoryId.ToString(),
            Kind = expense.Kind == AccountKind.Project ? "project" : "monthly",
            Split = one ? "one" : "all",
            Unit = one ? expense.Shares[0].UnitId.ToString() : null,
            Amount = Rials.Format(expense.Amount),
            Date = HandoverDate.Show(expense.Date),
            Description = expense.Description,
            Paid = expense.Paid,
        };
    }

    /// <summary>What is typed, read; the values count only when there is no error.</summary>
    public ExpenseValues Read(
        IReadOnlyList<ExpenseCategory> categories, IReadOnlyList<Unit> units, TimeProvider clock)
    {
        var category = categories.SingleOrDefault(category => category.Id.ToString() == Category);
        var unit = OneUnit ? units.SingleOrDefault(unit => unit.Id.ToString() == Unit) : null;
        var amountError = AmountError(Amount, out var amount);
        var dateError = HandoverDate.Read(Date, clock, out var day);
        var description = (Description ?? "").Trim();
        // The field takes no more; only a form not sent by it can be longer.
        description = description[..Math.Min(description.Length, DescriptionLength)];

        return new(
            category?.Id ?? 0, Account, unit?.Id, amount, day, description.Length == 0 ? null : description, Paid,
            new(category is null ? "دسته را انتخاب کنید." : null,
                OneUnit && unit is null ? "واحد را انتخاب کنید." : null,
                amountError, dateError));
    }

    // Answers what is wrong, or null and the amount.
    private static string? AmountError(string? typed, out long amount)
    {
        var text = TypedText.Normalize(typed);
        // The minus sign of a keyboard, the mathematical one and the dash.
        var negative = text is ['-' or '\u2212' or '\u2013', ..];
        var read = Rials.TryParse(negative ? text[1..] : text, out amount);
        return read && (negative || amount == 0) ? "مبلغ باید بیشتر از صفر باشد."
            : read ? null
            : "مبلغ را به ریال و بدون اعشار وارد کنید.";
    }
}

/// <param name="Unit">The id of the unit of an expense of one unit; null when all units share it.</param>
public sealed record ExpenseValues(
    int Category, AccountKind Kind, int? Unit, long Amount, DateOnly Date, string? Description, bool Paid,
    ExpenseErrors Errors)
{
    /// <summary>The values as one text, the same however they were typed.</summary>
    public string Sent => JsonSerializer.Serialize(
        new object?[] { Category, Kind, Unit, Amount, Date, Description, Paid });

    /// <summary>The expense of these values with the given split.</summary>
    public ExpenseEntry Entry(ExpenseSplit split, Guid token) => new()
    {
        CategoryId = Category,
        Kind = Kind,
        Date = Date,
        Paid = Paid,
        Description = Description,
        Token = token,
        Sent = Sent,
        Shares = [.. split.Shares.Select(share =>
            new ExpenseShare { UnitId = share.Unit, Weight = share.Weight, Amount = share.Amount })],
    };
}

public sealed record ExpenseErrors(string? Category, string? Unit, string? Amount, string? Date)
{
    public static readonly ExpenseErrors None = new(null, null, null, null);

    public bool Any => this != None;

    /// <summary>With a day in a closed month as an error too, unless the date is wrong by itself.</summary>
    public ExpenseErrors In(ClosedMonths closed, DateOnly day) =>
        Date is null ? this with { Date = MonthText.DateError(closed, day) } : this;
}
