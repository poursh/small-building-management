using System.Text.RegularExpressions;

namespace BuildingApp.Domain;

/// <summary>The phone number that names an account.</summary>
public static partial class PhoneNumber
{
    /// <summary>
    /// The number as it is stored: eleven Latin digits starting with zero. Spaces and dashes are
    /// left out. Null when the text is not a phone number.
    /// </summary>
    public static string? Read(string? text)
    {
        var number = TypedText.Normalize(text).Replace(" ", "").Replace("-", "");
        return Shape().IsMatch(number) ? number : null;
    }

    [GeneratedRegex(@"^0[0-9]{10}\z")]
    private static partial Regex Shape();
}
