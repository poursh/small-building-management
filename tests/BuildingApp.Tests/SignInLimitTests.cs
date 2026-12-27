using System.Data.Common;
using System.Net;
using BuildingApp.Persistence;
using BuildingApp.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

/// <summary>The bounds on counting wrong passwords and on waiting to sign in.</summary>
public class SignInLimitTests
{
    private const string Wrong = "شماره موبایل یا رمز عبور درست نیست.";
    private const string Locked = "ورود تا ۱۵ دقیقه بسته است";
    private const string Busy = "کمی بعد دوباره تلاش کنید";
    private const int Capacity = 3;

    [Theory]
    [InlineData(TestApp.Resident)]
    [InlineData(TestApp.Unknown)]
    public async Task A_flood_of_other_numbers_does_not_remove_a_lock(string phone)
    {
        await using var app = await Small();
        var client = app.Client();
        await Fail(client, phone, 5);

        for (var other = 0; other < Capacity * 3; other++)
        {
            await Fail(client, Other(other), 1);
        }

        Assert.Contains(Locked, await Page(client, phone, TestApp.Password));
        Assert.Equal(Capacity, await Tracked(app));
    }

    [Theory]
    [InlineData(TestApp.Resident)]
    [InlineData(TestApp.Unknown)]
    public async Task A_flood_removes_the_oldest_unlocked_count_of_known_and_unknown_alike(string phone)
    {
        var clock = new TestClock();
        await using var app = await Small(clock);
        var client = app.Client();
        await Fail(client, phone, 4);

        for (var other = 0; other < Capacity; other++)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            await Fail(client, Other(other), 1);
        }

        Assert.Contains(Wrong, await Page(client, phone, "not-the-password"));
        Assert.Equal(Capacity, await Tracked(app));
    }

    [Fact]
    public async Task An_expired_lock_makes_room_before_a_count_does()
    {
        var clock = new TestClock();
        await using var app = await Small(clock);
        var client = app.Client();
        await Fail(client, Other(0), 5);
        clock.Advance(TimeSpan.FromMinutes(16));
        await Fail(client, TestApp.Unknown, 4);
        await Fail(client, Other(1), 1);

        await Fail(client, Other(2), 1);

        Assert.Contains(Locked, await Page(client, TestApp.Unknown, "not-the-password"));
    }

    [Theory]
    [InlineData(TestApp.Resident)]
    [InlineData(TestApp.Unknown)]
    public async Task When_every_place_holds_a_lock_known_and_unknown_numbers_are_both_put_off(string phone)
    {
        var clock = new TestClock();
        await using var app = await Small(clock);
        var client = app.Client();
        for (var other = 0; other < Capacity; other++)
        {
            await Fail(client, Other(other), 5);
        }

        // Also with the right password: otherwise it could be guessed here without being counted.
        Assert.Contains(Busy, await Page(client, phone, "not-the-password"));
        Assert.Contains(Busy, await Page(client, phone, TestApp.Password));
        Assert.Contains(Locked, await Page(client, Other(0), "not-the-password"));
        Assert.Equal(Capacity, await Tracked(app));

        clock.Advance(TimeSpan.FromMinutes(16));
        Assert.Contains(Wrong, await Page(client, phone, "not-the-password"));
    }

    [Fact]
    public async Task A_wrong_password_does_the_same_database_work_for_known_and_unknown_numbers()
    {
        var writes = new Writes();
        await using var app = new TestApp(services: services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(writes)));
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");
        var client = app.Client();

        for (var attempt = 1; attempt <= 6; attempt++)
        {
            writes.Commands.Clear();
            await Fail(client, TestApp.Resident, 1);
            var known = writes.Commands.ToList();
            writes.Commands.Clear();
            await Fail(client, TestApp.Unknown, 1);

            Assert.Equal(known, writes.Commands);
            Assert.Equal(attempt <= 5, known.Count > 0);
        }
    }

    [Fact]
    public async Task When_the_line_is_full_the_visitor_is_asked_to_try_again()
    {
        await using var app = new TestApp(services: services =>
            services.Configure<SignInLimits>(limits => limits.InLine = 1));
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");
        var queue = app.Factory.Services.GetRequiredService<SignInQueue>();
        var client = app.Client();

        using (await queue.EnterAsync(CancellationToken.None))
        {
            Assert.Contains(Busy, await Page(client, TestApp.Resident, TestApp.Password));
            Assert.Contains(Busy, await Page(client, TestApp.Unknown, TestApp.Password));
        }

        var response = await TestApp.SignIn(client, TestApp.Resident, TestApp.Password);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task A_visitor_who_leaves_gives_up_the_place_and_is_not_checked()
    {
        await using var app = new TestApp();
        var queue = app.Factory.Services.GetRequiredService<SignInQueue>();
        var client = app.Client();
        var page = await client.GetStringAsync("/sign-in");

        using (await queue.EnterAsync(CancellationToken.None))
        {
            using var leave = new CancellationTokenSource();
            var request = TestApp.Post(client, "/sign-in", page,
                new() { ["Input.Phone"] = TestApp.Unknown, ["Input.Password"] = "not-the-password" }, leave.Token);
            await Until(() => queue.InLine == 2);

            await leave.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
            await Until(() => queue.InLine == 1);
        }

        Assert.Equal(0, queue.InLine);
        Assert.Equal(0, await Tracked(app));
    }

    private static async Task<TestApp> Small(TestClock? clock = null)
    {
        var app = new TestApp(clock ?? new TestClock(), services =>
            services.Configure<SignInLimits>(limits => limits.TrackedNumbers = Capacity));
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");
        return app;
    }

    private static string Other(int index) => $"0913000{index:0000}";

    private static async Task<string> Page(HttpClient client, string phone, string password) =>
        await TestApp.Read(await TestApp.SignIn(client, phone, password));

    private static async Task Fail(HttpClient client, string phone, int times)
    {
        for (var attempt = 0; attempt < times; attempt++)
        {
            await TestApp.SignIn(client, phone, "not-the-password");
        }
    }

    private static async Task<int> Tracked(TestApp app)
    {
        using var scope = app.Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().SignInFailures.CountAsync();
    }

    private static async Task Until(Func<bool> condition)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        while (!condition())
        {
            await Task.Delay(10, limit.Token);
        }
    }

    /// <summary>The statements that change the database, without their values.</summary>
    private sealed class Writes : DbCommandInterceptor
    {
        public List<string> Commands { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Record(command);
            return ValueTask.FromResult(result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Record(command);
            return ValueTask.FromResult(result);
        }

        private void Record(DbCommand command)
        {
            if (!command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                Commands.Add(command.CommandText);
            }
        }
    }
}
