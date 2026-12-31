using BuildingApp.Domain;
using BuildingApp.Persistence;

namespace BuildingApp.Components.Shared;

/// <summary>What the screens say about closed months: docs/design/issue-77/notes.md.</summary>
public static class MonthText
{
    public const string Title = "بستن ماه‌ها";

    public const string List = "/manager/settings/months";

    /// <summary>The words of a link to the months.</summary>
    public const string GoTo = "رفتن به «بستن ماه‌ها»";

    /// <summary>The month of a day, as the interface shows it.</summary>
    public static string Of(DateOnly day) => JalaliDate.FromDateOnly(day).YearMonth.ToString();

    /// <summary>Why a typed date is refused; null on an open day.</summary>
    /// <param name="changed">The first closed day that would change, when it is not the typed one.</param>
    public static string? DateError(ClosedMonths closed, DateOnly day, DateOnly? changed = null) =>
        closed.Has(changed ?? day)
            ? $"{Of(changed ?? day)} بسته است. تاریخ را {HandoverDate.Show(closed.FirstOpenDay)} یا پس از آن بنویسید، یا اول ماه را در «{Title}» بازگشایی کنید."
            : null;

    /// <summary>The help of a date field, which says beforehand from which day a date is taken.</summary>
    /// <param name="usual">The help while no month is closed.</param>
    public static string? DateHelp(ClosedMonths closed, string? usual = null)
    {
        if (!closed.Any)
        {
            return usual;
        }

        var limit = $"{ClosedTo(closed)}؛ از {HandoverDate.Show(closed.FirstOpenDay)} بنویسید.";
        return usual is null ? limit : $"{usual.TrimEnd('.')}. {limit}";
    }

    public static string ClosedTo(ClosedMonths closed) => $"ثبت‌ها تا پایان {closed.Last} بسته است";
}
