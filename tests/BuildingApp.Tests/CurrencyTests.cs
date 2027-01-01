using System.Globalization;
using BuildingApp.Domain;

namespace BuildingApp.Tests;

// The unit a person reads and types in: docs/design/issue-83/notes.md. What is stored stays in rials.
public class CurrencyTests
{
    [Theory]
    [InlineData(0, "۰")]
    [InlineData(5, "۰٫۵")]
    [InlineData(10, "۱")]
    [InlineData(1_250_000, "۱۲۵٬۰۰۰")]
    [InlineData(1_234_567, "۱۲۳٬۴۵۶٫۷")]
    [InlineData(333_333_333_333, "۳۳٬۳۳۳٬۳۳۳٬۳۳۳٫۳")]
    [InlineData(long.MaxValue, "۹۲۲٬۳۳۷٬۲۰۳٬۶۸۵٬۴۷۷٬۵۸۰٫۷")]
    public void An_amount_is_shown_in_tomans_without_rounding(long rials, string text)
    {
        Assert.Equal(text, Currency.Toman.Format(rials));
        Assert.Equal($"{text} تومان", Currency.Toman.Amount(rials));
    }

    [Theory]
    [InlineData(0, "۰")]
    [InlineData(5, "۵")]
    [InlineData(1_234_567, "۱٬۲۳۴٬۵۶۷")]
    [InlineData(long.MaxValue, "۹٬۲۲۳٬۳۷۲٬۰۳۶٬۸۵۴٬۷۷۵٬۸۰۷")]
    public void An_amount_in_rials_is_as_it_is_stored(long rials, string text)
    {
        Assert.Equal(text, Currency.Rial.Format(rials));
        Assert.Equal($"{text} ریال", Currency.Rial.Amount(rials));
    }

