using BuildingApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Persistence;

/// <summary>The fund balance with the three totals that make it up.</summary>
public sealed record FundTotals(long Opening, long Payments, long PaidExpenses, long Balance);

public static class BuildingFund
{
    /// <summary>The balance of the building fund; negative is a deficit.</summary>
    public static long FundBalance(this AppDbContext database) => database.FundTotals().Balance;

    public static FundTotals FundTotals(this AppDbContext database)
    {
        var opening = database.OpeningFund();
        var expenses = database.Expenses.AsNoTracking().Include(expense => expense.Shares).AsEnumerable()
            .Select(expense => expense.ToExpense()).ToList();
        var payments = database.Payments.AsNoTracking().AsEnumerable().Select(payment => payment.ToPayment()).ToList();

        // Each total is the fund of its own entries alone, so that the same ones are left out.
        return new(opening, Money.Fund(0, [], payments), -Money.Fund(0, expenses, []),
            Money.Fund(opening, expenses, payments));
    }
}
