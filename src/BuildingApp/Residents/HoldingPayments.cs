using BuildingApp.Domain;
using BuildingApp.Persistence;

namespace BuildingApp.Residents;

/// <summary>
/// A change of holder would remove a period that has a payment. Nothing of the change may be saved:
/// roll its transaction back.
/// </summary>
/// <param name="Holding">The period that has the payments.</param>
/// <param name="From">Its first day.</param>
/// <param name="Until">The day the next holder starts; null while the period is current.</param>
/// <param name="Payment">The newest of its payments.</param>
public sealed class PaymentBlockedException(
    int holding, AccountKind kind, DateOnly from, DateOnly? until, int payment, DateOnly paidOn)
    : InvalidOperationException("A period with a payment is never removed.")
{
    public int Holding => holding;

    public AccountKind Kind => kind;

    public DateOnly From => from;

    public DateOnly? Until => until;

    public int Payment => payment;

    public DateOnly PaidOn => paidOn;
}

public partial class ResidentRegistry
{
    // The only way a period is removed. A cancelled payment does not block: it keeps the name of
    // its payer itself.
    private void Remove(Holding holding)
    {
        var payments = database.Payments.Where(payment => payment.HoldingId == holding.Id).ToList();
        if (payments.Where(payment => payment.CancelledOn == null)
            .OrderByDescending(payment => payment.Date).ThenByDescending(payment => payment.Id)
            .FirstOrDefault() is { } newest)
        {
            throw new PaymentBlockedException(
                holding.Id, holding.Kind, holding.From, holding.Until, newest.Id, newest.Date);
        }

        var history = database.HistoryOf(holding.UnitId);
        foreach (var payment in payments)
        {
            (payment.HoldingId, payment.PersonId, payment.AsOwner) =
                (null, holding.PersonId, history.HeldAsOwner(holding, payment.Date));
        }

        database.Holdings.Remove(holding);
    }

    // Two periods of one person become one: their payments stay with them.
    private void Join(Holding kept, Holding joined)
    {
        foreach (var payment in database.Payments.Where(payment => payment.HoldingId == joined.Id).ToList())
        {
            payment.HoldingId = kept.Id;
        }

        database.Holdings.Remove(joined);
    }
}
