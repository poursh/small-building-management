using System.Net;

namespace BuildingApp.Tests;

public class LockoutTests
{
    private const string Wrong = "شماره موبایل یا رمز عبور درست نیست.";
    private const string Locked = "پس از ۵ رمز اشتباه، ورود تا ۱۵ دقیقه بسته است. بعد دوباره تلاش کنید.";

    [Theory]
    [InlineData(TestApp.Resident)]
    [InlineData(TestApp.Unknown)] // A number with no account answers the same way, so it cannot be told apart.
    public async Task The_fifth_wrong_password_locks_for_fifteen_minutes(string phone)
    {
        var clock = new TestClock();
        await using var app = new TestApp(clock);
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");
        var client = app.Client();

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            Assert.Contains(Wrong, await Page(client, phone, "not-the-password"));
        }

        Assert.Contains(Locked, await Page(client, phone, "not-the-password"));
        Assert.Contains(Locked, await Page(client, phone, TestApp.Password));

        clock.Advance(TimeSpan.FromMinutes(15) - TimeSpan.FromSeconds(1));
        Assert.Contains(Locked, await Page(client, phone, TestApp.Password));

        clock.Advance(TimeSpan.FromSeconds(2));
        var after = await TestApp.SignIn(client, phone, TestApp.Password);
        if (phone == TestApp.Resident)
        {
            Assert.Equal(HttpStatusCode.Redirect, after.StatusCode);
        }
        else
        {
            Assert.Contains(Wrong, await TestApp.Read(after));
        }
    }

    [Fact]
    public async Task Four_wrong_passwords_do_not_lock_and_a_success_starts_the_count_again()
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");

        for (var round = 0; round < 2; round++)
        {
            var client = app.Client();
            for (var attempt = 1; attempt <= 4; attempt++)
            {
                await TestApp.SignIn(client, TestApp.Resident, "not-the-password");
            }

            var response = await TestApp.SignIn(client, TestApp.Resident, TestApp.Password);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }
    }

    [Fact]
    public async Task Wrong_passwords_sent_at_the_same_time_are_all_counted()
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");

        var pages = await Task.WhenAll(Enumerable.Range(0, 12)
            .Select(_ => Page(app.Client(), TestApp.Resident, "not-the-password")));

        Assert.Equal(4, pages.Count(page => page.Contains(Wrong)));
        Assert.Equal(8, pages.Count(page => page.Contains(Locked)));
    }

    private static async Task<string> Page(HttpClient client, string phone, string password) =>
        await TestApp.Read(await TestApp.SignIn(client, phone, password));
}
