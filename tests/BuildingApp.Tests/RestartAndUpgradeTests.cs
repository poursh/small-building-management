using System.Net;
using BuildingApp.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

public class RestartAndUpgradeTests
{
    [Fact]
    public async Task A_user_stays_signed_in_when_the_application_restarts()
    {
        await using var first = new TestApp();
        var client = await first.SignedIn(TestApp.Resident);
        var page = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);

        var signedIn = await TestApp.SignIn(first.Client(), TestApp.Resident, TestApp.Password);
        var cookie = signedIn.Headers.GetValues("Set-Cookie")
            .Single(value => value.StartsWith(".AspNetCore.Identity.Application=")).Split(';')[0];
        Assert.NotEmpty(Directory.GetFiles(Path.Combine(first.DataFolder, "keys"), "*.xml"));

        await using var second = new AppFactory(first.DataFolder);
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Cookie", cookie);
        var response = await second.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false })
            .SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_data_folder_from_before_sign_in_is_upgraded_and_keeps_its_records()
    {
        using var folder = new TempFolder();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={Path.Combine(folder.Path, "building.db")}").Options;
        await using (var old = new AppDbContext(options))
        {
            await old.GetService<IMigrator>().MigrateAsync("20261227191354_InitialCreate");
            await old.Database.ExecuteSqlRawAsync(
                "INSERT INTO Settings (Key, Value) VALUES ('sample', 'invented value')");
        }

        await using var app = new AppFactory(folder.Path);
        using var scope = app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal("invented value", (await database.Settings.SingleAsync()).Value);
        Assert.Equal(["Manager", "Resident"], await database.Roles.Select(role => role.Name).Order().ToListAsync());
    }

    [Fact]
    public async Task A_data_folder_from_before_units_is_upgraded_and_keeps_its_accounts()
    {
        using var folder = new TempFolder();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={Path.Combine(folder.Path, "building.db")}").Options;
        await using (var old = new AppDbContext(options))
        {
            await old.GetService<IMigrator>().MigrateAsync("20261227205252_AddSignInFailures");
            await old.Database.ExecuteSqlRawAsync(
                "INSERT INTO Settings (Key, Value) VALUES ('sample', 'invented value')");
        }

        await using var app = new AppFactory(folder.Path);
        using var scope = app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal("invented value", (await database.Settings.SingleAsync()).Value);
        database.Units.Add(new Unit { Number = "1", Weight = 1.25m });
        await database.SaveChangesAsync();
        database.ChangeTracker.Clear();
        Assert.Equal(1.25m, (await database.Units.SingleAsync()).Weight);
    }

    [Fact]
    public async Task A_data_folder_from_before_residents_is_upgraded_and_keeps_its_units()
    {
        using var folder = new TempFolder();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={Path.Combine(folder.Path, "building.db")}").Options;
        await using (var old = new AppDbContext(options))
        {
            await old.GetService<IMigrator>().MigrateAsync("20261228065259_AddUnits");
            await old.Database.ExecuteSqlRawAsync("INSERT INTO Units (Number, Key, Weight) VALUES ('3', '3', 150)");
        }

        await using var app = new AppFactory(folder.Path);
        using var scope = app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var unit = await database.Units.SingleAsync();
        Assert.Equal(("3", 1.5m, false), (unit.Number, unit.Weight, unit.IsEmpty));
        Assert.Empty(await database.Holdings.ToListAsync());
    }
}
