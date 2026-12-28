using BuildingApp.Domain;

namespace BuildingApp.Components.Shared;

/// <summary>What the screens of the units say.</summary>
public static class UnitText
{
    public const string Numbers = "شماره واحد";
    public const string Weights = "وزن سهم";

    public static string Name(string number) => $"واحد {Isolated(Digits.ToPersian(number), number)}";

    // In a right-to-left line the parts of "1-2", "B-1" or "1 2" change places. An isolate reads
    // them in their own direction. Plain digits and a Persian word need none.
    private static string Isolated(string shown, string number) =>
        number.All(char.IsAsciiDigit) || number.All(c => c == '\u200C' || (c > 'z' && char.IsLetter(c)))
            ? shown
            : $"\u2068{shown}\u2069";

    /// <summary>What is wrong with a normalized number by itself, or null.</summary>
    public static string? NumberError(string number) => UnitNumber.Check(number) switch
    {
        NumberProblem.None => null,
        NumberProblem.Missing => "شماره واحد را وارد کنید.",
        NumberProblem.NotAllowed => "فقط حرف، رقم، فاصله و نشانه‌های - / . ( ) پذیرفته می‌شود.",
        _ => "شماره واحد حداکثر ۲۰ نویسه است.",
    };

    public static string Taken(string number) => $"{Name(number)} قبلاً ثبت شده است.";

    public static string? WeightError(WeightProblem problem) => problem switch
    {
        WeightProblem.None => null,
        WeightProblem.Missing => "وزن را وارد کنید.",
        WeightProblem.NotANumber => "وزن را با رقم بنویسید.",
        WeightProblem.NotPositive => "وزن باید بیشتر از صفر باشد.",
        WeightProblem.TooPrecise => "حداکثر دو رقم اعشار.",
        _ => "وزن حداکثر ۹٬۹۹۹٫۹۹ است.",
    };
}
