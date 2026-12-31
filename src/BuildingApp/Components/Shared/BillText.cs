namespace BuildingApp.Components.Shared;

/// <summary>What the screens say about bills: docs/design/issue-14/notes.md.</summary>
public static class BillText
{
    public const string Types = "JPG، PNG یا PDF، حداکثر ۵ مگابایت.";

    public const string Optional = "فایل قبض (اختیاری)";

    public const string Choose = "انتخاب فایل";

    /// <summary>A browser cannot keep a chosen file over a form that comes back.</summary>
    public const string Again = "فایل را دوباره انتخاب کنید.";

    public const string FormRefused = "هزینه ذخیره نشد. موارد زیر را درست کنید.";

    public static string Page(int expense) => $"{ExpenseText.List}/{expense}/bill";

    /// <summary>The bill page of a resident, keeping the unit they have chosen and the page they came from.</summary>
    public static string ResidentPage(int expense, string? unit, bool fromReport = false)
    {
        var page = View.Unit(unit) is { } id ? $"/building/bill/{expense}?unit={id}" : $"/building/bill/{expense}";
        return fromReport ? $"{page}{(page.Contains('?') ? '&' : '?')}from={ReportText.From}" : page;
    }
}
