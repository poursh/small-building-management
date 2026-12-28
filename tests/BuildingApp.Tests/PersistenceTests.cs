using System.Globalization;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

public class PersistenceTests
{
    [Fact]
    public async Task A_record_is_still_there_after_the_application_restarts()
    {
        using var folder = new TempFolder();

        await using (var first = new AppFactory(folder.Path))
        {
            using var scope = first.Services.CreateScope();
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            database.Settings.Add(new Setting { Key = "sample", Value = "invented value" });
            await database.SaveChangesAsync();
        }

        await using var second = new AppFactory(folder.Path);
        using var secondScope = second.Services.CreateScope();
        var reopened = secondScope.ServiceProvider.GetRequiredService<AppDbContext>();

        var setting = await reopened.Settings.SingleAsync(s => s.Key == "sample");
        Assert.Equal("invented value", setting.Value);
    }

    // Under a Persian culture dates are formatted in the Persian calendar; none of that may get
    // into the database's own definitions.
    [Fact]
    public async Task A_new_database_is_the_same_on_a_server_set_to_Persian()
    {
        using var folder = new TempFolder();
        CultureInfo.CurrentCulture = new CultureInfo("fa-IR");
        Assert.IsType<PersianCalendar>(CultureInfo.CurrentCulture.DateTimeFormat.Calendar);
        // Without the shared caches, so that the model is built here and not taken from another test.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={Path.Combine(folder.Path, "building.db")};Pooling=False")
            .EnableServiceProviderCaching(false)
            .Options;
        await using var database = new AppDbContext(options);

        await database.Database.MigrateAsync();

        Assert.False(database.Database.HasPendingModelChanges());
        var check = database.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Holding))!
            .GetCheckConstraints().Single();
        Assert.Contains("'2026-11-22'", check.Sql);
    }

    [Fact]
    public void The_model_has_no_changes_missing_from_the_migrations()
    {
        using var folder = new TempFolder();
        using var app = new AppFactory(folder.Path);
        using var scope = app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.False(database.Database.HasPendingModelChanges());
    }
}
