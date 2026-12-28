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