    [Fact]
    public void A_negative_amount_cannot_be_shown_without_its_word()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Currency.Toman.Format(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Currency.Rial.Format(-1));
    }

    [Theory]
    [InlineData(-370_473, "۳۷٬۰۴۷٫۳", BalanceStatus.Owes, "۳۷٬۰۴۷٫۳ تومان بدهکار")]
    [InlineData(370_470, "۳۷٬۰۴۷", BalanceStatus.Credit, "۳۷٬۰۴۷ تومان بستانکار")]
    [InlineData(-5, "۰٫۵", BalanceStatus.Owes, "۰٫۵ تومان بدهکار")]
    [InlineData(0, "۰", BalanceStatus.Settled, "۰ تومان تسویه")]
    [InlineData(long.MinValue, "۹۲۲٬۳۳۷٬۲۰۳٬۶۸۵٬۴۷۷٬۵۸۰٫۸", BalanceStatus.Owes, "۹۲۲٬۳۳۷٬۲۰۳٬۶۸۵٬۴۷۷٬۵۸۰٫۸ تومان بدهکار")]
    public void A_balance_keeps_its_word_and_has_no_sign(long rials, string amount, BalanceStatus status, string line)
    {
        Assert.Equal(new BalanceText(amount, status), Currency.Toman.Balance(rials));
        Assert.Equal(line, Currency.Toman.BalanceLine(rials));
        Assert.Equal(Rials.Balance(rials), Currency.Rial.Balance(rials));
    }

    [Theory]
    [InlineData("125000", 1_250_000)]
    [InlineData("125,000", 1_250_000)]
    [InlineData("۱۲۵٬۰۰۰", 1_250_000)]
    [InlineData("١٢٥،٠٠٠", 1_250_000)]
    [InlineData("125 000", 1_250_000)]
    [InlineData("125000.0", 1_250_000)]
    [InlineData("۱۲۵٬۰۰۰٫۰", 1_250_000)]
    [InlineData("123456.7", 1_234_567)]
    [InlineData("123,456.7", 1_234_567)]
    [InlineData("۱۲۳٬۴۵۶٫۷", 1_234_567)]
    [InlineData("۱۲۳٬۴۵۶.۷", 1_234_567)]
    [InlineData(" \u200E۱۲۳٬۴۵۶٫۷\u200F ", 1_234_567)]
    [InlineData("0.5", 5)]
    [InlineData("0", 0)]
    [InlineData("0.0", 0)]
    [InlineData("922337203685477580.7", long.MaxValue)]
    [InlineData("۹۲۲٬۳۳۷٬۲۰۳٬۶۸۵٬۴۷۷٬۵۸۰٫۷", long.MaxValue)]
    public void Tomans_are_read_exactly(string typed, long rials)
    {
        Assert.Equal(AmountReading.Read, Currency.Toman.Read(typed, out var amount));
        Assert.Equal(rials, amount);
    }

    [Theory]
    [InlineData("12.34", AmountReading.TooManyDecimals)]
    [InlineData("12.50", AmountReading.TooManyDecimals)]
    [InlineData("1.250", AmountReading.TooManyDecimals)]
    [InlineData("۱۲٫۳۴", AmountReading.TooManyDecimals)]
    [InlineData("999999999999999999999.12", AmountReading.TooManyDecimals)]
    [InlineData(null, AmountReading.NotAnAmount)]
    [InlineData("", AmountReading.NotAnAmount)]
    [InlineData("  ", AmountReading.NotAnAmount)]
    [InlineData("12.", AmountReading.NotAnAmount)]
    [InlineData(".5", AmountReading.NotAnAmount)]
    [InlineData("1.2.3", AmountReading.NotAnAmount)]
    [InlineData("12,5", AmountReading.NotAnAmount)]
    [InlineData("12/5", AmountReading.NotAnAmount)]
    [InlineData("1.250.000", AmountReading.NotAnAmount)]
    [InlineData("1250,000.5", AmountReading.NotAnAmount)]
    [InlineData("1,250.,5", AmountReading.NotAnAmount)]
    [InlineData("12 .5", AmountReading.NotAnAmount)]
    [InlineData("12. 5", AmountReading.NotAnAmount)]
    [InlineData("12.5\n6", AmountReading.NotAnAmount)]
    [InlineData("abc", AmountReading.NotAnAmount)]
    [InlineData("۱۲ تومان", AmountReading.NotAnAmount)]
    [InlineData("1e3", AmountReading.NotAnAmount)]
    [InlineData("-5", AmountReading.NotAnAmount)]
    [InlineData("+5", AmountReading.NotAnAmount)]
    [InlineData("922337203685477580.8", AmountReading.TooLarge)]
    [InlineData("922337203685477581", AmountReading.TooLarge)]
    [InlineData("9223372036854775807", AmountReading.TooLarge)]
    [InlineData("99999999999999999999999999999999", AmountReading.TooLarge)]
    public void Anything_else_is_refused_in_tomans_and_gives_no_amount(string? typed, AmountReading reading)
    {
        Assert.Equal(reading, Currency.Toman.Read(typed, out var amount));
        Assert.Equal(0, amount);
    }

    [Theory]
    [InlineData("1250000", AmountReading.Read, 1_250_000)]
    [InlineData("۱٬۲۵۰٬۰۰۰", AmountReading.Read, 1_250_000)]
    [InlineData("9223372036854775807", AmountReading.Read, long.MaxValue)]
    [InlineData("9223372036854775808", AmountReading.TooLarge, 0)]
    [InlineData("12.5", AmountReading.NotAnAmount, 0)]
    [InlineData("12.0", AmountReading.NotAnAmount, 0)]
    [InlineData("12.34", AmountReading.NotAnAmount, 0)]
    [InlineData("", AmountReading.NotAnAmount, 0)]
    public void Rials_are_read_as_before(string typed, AmountReading reading, long rials)
    {
        Assert.Equal(reading, Currency.Rial.Read(typed, out var amount));
        Assert.Equal(rials, amount);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(1_234_567)]
    [InlineData(9_007_199_254_740_993)] // A floating-point number would lose its last rial.
    [InlineData(long.MaxValue)]
    public void What_is_shown_reads_back_as_the_same_rials(long rials)
    {
        foreach (var currency in Currency.All)
        {
            Assert.Equal(AmountReading.Read, currency.Read(currency.Format(rials), out var amount));
            Assert.Equal(rials, amount);
        }
    }

    [Theory]
    [InlineData("rial", "ریال")]
    [InlineData("toman", "تومان")]
    public void A_unit_is_found_by_its_value_only(string value, string word)
    {
        Assert.Equal(word, Currency.Known(value)?.Word);
        Assert.Null(Currency.Known(value.ToUpperInvariant()));
        Assert.Null(Currency.Known(word));
        Assert.Null(Currency.Known($"{value} "));
        Assert.Null(Currency.Known(null));
        Assert.Null(Currency.Known(""));
    }

    [Theory]
    [InlineData(0, "0", "0")]
    [InlineData(1_234_567, "1234567", "123456.7")]
    [InlineData(-1_234_560, "-1234560", "-123456")]
    [InlineData(long.MinValue, "-9223372036854775808", "-922337203685477580.8")]
    public void The_exact_number_keeps_its_sign_and_every_digit(long rials, string inRials, string inTomans)
    {
        Assert.Equal(inRials, Currency.Rial.Exact(rials).ToString(CultureInfo.InvariantCulture));
        Assert.Equal(inTomans, Currency.Toman.Exact(rials).ToString(CultureInfo.InvariantCulture));
    }
}
