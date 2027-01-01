using System.Net;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.ReportWorld;
using static BuildingApp.Tests.ResidentHomeTests;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

/// <summary>
/// The sign-in is checked and its cookie renewed at each request once time has passed, as it always has on a
/// server. The cookie then sets headers of its own.
/// </summary>
public class DownloadHeaderTests
{
    private const string Backup = "/manager/settings/backup";

    [Theory]
    [InlineData("report")]
    [InlineData("bill of a resident")]
    [InlineData("bill of the manager")]
    [InlineData("backup")]
    [InlineData("all units")]
    public async Task A_download_is_private_and_not_stored_when_the_sign_in_is_renewed(string download)
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await Spend(world, "آب", "1000", "1405/09/10");
        await AddBill(world);
        await ClosedWorld.Close(world);
        var client = download is "report" or "bill of a resident" ? await Resident(world, Owner) : world.Manager;
        var address = download switch
        {
            "report" => "/report/file?month=1405-09",
            "all units" => "/manager/settings/months/1405-09/file",
            "backup" => await MakeBackup(world),
            _ => "/expenses/1/bill",
        };
        world.Clock.Advance(TimeSpan.FromSeconds(1));

        var response = await client.GetAsync(address);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(response.Content.Headers.ContentDisposition);
        // The renewal itself stays.
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith(".AspNetCore.Identity.Application="));
        Assert.Equal("private, no-store", response.Headers.NonValidated["Cache-Control"].ToString());
        Assert.False(response.Headers.Contains("Pragma"));
        Assert.False(response.Content.Headers.Contains("Expires"));
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Theory]
    [InlineData("/report?month=1405-09", HttpStatusCode.OK)]
    [InlineData("/report/file?month=1405-08", HttpStatusCode.NotFound)]
    [InlineData("/manager/settings/months/1405-08/file", HttpStatusCode.NotFound)]
    public async Task A_page_and_a_refusal_keep_the_headers_of_the_sign_in(string address, HttpStatusCode status)
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await ClosedWorld.Close(world);
        var client = address.StartsWith("/manager") ? world.Manager : await Resident(world, Owner);
        world.Clock.Advance(TimeSpan.FromSeconds(1));

        var response = await client.GetAsync(address);

        Assert.Equal(status, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoCache && response.Headers.CacheControl.NoStore);
        Assert.False(response.Headers.CacheControl.Private);
        Assert.True(response.Headers.Contains("Pragma"));
    }

    private static async Task AddBill(SettingsWorld world)
    {
        var folder = Directory.CreateDirectory(Path.Combine(world.App.DataFolder, "bills"));
        await File.WriteAllBytesAsync(Path.Combine(folder.FullName, "one.pdf"), "%PDF-1.7 invented"u8.ToArray());
        await world.InDatabase(async database =>
        {
            (await database.Expenses.SingleAsync()).Bill = "one.pdf";
            return await database.SaveChangesAsync();
        });
    }

    private static async Task<string> MakeBackup(SettingsWorld world)
    {
        var made = await TestApp.Submit(world.Manager, Backup, []);
        return TestApp.PathOf(made.Headers.Location).Replace("?file=", "/");
    }
}
