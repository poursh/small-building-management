using BuildingApp.Components.Shared;
using BuildingApp.Domain;
using BuildingApp.Residents;

namespace BuildingApp.Excel;

/// <summary>The accounts of every unit over a closed month, and its expenses. It has no name of a person.</summary>
/// <param name="Accounts">In the order of the units, and in a unit the holder of the last day first.</param>
/// <param name="Expenses">The oldest first.</param>
public sealed record AllUnitsReport(ILookup<AccountKind, AccountRow> Accounts, IReadOnlyList<ExpenseRow> Expenses);

/// <summary>The sheet with the table of all units, for the manager only: docs/design/issue-86/notes.md.</summary>
public sealed class AllUnitsSheet(
    AllUnitsReport report, ReportReady ready, IReadOnlyDictionary<int, string> categories, long fund,
    Currency currency, JalaliDate today) : MonthSheet(ready.Month, categories, fund, currency, today)
{
    /// <summary>The role of someone with what became of it by the end of the month.</summary>
    /// <param name="lastDay">Their last day as owner or tenant, when they had left by then.</param>
    /// <param name="holds">Whether the account was in their name on the last day of the month.</param>
    public static string RoleOf(bool owner, DateOnly? lastDay, bool holds) => lastDay is { } left
        ? $"{PaymentText.Role(owner)} پیشین تا {JalaliDate.FromDateOnly(left)}"
        : Role(owner, old: !holds);

    public Sheet Make()
    {
        var month = ready.Month;
        Add(Title, $"گزارش همه واحدها، {month}");
        var privateLine = Count;
        Add(Private, "خصوصی: مانده همه واحدها در این فایل است. فقط برای مدیر است.");
        Add(Line, $"{ReportText.Ready(ready)} {JalaliDate.FromDateOnly(ready.On)}");
        AddCurrency(withBalances: true);
        Add(Line, $"نقش هر نفر، وضعیت پایان {month} است.");
        var afterLines = Count;

        foreach (var kind in new[] { AccountKind.Monthly, AccountKind.Project })
        {
            AddHeading(kind);
            AddTable("جمع سهم", "پرداخت‌ها", [.. report.Accounts[kind]]);
        }

        AddFund();
        // The heading comes after an empty row, which stays on the page before.
        var expenses = Count + 1;
        AddExpenses(report.Expenses, "پرداخت واحدها", withShares: false);

        // The unit and the role stay in view.
        return Finish($"همه واحدها {month}", privateLine, afterLines, newPage: expenses) with { FixedColumns = 2 };
    }
}
