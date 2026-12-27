using BuildingApp.Domain;

namespace BuildingApp.Tests;

public class ExpenseSplitTests
{
    [Fact]
    public void Leftover_rials_go_to_the_lowest_unit_numbers()
    {
        var split = ExpenseSplit.Shared(1_000_000, Weights(12));

        Assert.Equal(Enumerable.Range(1, 12), split.Shares.Select(share => share.Unit));
        Assert.Equal(
            Enumerable.Repeat(83_334L, 4).Concat(Enumerable.Repeat(83_333L, 8)),
            split.Shares.Select(share => share.Amount));
    }

    [Fact]
    public void A_unit_of_weight_two_pays_twice_as_much()
    {
        var weights = Weights(12);
        weights[7] = 2;

        var split = ExpenseSplit.Shared(1_300_000, weights);

        Assert.All(split.Shares, share => Assert.Equal(share.Unit == 7 ? 200_000 : 100_000, share.Amount));
        Assert.Equal(12, split.Shares.Count);
    }

    [Fact]
    public void The_shares_of_any_amount_and_weights_add_up_to_it_exactly()
    {
        var random = new Random(1405);
        for (var run = 0; run < 5_000; run++)
        {
            var amount = run % 2 == 0 ? random.NextInt64(0, 100_000) : random.NextInt64(0, long.MaxValue);
            var weights = Enumerable.Range(1, random.Next(1, 25))
                .ToDictionary(unit => unit, _ => random.Next(1, 100_000) / 100m);

            var split = ExpenseSplit.Shared(amount, weights);

            Int128 sum = 0;
            var totalWeight = weights.Values.Sum();
            foreach (var share in split.Shares)
            {
                sum += share.Amount;

                // No share is further than one rial from its exact proportion.
                var exact = (Int128)amount * (long)(share.Weight!.Value * 100) / (long)(totalWeight * 100);
                Assert.InRange(share.Amount - exact, 0, 1);
            }

            Assert.Equal(amount, sum);
            Assert.Equal(amount, split.Amount);
        }
    }

    [Fact]
    public void The_order_the_weights_are_given_in_does_not_change_the_split()
    {
        var ascending = Weights(12);
        var descending = Enumerable.Range(1, 12).Reverse().ToDictionary(unit => unit, _ => 1m);

        Assert.Equal(
            ExpenseSplit.Shared(1_000_000, ascending).Shares,
            ExpenseSplit.Shared(1_000_000, descending).Shares);
    }

    [Fact]
    public void The_largest_amount_is_split_without_overflow()
    {
        var split = ExpenseSplit.Shared(long.MaxValue, new Dictionary<int, decimal> { [1] = 1000m, [2] = 1000m });

        Assert.Equal([4_611_686_018_427_387_904, 4_611_686_018_427_387_903], split.Shares.Select(s => s.Amount));
    }

    [Fact]
    public void An_expense_of_one_unit_is_one_share_of_the_full_amount()
    {
        var split = ExpenseSplit.OneUnit(750_000, 5);

        Assert.Equal(new Share(5, null, 750_000), Assert.Single(split.Shares));
        Assert.Equal(750_000, split.Amount);
    }

    [Fact]
    public void A_corrected_amount_is_split_with_the_stored_weights()
    {
        var weights = new Dictionary<int, decimal> { [1] = 1.5m, [2] = 1m };
        var first = ExpenseSplit.Shared(250, weights);
        weights[2] = 9;
        weights[3] = 1;

        var corrected = first.WithAmount(500);

        Assert.Equal([new Share(1, 1.5m, 300), new Share(2, 1m, 200)], corrected.Shares);
        Assert.Equal([new Share(1, 1.5m, 150), new Share(2, 1m, 100)], first.Shares);
    }

    [Fact]
    public void A_corrected_one_unit_expense_stays_with_its_unit()
    {
        var corrected = ExpenseSplit.OneUnit(100, 5).WithAmount(200);

        Assert.Equal(new Share(5, null, 200), Assert.Single(corrected.Shares));
    }

    // A stored split is read back as it is, even where today's rule would give another result.
    [Fact]
    public void A_stored_split_is_not_calculated_again()
    {
        var split = new ExpenseSplit([new Share(2, 1m, 60), new Share(1, 1m, 40)]);

        Assert.Equal([new Share(1, 1m, 40), new Share(2, 1m, 60)], split.Shares);
        Assert.Equal(100, split.Amount);
    }

    [Fact]
    public void A_stored_split_cannot_be_empty_repeat_a_unit_or_mix_the_two_kinds()
    {
        Assert.Throws<ArgumentException>(() => new ExpenseSplit([]));
        Assert.Throws<ArgumentException>(() => new ExpenseSplit([new Share(1, 1m, 1), new Share(1, 1m, 1)]));
        Assert.Throws<ArgumentException>(() => new ExpenseSplit([new Share(1, 1m, 1), new Share(2, null, 1)]));
        Assert.Throws<ArgumentException>(() => ExpenseSplit.Shared(100, new Dictionary<int, decimal>()));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.005")]
    public void A_weight_is_positive_with_at_most_two_places(string weight)
    {
        var weights = new Dictionary<int, decimal>
        {
            [1] = decimal.Parse(weight, System.Globalization.CultureInfo.InvariantCulture),
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => ExpenseSplit.Shared(100, weights));
    }

    [Fact]
    public void A_negative_amount_cannot_be_split()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ExpenseSplit.Shared(-1, Weights(2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExpenseSplit.OneUnit(-1, 1));
    }

    private static Dictionary<int, decimal> Weights(int units) =>
        Enumerable.Range(1, units).ToDictionary(unit => unit, _ => 1m);
}
