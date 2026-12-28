using BuildingApp.Domain;

namespace BuildingApp.Components.Shared;

/// <summary>What the screens of the units say.</summary>
public static class UnitText
{
    public const string Numbers = "شماره واحد";
    public const string Weights = "وزن سهم";

    public static string Name(string number) => $"واحد {Digits.ToPersian(number)}";

    /// <summary>What is wrong with a normalized number by itself, or null.</summary>
    public static string? NumberError(string number) =>
        number.Length == 0 ? "شماره واحد را وارد کنید."
        : number.Length > UnitNumber.MaxLength ? "شماره واحد حداکثر ۲۰ نویسه است."
        : null;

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
