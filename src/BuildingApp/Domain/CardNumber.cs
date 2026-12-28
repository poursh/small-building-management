using System.Text.RegularExpressions;

namespace BuildingApp.Domain;

/// <summary>A bank card number: 16 digits, stored as Latin digits without separators.</summary>
public static partial class CardNumber
{
    /// <summary>A typed number in Latin digits, without spaces and hyphens. Check it afterwards.</summary>
    public static string Normalize(string? text) => Separators().Replace(TypedText.Normalize(text), "");

    public static bool IsValid(string normalized) => Sixteen().IsMatch(normalized);

    /// <summary>A number in groups of four, to be shown left to right.</summary>
    public static string InGroups(string number) => string.Join(' ', number.Chunk(4).Select(group => new string(group)));

    [GeneratedRegex(@"[\s-]")]
    private static partial Regex Separators();

    [GeneratedRegex(@"^[0-9]{16}\z")]
    private static partial Regex Sixteen();
}
