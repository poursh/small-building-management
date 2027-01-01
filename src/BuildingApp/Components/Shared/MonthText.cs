using System.Globalization;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;

namespace BuildingApp.Components.Shared;

/// <summary>What the screens say about closed months: docs/design/issue-77/notes.md.</summary>
public static partial class MonthText
{
    public const string Title = "بستن ماه‌ها";

    public const string List = "/manager/settings/months";

    /// <summary>The words of a link to the months.</summary>
    public const string GoTo = "رفتن به «بستن ماه‌ها»";

    /// <summary>The months page, saying that an old form changed nothing.</summary>
    public const string OldForm = $"{List}?old=true";

    public const string NoneToClose = "هنوز ماهی برای بستن نیست";

    public static string Close(JalaliMonth month) => $"{List}/{ExpenseText.MonthValue(month)}/close";

    public static string Reopen(JalaliMonth month) => $"{List}/{ExpenseText.MonthValue(month)}/reopen";

    /// <summary>The table of all units as an Excel file.</summary>
    public static string File(JalaliMonth month) => FilePattern.Replace("{month}", ExpenseText.MonthValue(month));

    public const string FilePattern = $"{List}/{{month}}/file";

    public static string IsReady(JalaliMonth month) => $"{month} آماده بستن است";

    public static string SeveralReady(int count) =>
        $"{Digits.ToPersian($"{count}")} ماه آماده بستن است. ماه‌ها به ترتیب بسته می‌شوند.";

    /// <summary>The month of an address, written as 1405-09; null when it is none.</summary>
    public static JalaliMonth? Read(string address)
    {
        var match = Written().Match(address);
        return match.Success
            && JalaliDate.TryParse($"{match.Groups[1].Value}/{match.Groups[2].Value}/01", out var first)
                ? first!.YearMonth
                : null;
    }

    /// <summary>The state a form was shown for; null when it is not one.</summary>
    public static int? ReadState(string? sent) =>
        int.TryParse(sent, NumberStyles.None, CultureInfo.InvariantCulture, out var state) ? state : null;

    /// <summary>A stored moment as the day and time in Iran.</summary>
    public static string Moment(DateTime utc)
    {
        var iran = JalaliDate.InIran(new(DateTime.SpecifyKind(utc, DateTimeKind.Utc)));
        var time = Digits.ToPersian(iran.ToString("HH:mm", CultureInfo.InvariantCulture));
        return $"{HandoverDate.Show(DateOnly.FromDateTime(iran))} ساعت {time}";
    }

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

    [GeneratedRegex(@"^([0-9]{4})-([0-9]{2})\z")]
    private static partial Regex Written();
}
