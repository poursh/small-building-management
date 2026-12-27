namespace BuildingApp.Domain;

/// <summary>Converts between Latin digits and the digits of the interface.</summary>
public static class Digits
{
    private const char PersianZero = '\u06F0';
    private const char ArabicZero = '\u0660';

    /// <summary>Replaces Latin digits with Persian digits and leaves the rest as it is.</summary>
    public static string ToPersian(string text) =>
        string.Create(text.Length, text, static (result, source) =>
        {
            for (var i = 0; i < source.Length; i++)
            {
                result[i] = char.IsAsciiDigit(source[i]) ? (char)(PersianZero + (source[i] - '0')) : source[i];
            }
        });

    /// <summary>Replaces Persian and Arabic digits with Latin digits and leaves the rest as it is.</summary>
    public static string ToLatin(string text) =>
        string.Create(text.Length, text, static (result, source) =>
        {
            for (var i = 0; i < source.Length; i++)
            {
                result[i] = source[i] switch
                {
                    >= PersianZero and <= (char)(PersianZero + 9) => (char)('0' + (source[i] - PersianZero)),
                    >= ArabicZero and <= (char)(ArabicZero + 9) => (char)('0' + (source[i] - ArabicZero)),
                    _ => source[i],
                };
            }
        });
}
