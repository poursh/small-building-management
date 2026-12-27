namespace BuildingApp.Persistence;

/// <summary>
/// The one folder that holds everything the application stores: the database, the bill images and the
/// keys that protect sign-in.
/// </summary>
public class DataFolder
{
    public DataFolder(IConfiguration configuration, IHostEnvironment environment)
    {
        // A relative setting is taken from the application's folder; an absolute one is used as is.
        Root = Path.GetFullPath(configuration["DataFolder"] ?? "data", environment.ContentRootPath);
        Directory.CreateDirectory(BillImages);
    }

    public string Root { get; }

    public string Database => Path.Combine(Root, "building.db");

    public string BillImages => Path.Combine(Root, "bills");

    public string Keys => Path.Combine(Root, "keys");
}
