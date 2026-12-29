using System.Diagnostics;
using System.IO.Compression;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SQLitePCL;

namespace BuildingApp.BackupArchive;

/// <summary>A backup that waits on the server to be downloaded.</summary>
/// <param name="FileName">The name it is downloaded under.</param>
public sealed record PreparedBackup(string Id, string Path, string FileName, long Size, DateTimeOffset Made);

/// <summary>
/// Makes the backup file and keeps it: docs/design/issue-20/notes.md. It holds all personal data and
/// password hashes, so it is kept in the data folder, never under wwwroot, and only one at a time, for
/// an hour at most.
/// </summary>
public sealed class BackupStore(DataFolder folder, TimeProvider clock, ILogger<BackupStore> log) : IDisposable
{
    public static readonly TimeSpan Kept = TimeSpan.FromHours(1);

    private readonly SemaphoreSlim making = new(1);
    private readonly Lock gate = new();
    private PreparedBackup? current;
    private ITimer? expiry;

    /// <summary>Run before the database is copied; for the tests.</summary>
    public Action? Copying { get; set; }

    /// <summary>Run between the copy of the database and that of the bill files; for the tests.</summary>
    public Action? DatabaseCopied { get; set; }

    private string Folder => Path.Combine(folder.Root, "backup");

    /// <summary>Removes the file that is kept, and whatever an earlier run left behind.</summary>
    public void RemoveAll()
    {
        lock (gate)
        {
            current = null;
            expiry?.Dispose();
            expiry = null;
            if (Directory.Exists(Folder))
            {
                foreach (var file in Directory.GetFiles(Folder))
                {
                    Delete(file);
                }
            }
        }
    }

    /// <summary>The kept backup with this id; null when it is no longer on the server.</summary>
    public PreparedBackup? Find(string id)
    {
        lock (gate)
        {
            if (current is not null && clock.GetUtcNow() - current.Made >= Kept)
            {
                RemoveAll();
            }

            return current?.Id == id && File.Exists(current.Path) ? current : null;
        }
    }

    /// <summary>Makes a new backup in place of the kept one; null when it could not be made.</summary>
    public async Task<PreparedBackup?> MakeAsync()
    {
        await making.WaitAsync();
        try
        {
            RemoveAll();
            var made = await Task.Run(Make);
            lock (gate)
            {
                current = made;
                expiry = clock.CreateTimer(_ => RemoveAll(), null, Kept, Timeout.InfiniteTimeSpan);
            }

            return made;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SqliteException)
        {
            log.LogError(exception, "The backup could not be made.");
            return null;
        }
        finally
        {
            making.Release();
        }
    }

    private PreparedBackup Make()
    {
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(Folder);
        }
        else
        {
            // For the application's own user only.
            Directory.CreateDirectory(Folder,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        var id = Guid.NewGuid().ToString("N");
        var database = Path.Combine(Folder, $"{id}.db");
        var zip = Path.Combine(Folder, $"{id}.zip");
        var complete = false;
        try
        {
            // A bill replaced between the copy of the database and the copy of the files leaves the
            // database naming a file that is gone. Both are then copied again.
            for (var attempt = 1; ; attempt++)
            {
                DeleteDatabase(database);
                Delete(zip);
                Copying?.Invoke();
                CopyDatabase(database);
                DatabaseCopied?.Invoke();
                var bills = WriteZip(zip, database);
                var missing = BillsOf(database).Where(bill => !bills.Contains(bill)).Distinct().ToList();
                if (missing.Count == 0)
                {
                    break;
                }

                if (attempt == 3)
                {
                    // The file was lost before this backup: the rest is still worth keeping.
                    log.LogWarning("The backup is made without bill files that the database names: {Bills}",
                        string.Join(", ", missing));
                    break;
                }
            }

            var today = JalaliDate.Today(clock);
            var prepared = new PreparedBackup(id, zip, $"backup-{today.Year:0000}{today.Month:00}{today.Day:00}.zip",
                new FileInfo(zip).Length, clock.GetUtcNow());
            complete = true;
            return prepared;
        }
        finally
        {
            DeleteDatabase(database);
            if (!complete)
            {
                Delete(zip);
            }
        }
    }

    // Not pooled, so that the files are closed, and the copy is whole in one file, when this is done.
    private static string Connection(string path, SqliteOpenMode mode) =>
        new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString();

    // SQLite's backup facility, which gives the database as it was at one moment while it is in use.
    // SqliteConnection.BackupDatabase does not try again when the database is busy.
    private void CopyDatabase(string to)
    {
        using var source = new SqliteConnection(Connection(folder.Database, SqliteOpenMode.ReadWrite));
        using var copy = new SqliteConnection(Connection(to, SqliteOpenMode.ReadWriteCreate));
        source.Open();
        copy.Open();
        var waited = Stopwatch.StartNew();
        int result;
        // A new backup for each try. A step can answer an extended form of busy, such as
        // SQLITE_BUSY_RECOVERY, after which SQLite answers the same to every further step of that backup.
        while (((result = CopyOnce(source, copy)) & 0xFF) is raw.SQLITE_BUSY or raw.SQLITE_LOCKED
            && waited.Elapsed < TimeSpan.FromSeconds(30))
        {
            Thread.Sleep(50);
        }

        if (result != raw.SQLITE_DONE)
        {
            throw new SqliteException($"The database could not be copied (SQLite error {result}).", result);
        }
    }

    // Answers what SQLite says of the copy: done, or why not.
    private static int CopyOnce(SqliteConnection source, SqliteConnection copy)
    {
        using var backup = raw.sqlite3_backup_init(copy.Handle, "main", source.Handle, "main");
        if (backup.IsInvalid)
        {
            SqliteException.ThrowExceptionForRC(raw.sqlite3_errcode(copy.Handle), copy.Handle);
        }

        return raw.sqlite3_backup_step(backup, -1);
    }

    // The database and the bill files; answers the names of the bill files it took.
    private HashSet<string> WriteZip(string path, string database)
    {
        var bills = new HashSet<string>();
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        zip.CreateEntryFromFile(database, Path.GetFileName(folder.Database), CompressionLevel.Fastest);
        foreach (var file in Directory.GetFiles(folder.BillImages))
        {
            try
            {
                using var content = new FileStream(
                    file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var name = Path.GetFileName(file);
                using var entry = zip.CreateEntry($"bills/{name}", CompressionLevel.Fastest).Open();
                content.CopyTo(entry);
                bills.Add(name);
            }
            catch (FileNotFoundException)
            {
                // Removed since the folder was listed.
            }
        }

        return bills;
    }

    private static List<string> BillsOf(string database)
    {
        using var copy = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            // Not read only, which would leave the -wal and -shm files of the copy behind.
            .UseSqlite(Connection(database, SqliteOpenMode.ReadWrite)).Options);
        return [.. copy.Expenses.Where(expense => expense.Bill != null).Select(expense => expense.Bill!)];
    }

    // With what SQLite keeps beside a database that is open.
    private void DeleteDatabase(string path)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" })
        {
            Delete(path + suffix);
        }
    }

    private void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            log.LogWarning(exception, "A backup file could not be removed.");
        }
    }

    public void Dispose()
    {
        expiry?.Dispose();
        making.Dispose();
    }
}
