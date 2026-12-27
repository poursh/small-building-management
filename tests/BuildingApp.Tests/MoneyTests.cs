using BuildingApp.Domain;

namespace BuildingApp.Tests;

public class MoneyTests
{
    private static readonly JalaliDate Date = new(1405, 9, 15);
    private static readonly Account Monthly = new(1, AccountKind.Monthly);
    private static readonly Account Project = new(1, AccountKind.Project);

    [Fact]
    public void A_balance_is_the_opening_balance_plus_payments_minus_shares()
    {
        var expenses = new[] { Shared(1_000_000) };
        var payments = new[] { new Payment(1, AccountKind.Monthly, 800_000) };

        Assert.Equal(216_666, Money.Balance(Monthly, -500_000, expenses, payments));
    }

    [Fact]
    public void Other_units_entries_do_not_count()
    {
        var expenses = new[] { OneUnit(2, 500) };
        var payments = new[] { new Payment(2, AccountKind.Monthly, 900) };

        Assert.Equal(100, Money.Balance(Monthly, 100, expenses, payments));
    }

    [Theory]
    [InlineData(AccountKind.Monthly, -300, -1_000)]
    [InlineData(AccountKind.Project, -1_000, -300)]
    public void An_expense_affects_only_accounts_of_its_kind(AccountKind kind, long monthly, long project)
    {
        var expenses = new[] { OneUnit(1, 300, kind), OneUnit(1, 1_000, Other(kind)) };

        Assert.Equal(monthly, Money.Balance(Monthly, 0, expenses, []));
        Assert.Equal(project, Money.Balance(Project, 0, expenses, []));
    }

    [Fact]
    public void A_payment_counts_only_in_the_account_it_names()
    {
        var payments = new[] { new Payment(1, AccountKind.Project, 400) };

        Assert.Equal(0, Money.Balance(Monthly, 0, [], payments));
        Assert.Equal(400, Money.Balance(Project, 0, [], payments));
    }

    [Fact]
    public void Marking_an_expense_paid_does_not_change_a_balance()
    {
        var unpaid = Shared(1_000_000);

        Assert.Equal(
            Money.Balance(Monthly, 0, [unpaid], []),
            Money.Balance(Monthly, 0, [unpaid with { Paid = true }], []));
    }

    // The holder of an account changes over time. Each one is given only their own entries.
    [Fact]
    public void Two_holders_of_one_unit_account_have_separate_balances()
    {
        var handover = new JalaliDate(1405, 10, 1).ToDateOnly();
        var expenses = new[] { OneUnit(1, 300), OneUnit(1, 500) with { Date = new(1405, 10, 2) } };

        var former = expenses.Where(expense => expense.Date.ToDateOnly() < handover);
        var current = expenses.Where(expense => expense.Date.ToDateOnly() >= handover);

        Assert.Equal(-200, Money.Balance(Monthly, 0, former, [new Payment(1, AccountKind.Monthly, 100)]));
        Assert.Equal(-500, Money.Balance(Monthly, 0, current, []));
    }

    [Fact]
    public void The_fund_is_the_opening_balance_plus_all_payments_minus_all_paid_expenses()
    {
        var payments = new[]
        {
            new Payment(1, AccountKind.Monthly, 500_000),
            new Payment(2, AccountKind.Project, 300_000),
        };
        var expenses = new[]
        {
            Shared(1_000_000) with { Paid = true },
            Shared(1_300_000),
        };

        Assert.Equal(9_800_000, Money.Fund(10_000_000, expenses, payments));
    }

    [Fact]
    public void Paid_expenses_of_both_kinds_leave_the_one_fund()
    {
        var expenses = new[]
        {
            OneUnit(1, 100) with { Paid = true },
            OneUnit(2, 200, AccountKind.Project) with { Paid = true },
        };

        Assert.Equal(700, Money.Fund(1_000, expenses, []));
    }

    [Fact]
    public void Cancelled_entries_count_in_neither_a_balance_nor_the_fund()
    {
        var expenses = new[] { OneUnit(1, 300) with { Paid = true, Cancelled = true } };
        var payments = new[] { new Payment(1, AccountKind.Monthly, 800, Cancelled: true) };

        Assert.Equal(50, Money.Balance(Monthly, 50, expenses, payments));
        Assert.Equal(50, Money.Fund(50, expenses, payments));
    }

    [Fact]
    public void A_result_too_large_for_a_long_throws()
    {
        var payments = new[] { new Payment(1, AccountKind.Monthly, 1) };

        Assert.Throws<OverflowException>(() => Money.Balance(Monthly, long.MaxValue, [], payments));
        Assert.Throws<OverflowException>(() => Money.Fund(long.MaxValue, [], payments));
        Assert.Throws<OverflowException>(() => Money.Balance(Monthly, long.MinValue, [OneUnit(1, 1)], []));
        Assert.Throws<OverflowException>(
            () => new ExpenseSplit([new Share(1, 1m, long.MaxValue), new Share(2, 1m, 1)]));
    }

    // Only the result has to fit, so the order of the entries does not matter.
    [Fact]
    public void A_sum_may_pass_the_limit_on_the_way_to_a_result_that_fits()
    {
        var payments = new[] { new Payment(1, AccountKind.Monthly, 10) };

        Assert.Equal(long.MaxValue, Money.Balance(Monthly, long.MaxValue, [OneUnit(1, 10)], payments));
        Assert.Equal(
            long.MaxValue,
            Money.Fund(long.MaxValue, [OneUnit(1, 10) with { Paid = true }], payments));
    }

    [Theory]
    [InlineData(1405, 9, 30, 9)]
    [InlineData(1405, 10, 1, 10)]
    public void An_expense_belongs_to_the_Jalali_month_of_its_date(int year, int month, int day, int expected)
    {
        var expense = OneUnit(1, 1) with { Date = new(year, month, day) };

        Assert.Equal(new JalaliMonth(1405, expected), expense.Month);
    }

    private static AccountKind Other(AccountKind kind) =>
        kind == AccountKind.Monthly ? AccountKind.Project : AccountKind.Monthly;

    private static Expense Shared(long amount) => new(
        AccountKind.Monthly,
        Date,
        ExpenseSplit.Shared(amount, Enumerable.Range(1, 12).ToDictionary(unit => unit, _ => 1m)));

    private static Expense OneUnit(int unit, long amount, AccountKind kind = AccountKind.Monthly) =>
        new(kind, Date, ExpenseSplit.OneUnit(amount, unit));
}
