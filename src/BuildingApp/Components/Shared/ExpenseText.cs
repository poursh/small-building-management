using System.Globalization;
using BuildingApp.Domain;

namespace BuildingApp.Components.Shared;

/// <summary>What the screens say about expenses: docs/design/issue-12/notes.md.</summary>
public static class ExpenseText
{
    public const string List = "/manager/expenses";

    public const string New = "/manager/expenses/new";

    public static string Kind(AccountKind kind) => kind == AccountKind.Monthly ? "ماهانه" : "عمرانی";

    public static string Amount(long amount) => $"{Rials.Format(amount)} ریال";

    public static string Status(bool paid) => paid ? "پرداخت‌شده" : "پرداخت‌نشده";

    /// <summary>The word of a cancelled expense, shown after a ✕ that is not read out.</summary>
    public const string Cancelled = "لغوشده";

    /// <summary>A month as it is written in the address of the list.</summary>
    public static string MonthValue(JalaliMonth month) =>
        string.Create(CultureInfo.InvariantCulture, $"{month.Year:0000}-{month.Month:00}");

    public static string ListOf(JalaliMonth month) => $"{List}?month={MonthValue(month)}";
}
