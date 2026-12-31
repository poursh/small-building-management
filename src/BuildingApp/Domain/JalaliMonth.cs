using System.Globalization;

namespace BuildingApp.Domain;

/// <summary>A month of a Jalali year.</summary>
public sealed record JalaliMonth
{
    private static readonly string[] Names =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند",
    ];

    public JalaliMonth(int year, int month)
    {
        if (!JalaliDate.Exists(year, month))
        {
            throw new ArgumentOutOfRangeException(nameof(month), $"There is no Jalali month {year}/{month}.");
        }

        Year = year;
        Month = month;
    }

    public int Year { get; }

    public int Month { get; }

    public string Name => Names[Month - 1];

    public JalaliDate FirstDay => new(Year, Month, 1);

    public JalaliDate LastDay => new(Year, Month, new PersianCalendar().GetDaysInMonth(Year, Month));

    /// <summary>The month after this one.</summary>
    public JalaliMonth Next => Month == 12 ? new(Year + 1, 1) : new(Year, Month + 1);

    /// <summary>The month as the interface shows it, such as آذر ۱۴۰۵.</summary>
    public override string ToString() =>
        $"{Name} {Digits.ToPersian(Year.ToString(CultureInfo.InvariantCulture))}";
}
