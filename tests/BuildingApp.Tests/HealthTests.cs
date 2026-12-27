using System.Net;

namespace BuildingApp.Tests;

public class HealthTests
{
    [Fact]
    public async Task Health_address_returns_200()
    {
        using var folder = new TempFolder();
        await using var app = new AppFactory(folder.Path);

        var response = await app.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
