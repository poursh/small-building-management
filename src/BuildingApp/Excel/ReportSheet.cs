using BuildingApp.Components.Shared;
using BuildingApp.Domain;
using BuildingApp.Residents;

namespace BuildingApp.Excel;

/// <summary>
/// The sheet with the monthly report of one unit: docs/design/issue-85/notes.md. It has the figures of the
/// report page.
/// </summary>
public sealed class ReportSheet(
    HeldUnit unit, MonthReport report, ReportReady ready, IReadOnlyDictionary<int, string> categories, long fund,
    Currency currency, JalaliDate today) : MonthSheet(ready.Month, categories, fund, currency, today)
{
    private readonly JalaliMonth month = ready.Month;
    private readonly string name = UnitText.NameInFile(unit.Number);

    public Sheet Make()
    {
        Add(Title, ReportText.TitleOf(month));
        var privateLine = report.AnyTheirs ? Count : (int?)null;
        if (report.AnyTheirs)
        {
            Add(Private, ReportText.PrivateFile(name));
        }

        Add(Line, $"{name} · {ReportText.Ready(ready)} {JalaliDate.FromDateOnly(ready.On)}");
        AddCurrency(withBalances: report.AnyTheirs);
        var afterCurrency = Count;

        if (report.AnyTheirs)
        {
            // The monthly account first, also an old one, which the page has last.
            foreach (var account in report.Accounts.OrderBy(account => account.Of.Kind))
            {
                AddAccount(account);
            }
        }
        else
        {
            Add(Line, $"در {month} {name} به نام شما نبود.");
            Add(Line, "برای همین مانده و سهمی از این ماه ندارید. هزینه‌های ساختمان را در زیر ببینید.");
        }

        AddFund();
        // The page has the newest first. One of a single unit is here only when it is of this one.
        AddExpenses([.. report.Expenses.Reverse().Select(row =>
                new ExpenseRow(row.Expense, row.Expense.Shares is [{ Weight: null }] ? name : null, row.Share))],
            "سهم شما", withShares: report.AnyTheirs);

        return Finish(ReportText.TitleOf(month), privateLine, afterCurrency);
    }

    private void AddAccount(ReportAccount account)
    {
        AddHeading(account.Of.Kind);
        if (account.Began is { } began)
        {
            Add(Line, $"شروع حساب شما در {JalaliDate.FromDateOnly(began)}");
        }

        if (!account.Theirs)
        {
            Add(Line, $"در {month} این حساب به نام شما نبود.");
            return;
        }

        // Only what charged this account: a category used elsewhere in the building is not theirs to know.
        AddTable("جمع سهم شما", "پرداخت‌های شما",
            [new(unit.Number, Role(account.Owner, account.Of.Old), account.Start, account.Shares, account.Paid, account.End)]);
    }
}
