using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Components.Shared;

/// <summary>An expense that is not paid, as a list names it.</summary>
/// <param name="Unit">The only unit it is for; null when it is for all.</param>
public sealed record UnpaidExpense(
    int Id, string Category, string? Description, JalaliDate Date, AccountKind Kind, string? Unit, long Amount);

public static class UnpaidExpenseList
{
    /// <summary>The expenses that are not paid now, the newest first.</summary>
    /// <param name="through">Only those dated up to this day.</param>
    public static IReadOnlyList<UnpaidExpense> UnpaidExpenses(this AppDbContext database, DateOnly? through = null)
    {
        var expenses = database.Expenses.AsNoTracking().Include(expense => expense.Shares)
            .Where(expense => !expense.Paid && expense.CancelledOn == null && (through == null || expense.Date <= through))
            .OrderByDescending(expense => expense.Date).ThenByDescending(expense => expense.Id)
            .ToList();
        var categories = database.ExpenseCategories.ToDictionary(category => category.Id, category => category.Name);
        var units = database.Units.ToDictionary(unit => unit.Id, unit => unit.Number);

        return
        [
            .. expenses.Select(expense => new UnpaidExpense(
                expense.Id, categories[expense.CategoryId], expense.Description,
                JalaliDate.FromDateOnly(expense.Date), expense.Kind,
                expense.Shares is [{ Weight: null } only] ? UnitText.Name(units[only.UnitId]) : null,
                expense.Amount)),
        ];
    }
}
