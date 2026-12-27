using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BuildingApp.Tests;

/// <summary>Runs the application against a throwaway data folder.</summary>
public sealed class AppFactory(string dataFolder) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("DataFolder", dataFolder);
}
