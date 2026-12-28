using BuildingApp.Domain;

namespace BuildingApp.Persistence;

/// <summary>
/// What an expense was for. Categories are never deleted, so their identifiers give the order
/// they were added in. An expense names its category by identifier and keeps no copy of the name.
/// </summary>
public class ExpenseCategory
{
    public int Id { get; set; }

    /// <summary>As <see cref="CategoryName.Normalize"/> spells it.</summary>
    public required string Name { get; set; }

    /// <summary>Stored so that the database itself refuses a second category of the same name.</summary>
    public string Key
    {
        get => CategoryName.Key(Name);
        private set { } // Always worked out from the name.
    }
}
