using BuildingApp.Domain;

namespace BuildingApp.Persistence;

/// <summary>A payment as it is stored. It is cancelled, never removed.</summary>
/// <remarks>Named apart from <see cref="Payment"/>, which is what the sums of money work with.</remarks>
public class PaymentEntry
{
    public int Id { get; set; }

    public int UnitId { get; set; }

    public AccountKind Kind { get; set; }

    /// <summary>
    /// The period of the payer, so that the payment stays with them. Null only for a cancelled
    /// payment whose period was removed by a change of holder; <see cref="PersonId"/> names the payer
    /// then.
    /// </summary>
    public int? HoldingId { get; set; }

    public string? PersonId { get; set; }

    /// <summary>Whether that payer was the owner; kept with <see cref="PersonId"/>.</summary>
    public bool AsOwner { get; set; }

    public DateOnly Date { get; set; }

    public long Amount { get; set; }

    public string? Description { get; set; }

    /// <summary>The token of the form it was entered in, so that the form saves once.</summary>
    public Guid Token { get; set; }

    /// <summary>
    /// The values of the form as it saved this payment, to tell whether it is sent again with others.
    /// Null for one saved before they were kept.
    /// </summary>
    public string? Sent { get; set; }

    public DateOnly? CancelledOn { get; set; }

    /// <summary>The cancelled payment that this one corrects.</summary>
    public int? ReplacesId { get; set; }

    /// <summary>The payment as the sums of money take it, with the unit named by its id.</summary>
    public Payment ToPayment() => new(UnitId, Kind, Amount, CancelledOn is not null);
}
