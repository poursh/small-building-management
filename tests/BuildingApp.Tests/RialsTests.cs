using BuildingApp.Domain;

namespace BuildingApp.Tests;

public class RialsTests
{
    [Theory]
    [InlineData(0, "۰")]
    [InlineData(999, "۹۹۹")]
    [InlineData(1000, "۱٬۰۰۰")]
    [InlineData(1234567890, "۱٬۲۳۴٬۵۶۷٬۸۹۰")]
    public void An_amount_is_shown_with_Persian_digits_and_thousands_separators(long amount, string text)
    {
        Assert.Equal(text, Rials.Format(amount));
    }

    // The design uses no minus sign: a negative balance is a word, not a sign.
    [Fact]
    public void A_negative_amount_cannot_be_shown_without_its_word()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Rials.Format(-1));
    }

    [Theory]
    [InlineData(-12500, "۱۲٬۵۰۰", BalanceStatus.Owes, "بدهکار")]
    [InlineData(12500, "۱۲٬۵۰۰", BalanceStatus.Credit, "بستانکار")]
    [InlineData(0, "۰", BalanceStatus.Settled, "تسویه")]
    public void A_balance_is_a_positive_number_followed_by_a_word(
        long balance, string amount, BalanceStatus status, string word)
    {
        var text = Rials.Balance(balance);

        Assert.Equal(amount, text.Amount);
        Assert.Equal(status, text.Status);
        Assert.Equal(word, text.Word);
        Assert.Equal($"{amount} {word}", text.ToString());
    }

    [Theory]
    [InlineData("1250000")]
    [InlineData("۱۲۵۰۰۰۰")]
    [InlineData("١٢٥٠٠٠٠")]
    [InlineData("1,250,000")]
    [InlineData("۱٬۲۵۰٬۰۰۰")]
    [InlineData("١،٢٥٠،٠٠٠")]
    [InlineData("1 250 000")]
    [InlineData("1\u00a0250\u00a0000")]
    [InlineData("  ۱,250٬۰۰۰ ")]
    public void Typed_digits_and_separators_give_the_same_value(string text)
    {
        Assert.True(Rials.TryParse(text, out var amount));
        Assert.Equal(1_250_000, amount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12.5")]
    [InlineData("12.0")]
    [InlineData("۱۲٫۵")]
    [InlineData("12/5")]
    [InlineData("12,5")]
    [InlineData("1,25")]
    [InlineData("1,,250")]
    [InlineData(",250")]
    [InlineData("1,250,")]
    [InlineData("1250,000")]
    [InlineData("abc")]
    [InlineData("۱۲ ریال")]
    [InlineData("1e3")]
    [InlineData("-5")]
    [InlineData("+5")]
    [InlineData("１２")]
    [InlineData("9223372036854775808")]
    public void A_fraction_or_non_numeric_text_is_rejected(string? text)
    {
        Assert.False(Rials.TryParse(text, out var amount));
        Assert.Equal(0, amount);
    }

    // A floating-point number cannot hold this value: it would lose the last rial.
    [Fact]
    public void A_large_amount_keeps_every_rial()
    {
        const long amount = 9_007_199_254_740_993;

        Assert.True(Rials.TryParse(Rials.Format(amount), out var parsed));
        Assert.Equal(amount, parsed);
    }
}
