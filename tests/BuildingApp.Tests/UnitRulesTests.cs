using BuildingApp.Domain;

namespace BuildingApp.Tests;

public class UnitRulesTests
{
    [Theory]
    [InlineData("3", "3")]
    [InlineData(" ۳ ", "3")]
    [InlineData("٣", "3")]
    [InlineData("\u200F۰۳", "3")]
    [InlineData("0", "0")]
    [InlineData("مغازه   شمالی", "مغازه شمالی")]
    [InlineData("\u064A\u0643", "\u06CC\u06A9")] // Arabic yeh and kaf are stored as the Persian ones.
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void A_typed_number_is_stored_in_one_spelling(string? typed, string stored) =>
        Assert.Equal(stored, UnitNumber.Normalize(typed));

    // Text that looks the same on the screen is the same number.
    [Theory]
    [InlineData("\u200C3\u200C", "3")]
    [InlineData("\u200B3", "3")]
    [InlineData("\uFEFF3", "3")]
    [InlineData("3\u00AD", "3")]
    [InlineData("1\u200B2", "12")]
    [InlineData("1\u200C2", "12")]
    [InlineData("1\u00AD2", "12")]
    [InlineData("\u200B 3 \u200B", "3")]
    [InlineData("\u200B", "")]
    [InlineData("\u200C \u200C", "")]
    [InlineData("\uFF11\uFF12", "12")] // Full-width digits.
    [InlineData("\uFF10\uFF13", "3")]
    [InlineData("1 2", "1 2")]
    [InlineData("1 \u200C 2", "1 2")]
    [InlineData("واحد\u200C 2", "واحد 2")]
    [InlineData("واحد \u200C\u200Cب", "واحد ب")]
    [InlineData("انب\u0640\u0640ار", "انبار")] // Tatweel only stretches a word.
    [InlineData("انب\u200Dار", "انبار")]
    [InlineData("انب\u034F\uFE0Fار", "انبار")]
    [InlineData("\u0627\u0653ب", "\u0622ب")] // Alef and a separate maddah.
    [InlineData("\u0627\u200B\u0653ب", "\u0622ب")]
    [InlineData("مستو\u0649", "مستو\u06CC")] // Alef maksura looks like the Persian yeh.
    [InlineData("\u06CC\u0654", "\u0626")]
    [InlineData("\u064A\u0654", "\u0626")]
    [InlineData("\uFEF1", "\u06CC")] // A presentation form, as copied from a PDF.
    [InlineData("نیم\u200Cطبقه", "نیم\u200Cطبقه")] // A half-space inside a word is part of its spelling.
    [InlineData("نیم\u200C\u200Cطبقه", "نیم\u200Cطبقه")]
    public void Lookalike_text_is_stored_in_one_spelling(string typed, string stored) =>
        Assert.Equal(stored, UnitNumber.Normalize(typed));

    [Theory]
    [InlineData("نیم\u200Cطبقه", "نیمطبقه", true)]
    [InlineData("a1", "A1", true)]
    [InlineData("é", "É", true)]
    [InlineData("1 2", "12", false)]
    [InlineData("نیم طبقه", "نیم\u200Cطبقه", false)]
    public void Two_spellings_are_one_number_when_their_keys_match(string first, string second, bool same) =>
        Assert.Equal(same, UnitNumber.Key(UnitNumber.Normalize(first)) == UnitNumber.Key(UnitNumber.Normalize(second)));

    [Fact]
    public void Text_that_is_not_valid_Unicode_is_still_read() =>
        Assert.EndsWith("3", UnitNumber.Normalize("\uD800\uFFFE\uFFFF3"));

    [Theory]
    [InlineData("1", "1")]
    [InlineData("۱٫۵", "1.5")]
    [InlineData("١٫٢٥", "1.25")]
    [InlineData("2.05", "2.05")]
    [InlineData(" .5 ", "0.5")]
    [InlineData("0.01", "0.01")]
    [InlineData("9999.99", "9999.99")]
    public void A_weight_is_read_exactly(string typed, string expected)
    {
        Assert.Equal(WeightProblem.None, UnitWeight.Read(typed, out var weight));
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), weight);
    }

    [Theory]
    [InlineData("", WeightProblem.Missing)]
    [InlineData(null, WeightProblem.Missing)]
    [InlineData("abc", WeightProblem.NotANumber)]
    [InlineData("1,5", WeightProblem.NotANumber)]
    [InlineData("1.2.3", WeightProblem.NotANumber)]
    [InlineData("1e3", WeightProblem.NotANumber)]
    [InlineData(".", WeightProblem.NotANumber)]
    [InlineData("0", WeightProblem.NotPositive)]
    [InlineData("۰٫۰۰", WeightProblem.NotPositive)]
    [InlineData("-1", WeightProblem.NotPositive)]
    [InlineData("\u2212۲", WeightProblem.NotPositive)]
    [InlineData("1.005", WeightProblem.TooPrecise)]
    [InlineData("1.500", WeightProblem.TooPrecise)]
    [InlineData("10000", WeightProblem.TooLarge)]
    [InlineData("99999999999999999999999999999999", WeightProblem.TooLarge)]
    public void A_wrong_weight_is_refused(string? typed, WeightProblem problem) =>
        Assert.Equal(problem, UnitWeight.Read(typed, out _));

    [Theory]
    [InlineData("1", "۱")]
    [InlineData("1.00", "۱")]
    [InlineData("1.50", "۱٫۵")]
    [InlineData("0.25", "۰٫۲۵")]
    public void A_weight_is_shown_in_Persian(string weight, string shown) => Assert.Equal(
        shown, UnitWeight.Format(decimal.Parse(weight, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Numbers_come_first_by_value_and_names_after_them_as_they_were_added()
    {
        (int Id, string Number)[] units =
            [(1, "مغازه"), (2, "10"), (3, "2"), (4, "انبار"), (5, "1"), (6, "12345678901234567890")];

        var ordered = UnitNumber.InOrder(units, unit => unit.Number, unit => unit.Id);

        Assert.Equal(["1", "2", "10", "12345678901234567890", "مغازه", "انبار"], ordered.Select(unit => unit.Number));
    }

    [Fact]
    public void Leftover_rials_follow_the_given_unit_order()
    {
        var weights = new Dictionary<int, decimal> { [1] = 1m, [2] = 1m, [3] = 1m };

        var split = ExpenseSplit.Shared(101, weights, [3, 1, 2]);

        Assert.Equal([34L, 33L, 34L], split.Shares.Select(share => share.Amount));
        Assert.Equal([33L, 33L, 34L], split.WithAmount(100, [3, 1, 2]).Shares.Select(share => share.Amount));
    }

    [Theory]
    [InlineData(new[] { 1, 2 })]
    [InlineData(new[] { 1, 2, 2 })]
    [InlineData(new[] { 1, 2, 4 })]
    public void The_unit_order_names_every_unit_of_the_split_once(int[] order)
    {
        var weights = new Dictionary<int, decimal> { [1] = 1m, [2] = 1m, [3] = 1m };

        Assert.Throws<ArgumentException>(() => ExpenseSplit.Shared(100, weights, order));
    }
}
