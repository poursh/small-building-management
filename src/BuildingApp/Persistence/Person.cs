namespace BuildingApp.Persistence;

/// <summary>
/// What is known about the person behind an account beyond the sign-in: the name. The phone number
/// is the account's user name. Owners and tenants have one; an account that has only run the
/// building may not.
/// </summary>
public class Person
{
    /// <summary>The id of the account.</summary>
    public required string Id { get; set; }

    public required string Name { get; set; }
}
