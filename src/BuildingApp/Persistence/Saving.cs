using BuildingApp.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Persistence;

public static class Saving
{
    private const int ConstraintViolation = 19;

    /// <summary>Whether another unit has this number or name.</summary>
    public static bool IsTaken(this DbSet<Unit> units, string number, int? except = null)
    {
        var key = UnitNumber.Key(number);
        return units.Any(unit => unit.Key == key && unit.Id != except);
    }

    /// <summary>Whether another category has this name, however it is spaced.</summary>
    public static bool IsTaken(this DbSet<ExpenseCategory> categories, string name, int? except = null)
    {
        var key = CategoryName.Key(name);
        return categories.Any(category => category.Key == key && category.Id != except);
    }

    /// <summary>
    /// Saves, or answers false when another request has taken the number or name in the meantime.
    /// </summary>
    public static async Task<bool> TrySaveAsync(this AppDbContext database)
    {
        try
        {
            await database.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException { SqliteErrorCode: ConstraintViolation })
        {
            return false;
        }
    }
}
