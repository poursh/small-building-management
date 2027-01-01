using BuildingApp.Domain;

namespace BuildingApp.Components.Shared;

/// <summary>What the forms say about a typed amount: docs/design/issue-83/notes.md.</summary>
public static class AmountText
{
    public const string NotPositive = "مبلغ باید بیشتر از صفر باشد.";

    public const string TooLarge = "مبلغ خیلی بزرگ است.";

    /// <summary>Why an amount in tomans was not read; null when it was.</summary>
    public static string? NotRead(AmountReading reading) => reading switch
    {
        AmountReading.Read => null,
        AmountReading.TooManyDecimals => "حداکثر یک رقم اعشار بنویسید، مثل ۱۲۳٬۴۵۶٫۷. هزارها را با نقطه جدا نکنید.",
        AmountReading.TooLarge => TooLarge,
        _ => $"مبلغ را به {Currency.Toman.Word} وارد کنید، مثل ۱۲۵٬۰۰۰ یا ۱۲۳٬۴۵۶٫۷. ممیز را می‌توانید با نقطه بنویسید.",
    };

    /// <summary>What is wrong with an amount in tomans that has to be more than zero; null when nothing is.</summary>
    public static string? InTomans(string? typed, out long amount)
    {
        var reading = Currency.Toman.Read(typed, out amount);
        return IsNegative(TypedText.Normalize(typed)) ? NotPositive
            : NotRead(reading) ?? (amount == 0 ? NotPositive : null);
    }

    /// <summary>Starts with the minus sign of a keyboard, the mathematical one or the dash.</summary>
    public static bool IsNegative(string text) => text is ['-' or '\u2212' or '\u2013', ..];
}
