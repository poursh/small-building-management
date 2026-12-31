namespace BuildingApp.Persistence;

/// <summary>
/// One closing or reopening of a month. A line is added for each and none is changed or removed, so
/// that the last line says which months are closed: see <see cref="ClosedMonths"/>.
/// </summary>
public class MonthClosing
{
    public int Id { get; set; }

    /// <summary>The last day of the month.</summary>
    public DateOnly LastDay { get; set; }

    /// <summary>The month was opened again; otherwise it was closed.</summary>
    public bool Reopened { get; set; }

    /// <summary>When, in UTC.</summary>
    public DateTime At { get; set; }

    /// <summary>The account of who did it.</summary>
    public required string By { get; set; }
}
