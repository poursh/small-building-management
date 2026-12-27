namespace BuildingApp.Persistence;

/// <summary>A value of the application's settings, stored by name.</summary>
public class Setting
{
    public required string Key { get; set; }

    public required string Value { get; set; }
}
