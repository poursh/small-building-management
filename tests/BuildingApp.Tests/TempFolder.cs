namespace BuildingApp.Tests;

public sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("building-app-tests-").FullName;

    public void Dispose()
    {
        // SQLite keeps pooled connections, and so the database file, open.
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(Path, recursive: true);
    }
}
