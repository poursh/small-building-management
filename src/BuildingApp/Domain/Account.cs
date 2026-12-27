namespace BuildingApp.Domain;

/// <summary>One of the two accounts of a unit.</summary>
public sealed record Account(int Unit, AccountKind Kind);
