using BuildingApp.Persistence;

namespace BuildingApp.Residents;

/// <summary>
/// A change of holder would change a closed month. Nothing of the change may be saved: roll its
/// transaction back.
/// </summary>
/// <param name="day">The first closed day that would change.</param>
public sealed class ClosedMonthException(DateOnly day)
    : InvalidOperationException("A change of holder would change a closed month.")
{
    public DateOnly Day => day;
}

/// <summary>
/// The changes of holder. Each is judged by its effect, not by its date: it is refused when a closed
/// day would have another holder of either account, or a payment of a closed day another payer. Call
/// these in a transaction.
/// </summary>
public partial class ResidentRegistry
{
    /// <summary>
    /// Hands the monthly account to a new tenant, or with no tenant back to the owner, from the
    /// handover date. Also records the tenant of a unit that has none.
    /// </summary>
    /// <exception cref="ClosedMonthException">A closed month would change.</exception>
    public Task ChangeTenantAsync(Unit unit, string? tenant, DateOnly date) =>
        KeepClosedAsync(unit, () => ApplyTenantChangeAsync(unit, tenant, date));

    /// <summary>
    /// Hands the project account to a new owner from the handover date, and the monthly account
    /// too when the old owner holds it.
    /// </summary>
    /// <inheritdoc cref="ChangeTenantAsync" path="/exception"/>
    public Task ChangeOwnerAsync(Unit unit, string owner, DateOnly date) =>
        KeepClosedAsync(unit, () => ApplyOwnerChangeAsync(unit, owner, date));

    /// <summary>Corrects the last change of tenant.</summary>
    /// <param name="person">The right tenant; null when the recorded one is right.</param>
    /// <inheritdoc cref="ChangeTenantAsync" path="/exception"/>
    public Task CorrectTenantAsync(Unit unit, string? person, DateOnly date) =>
        KeepClosedAsync(unit, () => ApplyTenantCorrectionAsync(unit, person, date));

    /// <summary>Removes the last change of tenant, as if it had never happened.</summary>
    /// <inheritdoc cref="ChangeTenantAsync" path="/exception"/>
    public Task UndoTenantAsync(Unit unit) => KeepClosedAsync(unit, () => ApplyTenantUndoAsync(unit));

    /// <summary>Corrects the last change of owner.</summary>
    /// <param name="person">The right owner; null when the recorded one is right.</param>
    /// <inheritdoc cref="ChangeTenantAsync" path="/exception"/>
    public Task CorrectOwnerAsync(Unit unit, string? person, DateOnly date) =>
        KeepClosedAsync(unit, () => ApplyOwnerCorrectionAsync(unit, person, date));

    /// <summary>Removes the last change of owner, as if it had never happened.</summary>
    /// <inheritdoc cref="ChangeTenantAsync" path="/exception"/>
    public Task UndoOwnerAsync(Unit unit) => KeepClosedAsync(unit, () => ApplyOwnerUndoAsync(unit));

    private async Task KeepClosedAsync(Unit unit, Func<Task> change)
    {
        if (database.ClosedMonths().Through is not { } through)
        {
            await change();
            return;
        }

        var (holders, payers) = (database.HistoryOf(unit.Id), PayersThrough(unit.Id, through));
        await change();
        var changed = database.HistoryOf(unit.Id);
        var payersNow = PayersThrough(unit.Id, through);

        var days = holders.FirstDaysOfPeriods.Concat(changed.FirstDaysOfPeriods)
            .Where(day => day <= through && !holders.HasSameHoldersOn(day, changed))
            .Concat(payers.Where(payment => payersNow[payment.Key].Person != payment.Value.Person)
                .Select(payment => payment.Value.Date))
            .ToList();
        if (days.Count > 0)
        {
            throw new ClosedMonthException(days.Min());
        }
    }

    // Who made each payment that counts and is dated up to this day.
    private Dictionary<int, (DateOnly Date, string Person)> PayersThrough(int unit, DateOnly day) => (
        from payment in database.Payments
        join holding in database.Holdings on payment.HoldingId equals holding.Id
        where payment.UnitId == unit && payment.CancelledOn == null && payment.Date <= day
        select new { payment.Id, payment.Date, holding.PersonId })
        .ToDictionary(payment => payment.Id, payment => (payment.Date, payment.PersonId));
}
