using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;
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
