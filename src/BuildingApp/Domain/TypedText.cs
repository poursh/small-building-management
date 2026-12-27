using System.Text.RegularExpressions;

namespace BuildingApp.Domain;

/// <summary>Prepares typed or pasted text for reading.</summary>
internal static partial class TypedText
{
    /// <summary>
    /// Latin digits, without surrounding space and without the invisible direction marks that
    /// come along when text is copied from a right-to-left page.
    /// </summary>
    public static string Normalize(string? text) =>
        Digits.ToLatin(DirectionMarks().Replace(text ?? "", "").Trim());

    [GeneratedRegex(@"[\u061C\u200E\u200F\u202A-\u202E\u2066-\u2069]")]
    private static partial Regex DirectionMarks();
}
