using System.Globalization;
using System.Text.RegularExpressions;

namespace BuildingApp.Domain;

/// <summary>Why a typed weight is not accepted.</summary>
public enum WeightProblem
{
    None,
    Missing,
    NotANumber,
    NotPositive,
    TooPrecise,
    TooLarge,
}

/// <summary>Reads and shows the weight of a unit: positive, with at most two decimal places.</summary>
public static partial class UnitWeight
{
    public const decimal Max = 9999.99m;

    private const char DecimalSeparator = '\u066B';

    /// <summary>A typed weight, in Persian, Arabic or Latin digits, with ٫ or a point.</summary>
    public static WeightProblem Read(string? typed, out decimal weight)
    {
        weight = 0;
        var text = TypedText.Normalize(typed).Replace(DecimalSeparator, '.').Replace('\u2212', '-');
        if (text.Length == 0)
        {
            return WeightProblem.Missing;
        }

        var match = Number().Match(text);
        if (!match.Success)
        {
            return WeightProblem.NotANumber;
        }

        if (match.Groups["minus"].Success)
        {
            return WeightProblem.NotPositive;
        }

        if (match.Groups["decimals"].Length > 2)
        {
            return WeightProblem.TooPrecise;
        }

        if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            || value > Max)
        {
            return WeightProblem.TooLarge;
        }

        if (value == 0)
        {
            return WeightProblem.NotPositive;
        }

        weight = value;
        return WeightProblem.None;
    }

    /// <summary>A weight with Persian digits and separator, such as ۱٫۵.</summary>
    public static string Format(decimal weight) => Digits.ToPersian(
        weight.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', DecimalSeparator));

    [GeneratedRegex(@"^(?<minus>-)?([0-9]+(\.(?<decimals>[0-9]*))?|\.(?<decimals>[0-9]+))\z")]
    private static partial Regex Number();
}
