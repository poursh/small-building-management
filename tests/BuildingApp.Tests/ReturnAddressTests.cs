using System.Net;

namespace BuildingApp.Tests;

/// <summary>Return addresses made by hand, sent to the real server.</summary>
public class ReturnAddressTests
{
    [Theory]
    [InlineData("/\u3002", "/%E3%80%82")]
    [InlineData("/صفحه", "/%D8%B5%D9%81%D8%AD%D9%87")]
    [InlineData("/building?month=دی", "/building?month=%D8%AF%DB%8C")]
    [InlineData("/a b", "/a%20b")]
    [InlineData("/\U0001F600", "/%F0%9F%98%80")]
    [InlineData("/\uFF0Fother.example", "/%EF%BC%8Fother.example")]
    [InlineData("/\u2028x", "/%E2%80%A8x")]
    // Not inside the application, or with a control character: the home page instead.
    [InlineData("\uFF0F\uFF0Fother.example", "/")]
    [InlineData("//\u3002example", "/")]
    [InlineData("/\r\nSet-Cookie: a=b", "/")]
    [InlineData("/\0", "/")]
    [InlineData("/\t/other.example", "/")]
    [InlineData("/\u007F", "/")]
    [InlineData("/\u0085x", "/")]
    // Dot segments stay on this host.
    [InlineData("/.//other.example", null)]
    [InlineData("/..//other.example", null)]
    [InlineData("/%2e%2e//other.example", null)]
    public async Task A_right_password_signs_in_and_stays_in_the_application(string returnUrl, string? expected)
    {
        await using var app = new TestApp(kestrel: true);
        await app.AddUser(TestApp.Resident, TestApp.Password, "Resident");
        var client = app.Client();

        var response = await TestApp.SignIn(
            client, TestApp.Resident, TestApp.Password, "/sign-in?ReturnUrl=" + Uri.EscapeDataString(returnUrl));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"),
            cookie => cookie.StartsWith(".AspNetCore.Identity.Application="));
        var header = Assert.Single(response.Headers.NonValidated["Location"]);
        Assert.All(header, character => Assert.InRange(character, '!', '~'));
        Assert.False(header.StartsWith("//"), header);
        var location = new Uri(client.BaseAddress!, header);
        Assert.Equal(client.BaseAddress!.Authority, location.Authority);
        if (expected is not null)
        {
            Assert.Equal(expected, location.PathAndQuery);
        }
    }
}
