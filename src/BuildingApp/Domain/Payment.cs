namespace BuildingApp.Domain;

/// <summary>Money a unit paid into one of its accounts.</summary>
public sealed record Payment(int Unit, AccountKind Kind, long Amount, bool Cancelled = false);
