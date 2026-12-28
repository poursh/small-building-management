namespace BuildingApp.Persistence;

/// <summary>
/// What one account owed or had in credit when the records began, the end of Aban 1405. It belongs
/// to the holding of that day, so that it stays with whoever held the account. Only a balance that
/// is not zero is stored.
/// </summary>
public class OpeningBalance
{
    public int HoldingId { get; set; }

    /// <summary>Whole rials; negative means the unit owes.</summary>
    public long Amount { get; set; }
}
