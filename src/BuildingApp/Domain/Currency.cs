using System.Globalization;
using System.Text.RegularExpressions;

namespace BuildingApp.Domain;

/// <summary>What became of a typed amount.</summary>
public enum AmountReading
{
    Read,
    NotAnAmount,
    TooManyDecimals,

    /// <summary>Written rightly, but more rials than can be stored.</summary>
    TooLarge,
}

/// <summary>
/// The unit amounts are shown and typed in. What is stored, split, summed and compared is always whole
/// rials; only here do they become tomans, of ten rials each, and back. Nothing is rounded.
/// </summary>
public sealed partial class Currency
{
    private const string DecimalSign = "\u066B";

    public static readonly Currency Rial = new("rial", "ریال");

    public static readonly Currency Toman = new("toman", "تومان");

    public static readonly IReadOnlyList<Currency> All = [Rial, Toman];

    private Currency(string value, string word) => (Value, Word) = (value, word);

    /// <summary>The unit as forms and the account of a person name it.</summary>
    public string Value { get; }

    /// <summary>The unit as the interface names it.</summary>
    public string Word { get; }

    public static Currency? Known(string? value) => All.SingleOrDefault(currency => currency.Value == value);

    /// <summary>The number alone, such as ۱۲۳٬۴۵۶٫۷, for a place that names the unit itself.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The amount is negative; use <see cref="Balance"/>.</exception>
    public string Format(long rials)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rials);

        return Number((ulong)rials);
    }

    /// <summary>The number and the unit.</summary>
    public string Amount(long rials) => $"{Format(rials)} {Word}";

    /// <summary>The amount with its sign as a number of this unit, for a file that is calculated with.</summary>
    public decimal Exact(long rials) => this == Rial ? rials : rials / 10m;

    /// <summary>A balance as a positive number and a word: negative owes, positive is credit.</summary>
    public BalanceText Balance(long rials) => Rials.Balance(rials) with { Amount = Number(Rials.Size(rials)) };

    /// <summary>The number, the unit and the word of a balance.</summary>
    public string BalanceLine(long rials)
    {
        var balance = Balance(rials);
        return $"{balance.Amount} {Word} {balance.Word}";
    }

    /// <summary>
    /// Reads a typed amount of zero or more, as <see cref="Rials.TryParse"/> does. Tomans may have one
    /// decimal digit, after a dot or the Persian decimal sign. The amount is zero unless it was read.
    /// </summary>
    public AmountReading Read(string? typed, out long rials)
    {
        if (this == Rial)
        {
            return Rials.TryParse(typed, out rials) ? AmountReading.Read
                : Rials.IsWritten(typed) ? AmountReading.TooLarge
                : AmountReading.NotAnAmount;
        }

        rials = 0;
        var parts = WithDecimals().Match(TypedText.Normalize(typed));
        var (whole, decimals) = (parts.Groups[1].Value, parts.Groups[2].Value);
        if (!parts.Success || !Rials.IsWritten(whole))
        {
            return AmountReading.NotAnAmount;
        }

        // The digits of the tomans followed by the one after the decimal sign are the digits of the rials.
        return decimals.Length > 1 ? AmountReading.TooManyDecimals
            : Rials.TryParse(Rials.WithoutSeparators(whole) + (decimals.Length == 0 ? "0" : decimals), out rials)
                ? AmountReading.Read
            : AmountReading.TooLarge;
    }

    private string Number(ulong rials)
    {
        if (this == Rial)
        {
            return Rials.Group(rials);
        }

        var (tomans, rest) = Math.DivRem(rials, 10UL);
        return rest == 0
            ? Rials.Group(tomans)
            : Rials.Group(tomans) + DecimalSign + Digits.ToPersian(rest.ToString(CultureInfo.InvariantCulture));
    }

    // The whole part ends in a digit, so that no space or separator stands before the decimal sign.
    [GeneratedRegex(@"^([^.\u066B]*[0-9])(?:[.\u066B]([0-9]+))?\z")]
    private static partial Regex WithDecimals();
}
