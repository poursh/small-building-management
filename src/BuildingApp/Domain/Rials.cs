using System.Globalization;
using System.Text.RegularExpressions;

namespace BuildingApp.Domain;

/// <summary>
/// Shows and reads amounts of money. An amount is a whole number of rials in a <see cref="long"/>.
/// </summary>
/// <remarks>Only for <see cref="Currency"/>, which the rest of the application asks, so that no amount is
/// shown or read without a unit; a test checks this.</remarks>
public static partial class Rials
{
    private const string ThousandsSeparator = "\u066C";

    /// <summary>An amount with Persian digits and thousands separators, such as ۱٬۲۵۰٬۰۰۰.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The amount is negative. The interface has no minus sign; use <see cref="Balance"/>.
    /// </exception>
    public static string Format(long amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        return Group((ulong)amount);
    }

    // Unsigned, because the size of long.MinValue does not fit in a long.
    internal static string Group(ulong amount)
    {
        var grouped = amount.ToString("#,0", CultureInfo.InvariantCulture);
        return Digits.ToPersian(grouped.Replace(",", ThousandsSeparator));
    }

    /// <summary>A balance as a positive amount and a word: negative owes, positive is credit.</summary>
    public static BalanceText Balance(long balance) => new(
        Group(Size(balance)),
        balance switch
        {
            < 0 => BalanceStatus.Owes,
            > 0 => BalanceStatus.Credit,
            _ => BalanceStatus.Settled,
        });

    /// <summary>A balance without its sign.</summary>
    internal static ulong Size(long balance) =>
        balance < 0 ? 0UL - unchecked((ulong)balance) : (ulong)balance;

    /// <summary>
    /// Reads a typed amount of zero or more rials, in Persian, Arabic or Latin digits. Thousands
    /// may be separated by a comma (Latin, Arabic or the thousands sign) or a space, and only in
    /// groups of three, so that "12,5" is not read as 125.
    /// </summary>
    public static bool TryParse(string? text, out long amount)
    {
        amount = 0;
        var latin = TypedText.Normalize(text);
        return IsWritten(latin)
            && long.TryParse(WithoutSeparators(latin), NumberStyles.None, CultureInfo.InvariantCulture, out amount);
    }

    /// <summary>Whether this is an amount as typed, however large.</summary>
    public static bool IsWritten(string? text) => Typed().IsMatch(TypedText.Normalize(text));

    internal static string WithoutSeparators(string text) => Separator().Replace(text, "");

    // Comma, Arabic comma, Arabic thousands separator, space, no-break space, narrow no-break space.
    private const string Separators = @"[,\u060C\u066C \u00A0\u202F]";

    [GeneratedRegex(@"^([0-9]+|[0-9]{1,3}(" + Separators + @"[0-9]{3})+)\z")]
    private static partial Regex Typed();

    [GeneratedRegex(Separators)]
    private static partial Regex Separator();
}
