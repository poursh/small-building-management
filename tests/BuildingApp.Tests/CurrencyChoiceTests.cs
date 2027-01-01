using System.Collections.Concurrent;
using System.Data.Common;
using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using BuildingApp.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using static BuildingApp.Tests.CurrencySteps;

namespace BuildingApp.Tests;

// The switch of docs/design/issue-83/notes.md, and where the choice is kept.
public class CurrencyChoiceTests
{
    private const string Changed = "/account?changed=currency";

    [Theory]
    [InlineData(TestApp.Manager)]
    [InlineData(TestApp.Resident)] // Holds no unit.
    [InlineData(TestApp.Both)]
    public async Task Everyone_has_the_switch_below_the_appearance_with_rial_active(string visitor)
    {
        await using var app = new TestApp();

        var html = await Get(await app.SignedIn(visitor), "/account");

        Assert.Matches("(?s)<legend>ظاهر برنامه</legend>.*?</form>\\s*<form method=\"post\" class=\"appearance\"[^>]*>", html);
        Assert.Matches("(?s)<legend>واحد پول</legend>.*?</form>\\s*<form method=\"post\"[^>]*>.*?>خروج از حساب</button>", html);
        Assert.Contains("<fieldset aria-describedby=\"currency-help\">", html);
        Assert.Contains("<p id=\"currency-help\" class=\"field-help\">مبلغ‌ها را به ریال می‌بینید و می‌نویسید. این انتخاب با حساب شماست و روی همه دستگاه‌ها یکی است.</p>", html);
        Assert.Equal(["rial true <span aria-hidden=\"true\">✓ </span>ریال", "toman false تومان"], Options(html));
        Assert.DoesNotContain(" autofocus", html);
    }

    [Fact]
    public async Task A_choice_is_marked_has_the_focus_and_can_be_taken_back()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var response = await Choose(client, "toman");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(Changed, TestApp.PathOf(response.Headers.Location));
        var html = await Get(client, Changed);
        Assert.Equal(["rial false ریال", "toman true <span aria-hidden=\"true\">✓ </span>تومان"], Options(html));
        Assert.Contains(">مبلغ‌ها را به تومان می‌بینید و می‌نویسید. این انتخاب با حساب شماست و روی همه دستگاه‌ها یکی است.</p>", html);
        Assert.Matches("name=\"currency\" value=\"toman\"[^>]* autofocus", html);
        Assert.Single(Regex.Matches(html, " autofocus"));
        Assert.Equal(2, Regex.Matches(html, "<button type=\"submit\" name=\"currency\"[^>]*tabindex=\"0\"").Count);

        await Choose(client, "rial");

