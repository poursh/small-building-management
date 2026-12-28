using System.Text.RegularExpressions;

namespace BuildingApp.Domain;

/// <summary>The number or name of a unit, and the order of the units.</summary>
public static partial class UnitNumber
{
    public const int MaxLength = 20;

    /// <summary>
    /// The one spelling a typed number or name is stored and compared in: Latin digits, single
    /// spaces, Persian yeh and kaf, and no leading zeros on a number.
    /// </summary>
    public static string Normalize(string? typed)
    {
        var text = Spaces().Replace(TypedText.Normalize(typed), " ")
            .Replace('\u064A', '\u06CC')
            .Replace('\u0643', '\u06A9');

        return IsNumber(text) ? WithoutLeadingZeros(text) : text;
    }

    /// <summary>
    /// Unit order, which lists the units and gives out the rials left over from a split: numbers
    /// first, by value, then names in the order the units were added.
    /// </summary>
    public static IReadOnlyList<T> InOrder<T>(IEnumerable<T> units, Func<T, string> number, Func<T, int> id) =>
    [
        .. units
            .OrderBy(unit => !IsNumber(number(unit)))
            // Without leading zeros, the longer number is the larger one; no number is too long.
            .ThenBy(unit => IsNumber(number(unit)) ? number(unit).Length : 0)
            .ThenBy(unit => IsNumber(number(unit)) ? number(unit) : "", StringComparer.Ordinal)
            .ThenBy(id),
    ];

    private static bool IsNumber(string text) => text.Length > 0 && text.All(char.IsAsciiDigit);

    private static string WithoutLeadingZeros(string digits) =>
        digits.TrimStart('0') is { Length: > 0 } rest ? rest : "0";

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
