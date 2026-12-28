namespace BuildingApp.Domain;

public enum CategoryNameProblem { None, Missing, TooLong }

/// <summary>The name of an expense category. It is spelled as a person's name is.</summary>
public static class CategoryName
{
    public const int MaxLength = 50;

    public static string Normalize(string? typed) => PersonName.Normalize(typed);

    /// <summary>What is wrong with a normalized name, apart from being taken.</summary>
    public static CategoryNameProblem Check(string name) =>
        name.Length == 0 ? CategoryNameProblem.Missing
        : name.Length > MaxLength ? CategoryNameProblem.TooLong
        : CategoryNameProblem.None;

    /// <summary>
    /// Two names with the same key are one name: spaces, half-spaces and letter case do not count.
    /// </summary>
    public static string Key(string name) =>
        string.Concat(name.Where(letter => letter is not (' ' or '\u200C'))).ToUpperInvariant();
}
