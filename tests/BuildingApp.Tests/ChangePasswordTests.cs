using System.Net;
using System.Security.Claims;
using BuildingApp.Persistence;
using BuildingApp.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

public class ChangePasswordTests
{
    private const string Address = "/account/password";
    private const string New = "other-pass-2";
    private const string Summary = "رمز تغییر نکرد. موارد زیر را درست کنید.";
    private const string WrongCurrent = "رمز فعلی درست نیست.";
    private const string Mismatch = "تکرار با رمز تازه یکی نیست.";
    private const string Success = "✓ رمز عبور تغییر کرد.";
    private const string Short = "رمز تازه باید دست‌کم ۸ نویسه باشد.";
    private const string Locked = "پس از ۵ رمز اشتباه، ورود تا ۱۵ دقیقه بسته است. بعد دوباره تلاش کنید.";
    private const string Busy = "اکنون ورود ممکن نیست. کمی بعد دوباره تلاش کنید.";

    [Fact]
    public async Task The_page_is_the_approved_form_and_is_empty()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var html = await TestApp.Read(await client.GetAsync(Address));

        Assert.Contains("<h1>تغییر رمز عبور</h1>", html);
        Assert.Contains("<a href=\"/account?view=resident\">→ بازگشت</a>", html);
        Assert.Contains(">رمز فعلی</label>", html);
        Assert.Contains(">رمز تازه</label>", html);
        Assert.Contains(">تکرار رمز تازه</label>", html);
        Assert.Contains("دست‌کم ۸ نویسه", html);
        Assert.Contains(">ذخیره رمز</button>", html);
        Assert.DoesNotContain(Success, html);
        Assert.DoesNotContain(Summary, html);
        Assert.DoesNotContain("aria-invalid", html);
    }

    [Theory]
    [InlineData(TestApp.Resident)]
    [InlineData(TestApp.Manager)]
    [InlineData(TestApp.Both)]
    public async Task A_change_replaces_the_password_and_keeps_this_device_signed_in(string phone)
    {
        var clock = new TestClock();
        await using var app = new TestApp(clock);
        var client = await app.SignedIn(phone);

        var response = await Change(client, TestApp.Password, New, New);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var cookie = response.Headers.GetValues("Set-Cookie")
            .Single(value => value.StartsWith(".AspNetCore.Identity.Application="));
        Assert.Contains("expires=", cookie);
        var html = await TestApp.Read(await client.GetAsync(response.Headers.Location));
        Assert.Contains(Success, html);
        Assert.Contains("role=\"status\"", html);
        Assert.Contains(">ذخیره رمز</button>", html);
        Assert.DoesNotContain(New, html);
        clock.Advance(TimeSpan.FromMinutes(31));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/account")).StatusCode);
        Assert.False(await SignsIn(app, phone, TestApp.Password));
        Assert.True(await SignsIn(app, phone, New));
    }

    [Fact]
    public async Task Other_devices_are_signed_out_at_the_next_check()
    {
        var clock = new TestClock();
        await using var app = new TestApp(clock);
        var here = await app.SignedIn(TestApp.Resident);
        var there = app.Client();
        await TestApp.SignIn(there, TestApp.Resident, TestApp.Password);

        await Change(here, TestApp.Password, New, New);
        clock.Advance(TimeSpan.FromMinutes(31));

        var response = await there.GetAsync("/account");
        Assert.StartsWith("/sign-in", TestApp.PathOf(response.Headers.Location));
    }

    [Theory]
    [InlineData("not-the-password", New, New, WrongCurrent)]
    [InlineData(TestApp.Password, New, "other-pass-3", Mismatch)]
    [InlineData(TestApp.Password, "short-7", "short-7", Short)]
    [InlineData("", New, New, "رمز فعلی را وارد کنید.")]
    [InlineData(TestApp.Password, "", "", "رمز تازه را وارد کنید.")]
    [InlineData(TestApp.Password, "        ", "        ", "رمز تازه را وارد کنید.")]
    [InlineData(TestApp.Password, New, "", "تکرار رمز تازه را وارد کنید.")]
    public async Task A_wrong_field_is_named_and_nothing_changes(
        string current, string replacement, string repeat, string message)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var response = await Change(client, current, replacement, repeat);
        var html = await TestApp.Read(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(Summary, html);
        Assert.Contains(message, html);
        Assert.Contains("aria-invalid=\"true\"", html);
        Assert.DoesNotContain(Success, html);
        Assert.DoesNotContain("not-the-password", html);
        Assert.DoesNotContain(New, html);
        Assert.True(await SignsIn(app, TestApp.Resident, TestApp.Password));
    }

    [Fact]
    public async Task Every_wrong_field_has_its_message()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var html = await TestApp.Read(await Change(client, "not-the-password", "short-7", "short-8"));

        Assert.Contains(WrongCurrent, html);
        Assert.Contains(Short, html);
        Assert.Contains(Mismatch, html);
    }

    [Theory]
    [InlineData("pass1234567", "pass۱۲۳۴۵۶۷", "new٧٦٥٤٣٢١", "new۷۶۵۴۳۲۱", "new7654321")]
    [InlineData("pass۱۲۳۴۵۶۷", "pass١٢٣٤٥٦٧", "new7654321", "new٧٦٥٤٣٢١", "new۷۶۵۴۳۲۱")]
    public async Task Persian_Arabic_and_Latin_digits_are_the_same(
        string created, string current, string replacement, string repeat, string later)
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Resident, created, "Resident");
        var client = app.Client();
        await TestApp.SignIn(client, TestApp.Resident, created);

        var response = await Change(client, current, replacement, repeat);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.True(await SignsIn(app, TestApp.Resident, later));
    }

    [Fact]
    public async Task The_fifth_wrong_current_password_locks_this_page_and_sign_in()
    {
        var clock = new TestClock();
        await using var app = new TestApp(clock);
        var client = await app.SignedIn(TestApp.Resident);

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            Assert.Contains(WrongCurrent, await Page(client, "not-the-password"));
        }

        Assert.Contains(Locked, await Page(client, "not-the-password"));
        var right = await Page(client, TestApp.Password);
        Assert.Contains(Locked, right);
        Assert.DoesNotContain(Success, right);
        Assert.Contains("ورود تا ۱۵ دقیقه", await TestApp.Read(
            await TestApp.SignIn(app.Client(), TestApp.Resident, TestApp.Password)));

        clock.Advance(TimeSpan.FromMinutes(16));
        Assert.Equal(HttpStatusCode.Redirect, (await Change(client, TestApp.Password, New, New)).StatusCode);
    }

    [Fact]
    public async Task Wrong_passwords_at_sign_in_and_here_are_counted_together()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await TestApp.SignIn(app.Client(), TestApp.Resident, "not-the-password");
        }

        Assert.Contains(Locked, await Page(client, "not-the-password"));
    }

    [Fact]
    public async Task A_wrong_current_password_counts_when_the_new_ones_are_wrong_too()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            await Change(client, "not-the-password", "", "");
        }

        Assert.Contains(Locked, await TestApp.Read(await Change(client, TestApp.Password, "", "")));
    }

    [Fact]
    public async Task A_right_current_password_starts_the_count_again()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        for (var round = 0; round < 2; round++)
        {
            for (var attempt = 1; attempt <= 4; attempt++)
            {
                Assert.Contains(WrongCurrent, await Page(client, "not-the-password"));
            }

            Assert.Contains(Mismatch, await TestApp.Read(
                await Change(client, TestApp.Password, New, "other-pass-3")));
        }
    }

    [Fact]
    public async Task Wrong_current_passwords_sent_at_the_same_time_are_all_counted()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        var form = await client.GetStringAsync(Address);

        var pages = await Task.WhenAll(Enumerable.Range(0, 12).Select(async _ => await TestApp.Read(
            await TestApp.Post(client, Address, form, Fields("not-the-password", New, New)))));

        Assert.Equal(4, pages.Count(page => page.Contains(WrongCurrent)));
        Assert.Equal(8, pages.Count(page => page.Contains(Locked)));
    }

    [Fact]
    public async Task This_page_waits_in_the_same_line_as_sign_in()
    {
        await using var app = new TestApp(services: services =>
            services.Configure<SignInLimits>(limits => limits.InLine = 1));
        var client = await app.SignedIn(TestApp.Resident);
        var queue = app.Factory.Services.GetRequiredService<SignInQueue>();

        using (await queue.EnterAsync(CancellationToken.None))
        {
            var html = await Page(client, TestApp.Password);
            Assert.Contains(Busy, html);
            Assert.DoesNotContain(Success, html);
        }

        Assert.True(await SignsIn(app, TestApp.Resident, TestApp.Password));
    }

    [Fact]
    public async Task With_no_room_to_count_a_wrong_password_none_is_checked()
    {
        await using var app = new TestApp(services: services =>
            services.Configure<SignInLimits>(limits => limits.TrackedNumbers = 1));
        var client = await app.SignedIn(TestApp.Resident);
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            await TestApp.SignIn(app.Client(), TestApp.Unknown, "not-the-password");
        }

        Assert.Contains(Busy, await Page(client, TestApp.Password));
        Assert.Contains(Busy, await Page(client, "not-the-password"));
    }

    [Fact]
    public async Task Only_the_own_password_changes()
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Manager, TestApp.Password, "Manager");
        var client = await app.SignedIn(TestApp.Resident);
        var fields = Fields(TestApp.Password, New, New);
        fields["Input.Phone"] = TestApp.Manager;
        fields["Input.UserName"] = TestApp.Manager;

        var response = await TestApp.Submit(client, $"{Address}?phone={TestApp.Manager}", fields);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.True(await SignsIn(app, TestApp.Manager, TestApp.Password));
        Assert.True(await SignsIn(app, TestApp.Resident, New));
    }

    [Fact]
    public async Task A_failed_save_from_the_success_address_does_not_claim_success()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var html = await TestApp.Read(await TestApp.Submit(
            client, $"{Address}?saved=true", Fields("not-the-password", New, New)));

        Assert.Contains(WrongCurrent, html);
        Assert.DoesNotContain(Success, html);
    }

    [Fact]
    public async Task A_mistyped_success_address_shows_the_plain_page()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var response = await client.GetAsync($"{Address}?saved=abc");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain(Success, await TestApp.Read(response));
    }

    [Fact]
    public async Task A_post_without_the_antiforgery_token_changes_nothing()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);
        var fields = Fields(TestApp.Password, New, New);
        fields["_handler"] = "change-password";

        var response = await client.PostAsync(Address, new FormUrlEncodedContent(fields));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(await SignsIn(app, TestApp.Resident, TestApp.Password));
    }

    [Theory]
    [InlineData(TestApp.Resident, "/account", "?view=resident")]
    [InlineData(TestApp.Manager, "/account", "")]
    [InlineData(TestApp.Both, "/account", "")]
    [InlineData(TestApp.Both, "/account?view=resident", "?view=resident")]
    public async Task The_account_menu_links_here_and_the_view_is_kept(string visitor, string menu, string query)
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(visitor);

        var account = await TestApp.Read(await client.GetAsync(menu));
        var page = await TestApp.Read(await client.GetAsync(Address + query));

        Assert.Contains($"href=\"{Address}{query}\">تغییر رمز عبور</a>", account);
        Assert.Contains($"<a href=\"/account{query}\">→ بازگشت</a>", page);
    }

    [Fact]
    public async Task The_password_is_read_again_after_the_turn_is_taken()
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");
        using var request = app.Factory.Services.CreateScope();
        var users = request.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        // Loaded and remembered, as by the security stamp check earlier in a request.
        var user = await users.FindByNameAsync(TestApp.Resident);
        var signedIn = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user!.Id)], "test"));
        using (var elsewhere = app.Factory.Services.CreateScope())
        {
            var others = elsewhere.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var same = (await others.FindByIdAsync(user.Id))!;
            Assert.True((await others.ChangePasswordAsync(same, TestApp.Password, New)).Succeeded);
        }

        var outcome = await request.ServiceProvider.GetRequiredService<PasswordChange>()
            .ChangeAsync(signedIn, TestApp.Password, null, CancellationToken.None);

        Assert.Equal(PasswordChangeOutcome.WrongCurrent, outcome);
    }

    private static Dictionary<string, string> Fields(string current, string replacement, string repeat) => new()
    {
        ["Input.Current"] = current,
        ["Input.Replacement"] = replacement,
        ["Input.Repeat"] = repeat,
    };

    private static Task<HttpResponseMessage> Change(
        HttpClient client, string current, string replacement, string repeat) =>
        TestApp.Submit(client, Address, Fields(current, replacement, repeat));

    private static async Task<string> Page(HttpClient client, string current) =>
        await TestApp.Read(await Change(client, current, New, New));

    /// <summary>Whether the password signs in, asked without adding to the count of wrong ones.</summary>
    private static async Task<bool> SignsIn(TestApp app, string phone, string password)
    {
        using var scope = app.Factory.Services.CreateScope();
        var response = await TestApp.SignIn(app.Client(), phone, password);
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().SignInFailures.ExecuteDeleteAsync();
        return response.StatusCode == HttpStatusCode.Redirect;
    }
}
