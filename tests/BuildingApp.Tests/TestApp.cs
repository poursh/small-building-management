using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

/// <summary>The application with its own data folder, and the steps a visitor takes in it.</summary>
public sealed class TestApp : IAsyncDisposable
{
    // Invented accounts.
    public const string Manager = "09120000001";
    public const string Resident = "09120000002";
    public const string Both = "09120000003";
    public const string Unknown = "09129999999";
    public const string Password = "sample-pass-1";

    private readonly TempFolder folder = new();

    private readonly bool kestrel;

    public TestApp(TimeProvider? clock = null, Action<IServiceCollection>? services = null, bool kestrel = false)
    {
        this.kestrel = kestrel;
        Factory = new AppFactory(folder.Path, clock, services);
        if (kestrel)
        {
            // The real server, on a free port: it refuses headers that the test server lets through.
            Factory.UseKestrel(0);
            Factory.StartServer();
        }
    }

    public AppFactory Factory { get; }

    public string DataFolder => folder.Path;

    public HttpClient Client(string baseAddress = "http://localhost") =>
        kestrel
            // The factory's client does not reach a real server with these options.
            ? new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            {
                BaseAddress = Factory.ClientOptions.BaseAddress,
            }
            : Factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri(baseAddress),
            });

    public async Task AddUser(string phone, string password, params string[] roles)
    {
        using var scope = Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = new IdentityUser { UserName = phone, PhoneNumber = phone };
        Succeeded(await users.CreateAsync(user, password));
        if (roles.Length > 0)
        {
            Succeeded(await users.AddToRolesAsync(user, roles));
        }
    }

    /// <summary>A client signed in as one of the three invented accounts.</summary>
    public async Task<HttpClient> SignedIn(string phone)
    {
        string[] roles = phone switch
        {
            Manager => ["Manager"],
            Resident => ["Resident"],
            _ => ["Manager", "Resident"],
        };
        await AddUser(phone, Password, roles);
        var client = Client();
        var response = await SignIn(client, phone, Password);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    public static Task<HttpResponseMessage> SignIn(
        HttpClient client, string phone, string password, string address = "/sign-in") =>
        Submit(client, address, new() { ["Input.Phone"] = phone, ["Input.Password"] = password });

    /// <summary>Opens the page and posts its form with the hidden fields the page gave.</summary>
    public static async Task<HttpResponseMessage> Submit(
        HttpClient client, string address, Dictionary<string, string> fields) =>
        await Post(client, address, await client.GetStringAsync(address), fields);

    public static Task<HttpResponseMessage> Post(
        HttpClient client, string address, string page, Dictionary<string, string> fields,
        CancellationToken cancellation = default)
    {
        foreach (Match hidden in Regex.Matches(page, "<input type=\"hidden\" name=\"([^\"]+)\" value=\"([^\"]*)\""))
        {
            fields[hidden.Groups[1].Value] = WebUtility.HtmlDecode(hidden.Groups[2].Value);
        }

        return client.PostAsync(address, new FormUrlEncodedContent(fields), cancellation);
    }

    /// <summary>The page as a reader sees it: character references turned back into letters.</summary>
    public static async Task<string> Read(HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

    public static string PathOf(Uri? location) =>
        location is null ? "" : location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;

    private static void Succeeded(IdentityResult result) =>
        Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Code)));

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        folder.Dispose();
    }
}
