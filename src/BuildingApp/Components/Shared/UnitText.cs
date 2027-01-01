using BuildingApp.Domain;

namespace BuildingApp.Components.Shared;

/// <summary>What the screens of the units say.</summary>
public static class UnitText
{
    public const string Numbers = "شماره واحد";
    public const string Weights = "وزن سهم";
    public const string NotSaved = "ذخیره نشد. موارد زیر را درست کنید.";

    public static string Name(string number) => $"واحد {Isolated(Digits.ToPersian(number), number)}";

    /// <summary>
    /// The name for an Excel file, which shows the signs of an isolate as boxes: left-to-right marks, which
    /// it does not show, keep "1-2" together. A Persian name needs none in a right-to-left line.
    /// </summary>
    public static string NameInFile(string number)
    {
        var mark = number.All(char.IsAsciiDigit) || !TypedText.IsLeftToRight(number) ? "" : "\u200E";
        return $"واحد {mark}{Digits.ToPersian(number)}{mark}";
    }

    // In a right-to-left line the parts of "1-2", "B-1" or "1 2" change places. An isolate reads
    // them in one direction: right to left for a Persian name, left to right otherwise. Plain
    // digits and a Persian word need none.
    private static string Isolated(string shown, string number) =>
        number.All(char.IsAsciiDigit) || number.All(c => c == '\u200C' || IsPersian(c))
            ? shown
            : $"{(number.Any(IsPersian) ? '\u2067' : '\u2066')}{shown}\u2069";

    private static bool IsPersian(char c) => c > 'z' && char.IsLetter(c);

    /// <summary>What is wrong with a normalized number by itself, or null.</summary>
    public static string? NumberError(string number) => UnitNumber.Check(number) switch
    {
        NumberProblem.None => null,
        NumberProblem.Missing => "شماره واحد را وارد کنید.",
        NumberProblem.NotAllowed => "فقط حرف، رقم، فاصله و نشانه‌های - / . ( ) پذیرفته می‌شود.",
        NumberProblem.Mixed => "حروف فارسی و لاتین را با هم در یک شماره ننویسید.",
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
