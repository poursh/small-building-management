namespace BuildingApp.Tests;

public sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("building-app-tests-").FullName;

    public void Dispose()
    {
        for (var left = 40; ; left--)
        {
            // SQLite keeps pooled connections, and so the database file, open.
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try
            {
                Directory.Delete(Path, recursive: true);
                return;
            }
            // A request can still be ending after its answer was read, and give its connection back just now.
            catch (IOException) when (left > 0)
            {
                Thread.Sleep(50);
            }
        }
    }
}
