using System.Text;
using System.Text.RegularExpressions;

namespace BuildingApp.Domain;

/// <summary>Why a typed number or name of a unit is not accepted.</summary>
public enum NumberProblem
{
    None,
    Missing,
    NotAllowed,
    Mixed,
    TooLong,
}

/// <summary>The number or name of a unit, and the order of the units.</summary>
public static partial class UnitNumber
{
    public const int MaxLength = 20;



    private const string HalfSpace = "\u200C";

    // Written out, so that nothing unseen gets in with a Unicode category. ي, ك and ى are not
    // here: they are folded to the Persian letters first.
    private const string PersianLetters = "ءآأإؤئابپتثجچحخدذرزژسشصضطظعغفقکگلمنوهةی";
    private const string LatinLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    private const string Digits = "0123456789";
    private const string Signs = "-/.()";

    /// <summary>
    /// The one spelling a typed number or name is stored and shown in, so that text which looks
    /// the same is the same: composed letters and plain digits (NFKC), Latin digits, no paste
    /// noise or tatweel, single spaces, Persian yeh and kaf, and no leading zeros on a number.
    /// A half-space is kept only between two letters. Other characters stay, for
    /// <see cref="Check"/> to refuse.
    /// </summary>
    public static string Normalize(string? typed)
    {
        // Composed again after the removal: an invisible character can keep a letter from its mark.
        var composed = WithoutNoise(WithoutNoise(typed ?? "").Normalize(NormalizationForm.FormKC))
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

    /// <summary>What is wrong with a normalized number or name by itself.</summary>
    public static NumberProblem Check(string number)
    {
        const string letters = PersianLetters + LatinLetters + Digits;
        if (number.Length == 0)
        {
            return NumberProblem.Missing;
        }

        if (number.Any(c => !letters.Contains(c) && !Signs.Contains(c) && c != ' ' && c != HalfSpace[0]))
        {
            return NumberProblem.NotAllowed;
        }

        if (!number.Any(letters.Contains))
        {
            return NumberProblem.Missing;
        }

        // Persian and Latin letters run in opposite directions, so different mixed names can be
        // shown the same.
        if (number.Any(PersianLetters.Contains) && number.Any(LatinLetters.Contains))
        {
            return NumberProblem.Mixed;
        }

        return number.Length > MaxLength ? NumberProblem.TooLong : NumberProblem.None;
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

    // What comes along unseen with copied text and can be left out without changing the name:
    // direction marks, byte order mark, soft hyphen, zero width space and joiners, and tatweel,
    // which only stretches a word.
    private static string WithoutNoise(string text)
    {
        var kept = new StringBuilder(text.Length);
        // By rune, which turns half a surrogate pair into the replacement character.
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.Value is 0x00AD or 0x061C or 0x0640 or 0x200B or 0x200D or 0x200E or 0x200F
                or (>= 0x202A and <= 0x202E) or 0x2060 or (>= 0x2066 and <= 0x2069) or 0xFEFF)
            {
                continue;
            }

            // A noncharacter cannot be normalized; it is refused like the replacement character.
            var broken = (rune.Value & 0xFFFE) == 0xFFFE || rune.Value is >= 0xFDD0 and <= 0xFDEF;
            kept.Append((broken ? Rune.ReplacementChar : rune).ToString());
        }

        return kept.ToString();
    }

    private static bool IsNumber(string text) => text.Length > 0 && text.All(char.IsAsciiDigit);

    private static string WithoutLeadingZeros(string digits) =>
        digits.TrimStart('0') is { Length: > 0 } rest ? rest : "0";

    [GeneratedRegex("\u200C{2,}")]
    private static partial Regex RepeatedHalfSpaces();

    // Anywhere but between two letters, a half-space is not inside a word.
    [GeneratedRegex(@"(?<!\p{L})\u200C|\u200C(?!\p{L})")]
    private static partial Regex LooseHalfSpaces();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
