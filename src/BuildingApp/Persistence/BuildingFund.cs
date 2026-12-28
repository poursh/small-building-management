using BuildingApp.Domain;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Persistence;

public static class BuildingFund
{
    /// <summary>The balance of the building fund; negative is a deficit.</summary>
    public static long FundBalance(this AppDbContext database) => Money.Fund(
        database.OpeningFund(),
        database.Expenses.AsNoTracking().Include(expense => expense.Shares).AsEnumerable()
            .Select(expense => expense.ToExpense()),
        database.Payments.AsNoTracking().AsEnumerable().Select(payment => payment.ToPayment()));
}
