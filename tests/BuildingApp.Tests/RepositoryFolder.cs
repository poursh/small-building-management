namespace BuildingApp.Tests;

public static class RepositoryFolder
{
    public static string Root { get; } = Find();

    private static string Find()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "BuildingApp.slnx")))
        {
            folder = folder.Parent;
        }

        return folder.FullName;
    }
}
