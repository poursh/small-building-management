using System.Text;
using System.Text.RegularExpressions;

namespace BuildingApp.Domain;

/// <summary>The name of an owner or tenant.</summary>
public static partial class PersonName
{
    /// <summary>
    /// The one spelling a typed name is stored and compared in: composed letters, Persian yeh and
    /// kaf, single spaces, and nothing unseen but the half-space. Empty when there is no letter.
    /// </summary>
    public static string Normalize(string? typed)
    {
        var seen = Unseen().Replace(typed ?? "", "").Normalize(NormalizationForm.FormC)
            .Replace('\u064A', '\u06CC')
            .Replace('\u0649', '\u06CC')
            .Replace('\u0643', '\u06A9');
        var name = Spaces().Replace(seen, " ").Trim().Trim('\u200C').Trim();
        return name.Any(char.IsLetter) ? name : "";
    }

    // Direction marks and other format characters, except the half-space.
    [GeneratedRegex(@"[\p{Cf}-[\u200C]]")]
    private static partial Regex Unseen();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
