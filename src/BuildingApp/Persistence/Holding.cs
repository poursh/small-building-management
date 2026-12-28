using BuildingApp.Domain;

namespace BuildingApp.Persistence;

/// <summary>
/// One person holding one of the two accounts of one unit over a period. Shares, payments and
/// opening balances attach to a holding, so that they stay with whoever held the account. A
/// holding with anything attached to it is ended, never removed.
/// </summary>
/// <remarks>
/// The current project holder is the owner. The current monthly holder is the tenant when that is
/// another person; otherwise the unit has no tenant.
/// </remarks>
public class Holding
{
    /// <summary>The day the records begin, 1 Azar 1405. No holding starts before it.</summary>
    public static readonly DateOnly BooksStart = new JalaliDate(1405, 9, 1).ToDateOnly();

    public int Id { get; set; }

    public int UnitId { get; set; }

    public AccountKind Kind { get; set; }

    public required string PersonId { get; set; }

    /// <summary>The first day of the period.</summary>
    public DateOnly From { get; set; }

    /// <summary>
    /// The first day after the period, which is the handover date; the next holding starts on it.
    /// Null while the holding is current.
    /// </summary>
    public DateOnly? Until { get; set; }

    /// <summary>
    /// The tenant left and the owner took the account back on <see cref="Until"/>. Kept here
    /// because the owner's period has no days when the next tenant came on that same day.
    /// </summary>
    public bool TenantLeft { get; set; }
}
