using System.Net;

namespace BuildingApp.Tests;

public class SignInTests
{
    private const string Wrong = "شماره موبایل یا رمز عبور درست نیست.";

    [Fact]
    public async Task Sign_in_page_is_Persian_right_to_left_and_sized_for_a_phone()
    {
        await using var app = new TestApp();

        var html = await TestApp.Read(await app.Client().GetAsync("/sign-in"));

        Assert.Contains("<html lang=\"fa\" dir=\"rtl\">", html);
        Assert.Contains("width=device-width", html);
        Assert.Contains("<h1>مدیریت ساختمان</h1>", html);
        Assert.Contains("<title>ورود</title>", html);
        Assert.Contains("با شماره موبایل و رمز عبور وارد شوید.", html);
        Assert.Contains(">شماره موبایل</label>", html);
        Assert.Contains("placeholder=\"مثال: ۰۹۰۰۰۰۰۰۰۰۰\"", html);
        Assert.Contains(">رمز عبور</label>", html);
        Assert.Contains(">ورود</button>", html);
        Assert.Contains("رمز را فراموش کرده‌اید؟ از مدیر ساختمان رمز تازه بگیرید.", html);
        Assert.DoesNotContain("lang=\"en\"", html);
    }

    [Theory]
    [InlineData(TestApp.Manager, "/manager")]
    [InlineData(TestApp.Resident, "/")]
    [InlineData(TestApp.Both, "/manager")]
    public async Task Sign_in_leads_to_the_home_of_the_role(string phone, string home)
    {
        await using var app = new TestApp();
        await app.AddUser(phone, TestApp.Password,
            phone == TestApp.Resident ? ["Resident"] : phone == TestApp.Manager ? ["Manager"] : ["Manager", "Resident"]);

        var response = await TestApp.SignIn(app.Client(), phone, TestApp.Password);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(home, TestApp.PathOf(response.Headers.Location));
    }

    [Theory]
    [InlineData("pass1234567", "۰۹۱۲۰۰۰۰۰۰۲", "pass۱۲۳۴۵۶۷")]
    [InlineData("pass۱۲۳۴۵۶۷", "09120000002", "pass1234567")]
    [InlineData("pass١٢٣٤٥٦٧", "٠٩١٢٠٠٠٠٠٠٢", "pass۱۲۳۴۵۶۷")]
    [InlineData("pass1234567", " \u200F0912 000-0002 ", "pass1234567")]
    public async Task Persian_Arabic_and_Latin_digits_are_the_same(string created, string phone, string typed)
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Resident, created, "Resident");

        var response = await TestApp.SignIn(app.Client(), phone, typed);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Theory]
    [InlineData(TestApp.Unknown, TestApp.Password)]
    [InlineData(TestApp.Resident, "not-the-password")]
    [InlineData("abc", TestApp.Password)]
    public async Task Wrong_phone_and_wrong_password_show_the_same_message(string phone, string password)
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");

        var response = await TestApp.SignIn(app.Client(), phone, password);
        var html = await TestApp.Read(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(Wrong, html);
        Assert.Contains($"value=\"{phone}\"", html);
        Assert.DoesNotContain(password, html);
        Assert.False(response.Headers.TryGetValues("Set-Cookie", out var cookies)
            && cookies.Any(cookie => cookie.StartsWith(".AspNetCore.Identity.Application")));
    }

    [Fact]
    public async Task Missing_fields_are_named()
    {
        await using var app = new TestApp();

        var html = await TestApp.Read(await TestApp.SignIn(app.Client(), "", ""));

        Assert.Contains("شماره موبایل را وارد کنید.", html);
        Assert.Contains("رمز عبور را وارد کنید.", html);
        Assert.Contains("aria-invalid=\"true\"", html);
        Assert.DoesNotContain(Wrong, html);
    }

    [Fact]
    public async Task A_post_without_the_antiforgery_token_does_not_sign_in()
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");

        var response = await app.Client().PostAsync("/sign-in", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = "sign-in",
            ["Input.Phone"] = TestApp.Resident,
            ["Input.Password"] = TestApp.Password,
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(response.Headers.Contains("Location"));
        Assert.Contains("درخواست انجام نشد", await TestApp.Read(response));
    }

    [Theory]
    [InlineData("%2Fbuilding", "/building")]
    [InlineData("%2Faccount%3Fview%3Dresident", "/account?view=resident")]
    [InlineData("https%3A%2F%2Fother.example%2F", "/")]
    [InlineData("%2F%2Fother.example", "/")]
    [InlineData("%2F%5Cother.example", "/")]
    [InlineData("%2F%09%2Fother.example", "/")]
    [InlineData("other.example", "/")]
    public async Task The_return_address_is_followed_only_inside_the_application(string returnUrl, string expected)
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");

        var response = await TestApp.SignIn(
            app.Client(), TestApp.Resident, TestApp.Password, $"/sign-in?ReturnUrl={returnUrl}");

        var location = response.Headers.Location!;
        Assert.True(!location.IsAbsoluteUri || location.Host == "localhost", location.ToString());
        Assert.Equal(expected, TestApp.PathOf(location));
    }

    [Theory]
    [InlineData("http://localhost", false)]
    [InlineData("https://localhost", true)]
    public async Task The_cookie_is_hidden_from_scripts_and_secure_when_the_connection_is(string address, bool secure)
    {
        await using var app = new TestApp();
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");

        var response = await TestApp.SignIn(app.Client(address), TestApp.Resident, TestApp.Password);

        var cookie = response.Headers.GetValues("Set-Cookie")
            .Single(value => value.StartsWith(".AspNetCore.Identity.Application="))
            .ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=lax", cookie);
        Assert.Contains("expires=", cookie);
        Assert.Equal(secure, cookie.Contains("; secure"));
    }
}
