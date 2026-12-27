using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

public class ManagerCommandTests
{
    [Fact]
    public async Task It_creates_a_manager_who_can_sign_in_and_stores_no_password()
    {
        await using var app = new TestApp();

        var (code, output) = await Run(app, "۰۹۱۲۰۰۰۰۰۰۱", "first-pass-۱۲۳");

        Assert.Equal(0, code);
        Assert.DoesNotContain("first-pass", output);
        var response = await TestApp.SignIn(app.Client(), TestApp.Manager, "first-pass-123");
        Assert.Equal("/manager", TestApp.PathOf(response.Headers.Location));

        using var scope = app.Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await users.FindByNameAsync(TestApp.Manager);
        Assert.DoesNotContain("first-pass", user!.PasswordHash);
    }

    [Fact]
    public async Task Run_again_it_resets_the_password_removes_a_lock_and_keeps_the_resident_role()
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Both, TestApp.Password, "Resident");
        var client = app.Client();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await TestApp.SignIn(client, TestApp.Both, "not-the-password");
        }

        var (code, _) = await Run(app, TestApp.Both, "second-pass-1");

        Assert.Equal(0, code);
        var old = await TestApp.SignIn(app.Client(), TestApp.Both, TestApp.Password);
        Assert.Equal(HttpStatusCode.OK, old.StatusCode);
        var signedIn = app.Client();
        var response = await TestApp.SignIn(signedIn, TestApp.Both, "second-pass-1");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await signedIn.GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await signedIn.GetAsync("/manager")).StatusCode);
    }

    [Theory]
    [InlineData("12345", "long-enough-1")]
    [InlineData("not-a-phone", "long-enough-1")]
    [InlineData(TestApp.Manager, "short12")]
    public async Task It_refuses_a_bad_phone_number_or_a_short_password(string phone, string password)
    {
        await using var app = new TestApp();

        var (code, _) = await Run(app, phone, password);

        Assert.NotEqual(0, code);
        using var scope = app.Factory.Services.CreateScope();
        Assert.Empty(scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>().Users);
    }

    [Theory]
    [InlineData("set-manager", TestApp.Manager, "-pass=word/1", 0)] // Not read as a setting.
    [InlineData("set-manager", TestApp.Manager, "short12", 1)]
    public async Task The_command_line_runs_it_and_ends_without_serving(string name, string phone, string password, int expected)
    {
        using var folder = new TempFolder();
        var start = new ProcessStartInfo("dotnet", [typeof(Program).Assembly.Location, name, phone, password])
        {
            WorkingDirectory = folder.Path,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment["DataFolder"] = Path.Combine(folder.Path, "data");

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await process.WaitForExitAsync(limit.Token);

        Assert.True(process.ExitCode == expected, await output + await errors);
    }

    private static async Task<(int Code, string Output)> Run(TestApp app, string phone, string password)
    {
        var output = new StringWriter();
        var code = await ManagerCommand.RunAsync(app.Factory.Services, [phone, password], output);
        return (code, output.ToString());
    }
}
