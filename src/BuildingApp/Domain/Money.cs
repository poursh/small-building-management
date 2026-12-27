namespace BuildingApp.Domain;

/// <summary>
/// The sums of money. Cancelled entries never count. A result that does not fit in a long throws
/// <see cref="OverflowException"/>.
/// </summary>
public static class Money
{
    /// <summary>
    /// Opening balance + payments − shares of one account. Negative means the unit owes. Whether
    /// an expense is paid makes no difference.
    /// </summary>
    /// <remarks>
    /// Entries of other units and of the other kind are left out. Holders are not known here: for
    /// the balance of one holder, pass that holder's opening balance, expenses and payments only.
    /// </remarks>
    public static long Balance(
        Account account, long opening, IEnumerable<Expense> expenses, IEnumerable<Payment> payments)
    {
        var paidIn = payments
            .Where(payment => !payment.Cancelled && payment.Unit == account.Unit && payment.Kind == account.Kind)
            .Select(payment => payment.Amount);
        var charged = expenses
            .Where(expense => !expense.Cancelled && expense.Kind == account.Kind)
            .SelectMany(expense => expense.Split.Shares)
            .Where(share => share.Unit == account.Unit)
            .Select(share => share.Amount);

        return checked((long)(opening + Total(paidIn) - Total(charged)));
    }

    /// <summary>Opening balance + all payments − all paid expenses, of both kinds.</summary>
    public static long Fund(long opening, IEnumerable<Expense> expenses, IEnumerable<Payment> payments)
    {
        var paidIn = payments.Where(payment => !payment.Cancelled).Select(payment => payment.Amount);
        var paidOut = expenses
            .Where(expense => expense.Paid && !expense.Cancelled)
            .Select(expense => expense.Amount);

        return checked((long)(opening + Total(paidIn) - Total(paidOut)));
    }

    // Int128, so that only the final result has to fit in a long.
    private static Int128 Total(IEnumerable<long> amounts) =>
        amounts.Aggregate((Int128)0, (sum, amount) => sum + amount);
}
