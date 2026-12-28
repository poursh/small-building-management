using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BuildingApp.Domain;

/// <summary>The number or name of a unit, and the order of the units.</summary>
public static partial class UnitNumber
{
    public const int MaxLength = 20;

    private const string HalfSpace = "\u200C";

    /// <summary>
    /// The one spelling a typed number or name is stored and shown in, so that text which looks
    /// the same is the same: composed letters and plain digits (NFKC), Latin digits, no invisible
    /// characters or tatweel, single spaces, Persian yeh and kaf, and no leading zeros on a
    /// number. A half-space is kept only inside a word.
    /// </summary>
    public static string Normalize(string? typed)
    {
        // Composed again after the removal: an invisible character can keep a letter from its mark.
        var composed = Visible(Visible(typed ?? "").Normalize(NormalizationForm.FormKC))
            .Normalize(NormalizationForm.FormKC);
        var letters = TypedText.Normalize(composed)
            .Replace('\u064A', '\u06CC')
            .Replace('\u0649', '\u06CC')
            .Replace('\u0643', '\u06A9')
            // Persian yeh with a hamza above has a letter of its own, which NFKC does not choose.
            .Replace("\u06CC\u0654", "\u0626");
        var halfSpaced = LooseHalfSpaces().Replace(RepeatedHalfSpaces().Replace(letters, HalfSpace), "");
        var text = Spaces().Replace(halfSpaced, " ").Trim();

        return IsNumber(text) ? WithoutLeadingZeros(text) : text;
    }

    /// <summary>
    /// What makes a normalized number or name unique: a half-space and the case of a letter do
    /// not make a second unit.
    /// </summary>
    public static string Key(string number) => number.Replace(HalfSpace, "").ToUpperInvariant();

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

    // Without tatweel and what is not drawn, other than the half-space. Reading by rune also
    // replaces broken surrogates, which cannot be normalized.
    private static string Visible(string text)
    {
        var visible = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            var hidden = rune.Value is 0x0640 or 0x034F or (>= 0xFE00 and <= 0xFE0F)
                // Noncharacters, which cannot be normalized either.
                || (rune.Value & 0xFFFE) == 0xFFFE || rune.Value is >= 0xFDD0 and <= 0xFDEF
                || (rune.Value != HalfSpace[0] && Rune.GetUnicodeCategory(rune) == UnicodeCategory.Format);
            if (!hidden)
            {
                visible.Append(rune.ToString());
            }
        }

        return visible.ToString();
    }

    private static bool IsNumber(string text) => text.Length > 0 && text.All(char.IsAsciiDigit);

    private static string WithoutLeadingZeros(string digits) =>
        digits.TrimStart('0') is { Length: > 0 } rest ? rest : "0";

    [GeneratedRegex("\u200C{2,}")]
    private static partial Regex RepeatedHalfSpaces();

    // At an end, or beside a space or a digit, a half-space changes nothing that is seen.
    [GeneratedRegex(@"(?<![^\s\d])\u200C|\u200C(?![^\s\d])")]
    private static partial Regex LooseHalfSpaces();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
