using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Persistence;

public static class ReadingTogether
{
    /// <summary>
    /// Reads everything as it was at one moment, so that a change saved in between is seen as a whole
    /// or not at all. It does not wait for someone who saves, and nobody waits for it.
    /// </summary>
    public static void ReadTogether(this AppDbContext database, Action read)
    {
        database.Database.OpenConnection();
        try
        {
            // Deferred: the one EF Core begins by itself takes the write lock at once.
            using var transaction = ((SqliteConnection)database.Database.GetDbConnection()).BeginTransaction(deferred: true);
            database.Database.UseTransaction(transaction);
            try
            {
                read();
            }
            finally
            {
                database.Database.UseTransaction(null);
            }
        }
        finally
        {
            database.Database.CloseConnection();
        }
    }
}
