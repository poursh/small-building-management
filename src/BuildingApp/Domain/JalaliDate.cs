using System.Globalization;
using System.Text.RegularExpressions;

namespace BuildingApp.Domain;

/// <summary>A day in the Jalali (Persian) calendar. It cannot hold a day that does not exist.</summary>
public sealed partial record JalaliDate
{
    private static readonly PersianCalendar Calendar = new();

    public JalaliDate(int year, int month, int day)
    {
        if (!Exists(year, month, day))
        {
            throw new ArgumentOutOfRangeException(nameof(day), $"There is no Jalali date {year}/{month}/{day}.");
        }

        Year = year;
        Month = month;
        Day = day;
    }

    public int Year { get; }

    public int Month { get; }

    public int Day { get; }

    /// <summary>The month this date belongs to.</summary>
    public JalaliMonth YearMonth => new(Year, Month);

    public static JalaliDate FromDateOnly(DateOnly date)
    {
        var time = date.ToDateTime(TimeOnly.MinValue);
        return new(Calendar.GetYear(time), Calendar.GetMonth(time), Calendar.GetDayOfMonth(time));
    }

    /// <summary>The date it is now in Iran, whatever time zone the server runs in.</summary>
    public static JalaliDate Today(TimeProvider clock)
    {
        return FromDateOnly(DateOnly.FromDateTime(InIran(clock.GetUtcNow())));
    }

    /// <summary>What the clocks in Iran show at a moment.</summary>
    public static DateTime InIran(DateTimeOffset moment) =>
        TimeZoneInfo.ConvertTime(moment, TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran")).DateTime;

    /// <summary>Reads a typed date such as 1405/10/06, in Persian, Arabic or Latin digits.</summary>
    public static bool TryParse(string? text, out JalaliDate? date)
    {
        date = null;
        var match = Typed().Match(TypedText.Normalize(text));
        if (!match.Success)
        {
            return false;
        }

        var year = Number(match.Groups[1]);
        var month = Number(match.Groups[2]);
        var day = Number(match.Groups[3]);
        if (!Exists(year, month, day))
        {
            return false;
        }

        date = new(year, month, day);
        return true;
    }

    public DateOnly ToDateOnly() => DateOnly.FromDateTime(Calendar.ToDateTime(Year, Month, Day, 0, 0, 0, 0));

    /// <summary>The date as the interface shows it, such as ۱۴۰۵/۱۰/۰۶.</summary>
    public override string ToString() =>
        Digits.ToPersian(string.Create(CultureInfo.InvariantCulture, $"{Year:0000}/{Month:00}/{Day:00}"));

    // The last year of the calendar is incomplete, so it is left out.
    internal static bool Exists(int year, int month) =>
        year >= 1 && year < Calendar.GetYear(Calendar.MaxSupportedDateTime) && month is >= 1 and <= 12;

    private static bool Exists(int year, int month, int day) =>
        Exists(year, month) && day >= 1 && day <= Calendar.GetDaysInMonth(year, month);

    private static int Number(Group group) => int.Parse(group.ValueSpan, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^([0-9]{4})/([0-9]{1,2})/([0-9]{1,2})\z")]
    private static partial Regex Typed();
}
