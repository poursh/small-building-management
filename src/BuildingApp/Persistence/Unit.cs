namespace BuildingApp.Persistence;

/// <summary>A unit of the building. Units are never deleted.</summary>
public class Unit
{
    /// <summary>Stays the same when the unit is renumbered; splits and entries name a unit by it.</summary>
    public int Id { get; set; }

    /// <summary>The number or name, as <see cref="Domain.UnitNumber.Normalize"/> spells it.</summary>
    public required string Number { get; set; }

    public decimal Weight { get; set; } = 1m;
}