        Assert.Equal("rial", Active(await Get(client, "/account")));
        Assert.Empty(await Claims(app));
    }

    [Theory]
    [InlineData(TestApp.Both, "/account?view=resident", "/account?view=resident&changed=currency")]
    [InlineData(TestApp.Both, "/account?view=resident&unit=7&changed=appearance", "/account?view=resident&unit=7&changed=currency")]
    [InlineData(TestApp.Both, "/account", Changed)]
    [InlineData(TestApp.Resident, "/account?view=//elsewhere.example&unit=//elsewhere.example", Changed)]
    public async Task The_way_back_keeps_the_side_and_the_unit(string visitor, string from, string to)
    {
        await using var app = new TestApp();

        var response = await Choose(await app.SignedIn(visitor), "toman", from);

        Assert.Equal(to, TestApp.PathOf(response.Headers.Location));
    }

    [Theory]
    [InlineData("rial", "blue")]
    [InlineData("toman", "blue")]
    [InlineData("toman", "")]
    [InlineData("toman", "RIAL")]
    [InlineData("toman", "ریال")]
    [InlineData("toman", null)]
    public async Task An_unknown_or_missing_value_changes_nothing(string before, string? asked)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        await Choose(client, before);

        var response = await Choose(client, asked);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(before, Active(await Get(client, "/account")));
    }

    [Fact]
    public async Task A_request_cannot_name_another_account_or_come_without_its_token()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        var other = await app.SignedIn(TestApp.Manager);
        var otherId = await InDatabase(app, database =>
            database.Users.Where(user => user.UserName == TestApp.Manager).Select(user => user.Id).SingleAsync());

        await Choose(client, "toman", $"/account?user={otherId}&id={otherId}", new()
        {
            ["user"] = otherId, ["id"] = otherId, ["UserId"] = otherId, ["phone"] = TestApp.Manager, ["Input.Phone"] = TestApp.Manager,
        });
        var bare = await other.PostAsync("/account", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["_handler"] = "currency", ["currency"] = "toman" }));

        Assert.Equal(HttpStatusCode.BadRequest, bare.StatusCode);
        Assert.Equal("toman", Active(await Get(client, "/account")));
        Assert.Equal("rial", Active(await Get(other, "/account")));
    }

    [Fact]
    public async Task The_choice_follows_the_account_to_every_session_and_signs_nobody_out()
    {
        var clock = new TestClock();
        await using var app = new TestApp(clock);
        var first = await app.SignedIn(TestApp.Resident);
        var second = app.Client();
        await TestApp.SignIn(second, TestApp.Resident, TestApp.Password);
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal("rial", Active(await Get(second, "/account")));

        await Choose(first, "toman");
        clock.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal("toman", Active(await Get(second, "/account")));
        var third = app.Client();
        await TestApp.SignIn(third, TestApp.Resident, TestApp.Password);
        Assert.Equal("toman", Active(await Get(third, "/account")));
        await TestApp.Submit(third, "/account", new()); // Signs out.
        await TestApp.SignIn(third, TestApp.Resident, TestApp.Password);
        Assert.Equal("toman", Active(await Get(third, "/account")));

        await Choose(second, "rial");
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal("rial", Active(await Get(first, "/account")));
    }

    [Fact]
    public async Task The_choice_survives_a_new_password_and_a_restart()
    {
        using var folder = new TempFolder();
        await using (var factory = new AppFactory(folder.Path))
        {
            await AddResident(factory);
            var client = NoRedirects(factory);
            await TestApp.SignIn(client, TestApp.Resident, TestApp.Password);
            await Choose(client, "toman");
            var changed = await TestApp.Submit(client, "/account/password", new()
            {
                ["Input.Current"] = TestApp.Password, ["Input.Replacement"] = "sample-pass-2", ["Input.Repeat"] = "sample-pass-2",
            });
            Assert.Equal(HttpStatusCode.Redirect, changed.StatusCode);
            Assert.Equal("toman", Active(await Get(client, "/account")));
        }

        await using var restarted = new AppFactory(folder.Path);
        var later = NoRedirects(restarted);
        await TestApp.SignIn(later, TestApp.Resident, "sample-pass-2");
        Assert.Equal("toman", Active(await Get(later, "/account")));
    }

    [Fact]
    public async Task Choosing_twice_keeps_one_claim_and_duplicates_count_as_one()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        await Choose(client, "toman");
        await Choose(client, "toman");
        Assert.Single(await Claims(app));

        await InDatabase(app, async database =>
        {
            var claim = await database.UserClaims.SingleAsync();
            database.UserClaims.Add(new() { UserId = claim.UserId, ClaimType = claim.ClaimType, ClaimValue = claim.ClaimValue });
            return await database.SaveChangesAsync();
        });
        Assert.Equal("toman", Active(await Get(client, "/account")));

        await Choose(client, "rial");

        Assert.Empty(await Claims(app));
        Assert.Equal("rial", Active(await Get(client, "/account")));
    }

    [Fact]
    public async Task Choices_sent_at_once_are_all_answered_and_leave_one_claim()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        var page = await client.GetStringAsync("/account");

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Send(client, page, "toman")));

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.Redirect, answer.StatusCode));
        Assert.Single(await Claims(app));
    }

    // Only the choice changes: the stamp that ends other sessions stays, and so do other claims.
    [Fact]
    public async Task A_choice_changes_neither_the_security_stamp_nor_other_claims()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        var stamp = await InDatabase(app, database => database.Users.Select(user => user.SecurityStamp).SingleAsync());
        await InDatabase(app, async database =>
        {
            database.UserClaims.Add(new() { UserId = (await database.Users.SingleAsync()).Id, ClaimType = "other", ClaimValue = "x" });
            return await database.SaveChangesAsync();
        });

        await Choose(client, "toman");
        await Choose(client, "rial");

        Assert.Equal(stamp, await InDatabase(app, database => database.Users.Select(user => user.SecurityStamp).SingleAsync()));
        Assert.Equal(["other"], (await Claims(app)).Select(claim => claim.Type));
    }

    [Fact]
    public async Task The_choice_costs_a_page_no_query()
    {
        var commands = new Commands();
        await using var app = new TestApp(services: services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(commands)));
        var client = await app.SignedIn(TestApp.Manager);

        async Task<List<string>> Of(string address)
        {
            commands.Sent.Clear();
            await Get(client, address);
            return [.. commands.Sent];
        }

        var rial = await Of("/manager");
        await Choose(client, "toman");
        var toman = await Of("/manager");

        Assert.Equal(rial, toman);
        Assert.Single(toman, command => command.Contains("AspNetUserClaims"));
    }

    private static IEnumerable<string> Options(string html) =>
        Regex.Matches(html, "<button type=\"submit\" name=\"currency\" value=\"([^\"]*)\" aria-pressed=\"([^\"]*)\"[^>]*>(.*?)</button>", RegexOptions.Singleline)
            .Select(button => $"{button.Groups[1].Value} {button.Groups[2].Value} {button.Groups[3].Value.Trim()}");

    private static string Active(string html) =>
        Assert.Single(Options(html), option => option.Contains(" true ")).Split(' ')[0];

    private static Task<List<Claim>> Claims(TestApp app) => InDatabase(app, async database =>
        (await database.UserClaims.ToListAsync()).Select(claim => claim.ToClaim()).ToList());

    private static async Task<T> InDatabase<T>(TestApp app, Func<AppDbContext, Task<T>> read)
    {
        using var scope = app.Factory.Services.CreateScope();
        return await read(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private static HttpClient NoRedirects(AppFactory factory) =>
        factory.CreateClient(new() { AllowAutoRedirect = false });

    private static async Task AddResident(AppFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = new IdentityUser { UserName = TestApp.Resident };
        Assert.True((await users.CreateAsync(user, TestApp.Password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, "Resident")).Succeeded);
    }

    private sealed class Commands : DbCommandInterceptor
    {
        public ConcurrentQueue<string> Sent { get; } = [];

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            Sent.Enqueue(command.CommandText);
            return result;
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Sent.Enqueue(command.CommandText);
            return ValueTask.FromResult(result);
        }
    }
}
