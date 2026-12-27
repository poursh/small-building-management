namespace BuildingApp.Domain;

/// <summary>What one unit is charged for an expense.</summary>
/// <param name="Unit">The unit number.</param>
/// <param name="Weight">
/// The weight the unit had when the expense was split, or null for an expense of this unit alone.
/// </param>
/// <param name="Amount">The share in rials.</param>
public sealed record Share(int Unit, decimal? Weight, long Amount);

/// <summary>
/// The shares of an expense, in unit-number order. It is worked out once, when the expense is
/// saved, and stored. Reading a stored split never works it out again.
/// </summary>
public sealed class ExpenseSplit
{
    /// <summary>A split as it was stored.</summary>
    /// <exception cref="ArgumentException">
    /// There is no share, a unit appears twice, or a share without a weight is not the only one.
    /// </exception>
    /// <exception cref="OverflowException">The shares add up to more than a long holds.</exception>
    public ExpenseSplit(IEnumerable<Share> shares)
    {
        var ordered = shares.OrderBy(share => share.Unit).ToArray();
        if (ordered.Length == 0)
        {
            throw new ArgumentException("A split has at least one share.", nameof(shares));
        }

        if (ordered.DistinctBy(share => share.Unit).Count() != ordered.Length)
        {
            throw new ArgumentException("A unit has one share of an expense.", nameof(shares));
        }

        if (ordered.Length > 1 && ordered.Any(share => share.Weight is null))
        {
            throw new ArgumentException("A shared expense has a weight for every unit.", nameof(shares));
        }

        Shares = Array.AsReadOnly(ordered);
        Amount = checked((long)ordered.Aggregate((Int128)0, (sum, share) => sum + share.Amount));
    }

    public IReadOnlyList<Share> Shares { get; }

    /// <summary>The amount of the expense: what the shares add up to.</summary>
    public long Amount { get; }

    /// <summary>
    /// Shares an amount by weight. Each share is rounded down, and the rials left over go one
    /// each to the lowest unit numbers.
    /// </summary>
    /// <param name="amount">Zero or more rials.</param>
    /// <param name="weights">The weight of each unit by its number.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The amount is negative, or a weight is not positive or has more than two decimal places.
    /// </exception>
    public static ExpenseSplit Shared(long amount, IReadOnlyDictionary<int, decimal> weights)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        var units = weights.OrderBy(unit => unit.Key)
            .Select(unit => (Number: unit.Key, Weight: unit.Value, Hundredths: Hundredths(unit.Value)))
            .ToArray();
        if (units.Length == 0)
        {
            throw new ArgumentException("There is no unit to share the expense.", nameof(weights));
        }

        // Int128, because an amount times a weight does not fit in a long.
        var total = units.Aggregate((Int128)0, (sum, unit) => sum + unit.Hundredths);
        var shares = units
            .Select(unit => new Share(unit.Number, unit.Weight, (long)((Int128)amount * unit.Hundredths / total)))
            .ToArray();

        // Every share lost less than one rial, so fewer rials are left than there are units.
        var leftover = amount - shares.Sum(share => share.Amount);
        for (var i = 0; i < leftover; i++)
        {
            shares[i] = shares[i] with { Amount = shares[i].Amount + 1 };
        }

        return new(shares);
    }

    /// <summary>An expense charged to one unit.</summary>
    public static ExpenseSplit OneUnit(long amount, int unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        return new([new Share(unit, null, amount)]);
    }

    /// <summary>
    /// The split of a corrected amount: the same units with the weights stored here, whatever the
    /// weights of the units are now.
    /// </summary>
    public ExpenseSplit WithAmount(long amount) => Shares[0].Weight is null
        ? OneUnit(amount, Shares[0].Unit)
        : Shared(amount, Shares.ToDictionary(share => share.Unit, share => share.Weight!.Value));

    private static long Hundredths(decimal weight)
    {
        if (weight <= 0 || decimal.Round(weight, 2) != weight)
        {
            throw new ArgumentOutOfRangeException(
                nameof(weight), weight, "A weight is positive, with at most two decimal places.");
        }

        return checked((long)(weight * 100));
    }
}
