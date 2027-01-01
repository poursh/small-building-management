using System.Globalization;
using BuildingApp.Domain;
using BuildingApp.Excel;
using BuildingApp.Residents;

namespace BuildingApp.Components.Shared;

/// <summary>What the screens say about the monthly report: docs/design/issue-78/notes.md.</summary>
public static class ReportText
{
    /// <summary>The title while there is no month to name.</summary>
    public const string Title = "گزارش ماهانه";

    /// <summary>Marks the address of a bill that was opened from the report.</summary>
    public const string From = "report";

    public static string TitleOf(JalaliMonth month) => $"گزارش {month}";

    /// <summary>The words before the date the report became what it is.</summary>
    public static string Ready(ReportReady ready) => ready.Updated ? "به‌روز شد:" : "آماده شد:";

    /// <summary>The address of the report of a month, or of the newest, keeping the chosen unit.</summary>
    public static string Page(JalaliMonth? month, string? unit) => "/report" + Query(month, unit);

    /// <summary>The address of the same report as an Excel file.</summary>
    public static string File(JalaliMonth month, string? unit) => ReportDownload.Address + Query(month, unit);

    /// <summary>Says beside the link and in the file that it is private.</summary>
    /// <param name="unit">The unit as <see cref="UnitText.Name"/> has it.</param>
    public static string PrivateFile(string unit) => $"خصوصی: مانده حساب {unit} در این فایل است.";

    public static string FundLabel(JalaliDate today) => $"موجودی صندوق، جمع امروز ({today})";

    public static string FundNote(JalaliMonth month) => $"جمع پایان {month.Name} نیست؛ ثبت‌های پس از آن هم حساب شده است.";

    private static string Query(JalaliMonth? month, string? unit)
    {
        string?[] parts =
        [
            month is null ? null : $"month={ExpenseText.MonthValue(month)}",
            View.Unit(unit) is { } id ? string.Create(CultureInfo.InvariantCulture, $"unit={id}") : null,
        ];
        var query = string.Join('&', parts.OfType<string>());
        return query.Length == 0 ? "" : $"?{query}";
    }

    /// <summary>What the shares did to the balance the month began with.</summary>
    public static string SharesDid(ReportAccount account) =>
        AddsToDebt(account) ? "به بدهی اضافه شد" : "از بستانکاری کم شد";

    /// <summary>What the payments did to the balance the month began with.</summary>
    public static string PaymentsDid(ReportAccount account) =>
        AddsToDebt(account) ? "از بدهی کم شد" : "به بستانکاری اضافه شد";

    /// <summary>Why the word of the balance changed to its opposite; null when it did not.</summary>
    public static string? Crossing(ReportAccount account) =>
        AddsToDebt(account) && account.End > 0 ? "پرداخت‌ها از بدهی بیشتر بود."
        : account.Start > 0 && account.End < 0 ? "سهم‌ها از بستانکاری بیشتر بود."
        : null;

    // A settled account with shares owes them first.
    private static bool AddsToDebt(ReportAccount account) =>
        account.Start < 0 || (account.Start == 0 && account.Charged > 0);
}
