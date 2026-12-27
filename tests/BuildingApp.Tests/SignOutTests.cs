using System.Net;

namespace BuildingApp.Tests;

public class SignOutTests
{
    [Fact]
    public async Task A_signed_in_user_can_sign_out()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var response = await TestApp.Submit(client, "/account", new());

        Assert.Equal("/sign-in", TestApp.PathOf(response.Headers.Location));
        var next = await client.GetAsync("/");
        Assert.StartsWith("/sign-in", TestApp.PathOf(next.Headers.Location));
    }

    [Fact]
    public async Task A_sign_out_without_the_antiforgery_token_is_refused()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var response = await client.PostAsync("/account",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["_handler"] = "sign-out" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);
    }
}
