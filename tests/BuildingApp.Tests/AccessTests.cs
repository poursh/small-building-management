using System.Net;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.AspNetCore.StaticAssets;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

public class AccessTests
{
    private const string SignedOut = "";
    private const HttpStatusCode Ok = HttpStatusCode.OK;
    private const HttpStatusCode Refused = HttpStatusCode.Forbidden;

    /// <summary>Who gets what at every page. A new page needs a line here.</summary>
    private static readonly Dictionary<string, (HttpStatusCode Resident, HttpStatusCode Manager, HttpStatusCode Both)> Pages = new()
    {
        ["/"] = (Ok, HttpStatusCode.Redirect, Ok),
        // With no unit, or one, there is nothing to choose between; ResidentHomeTests has the page with two.
        ["/units"] = (HttpStatusCode.Redirect, Refused, HttpStatusCode.Redirect),
        ["/my-account"] = (Ok, Refused, Ok),
        ["/building"] = (Ok, Refused, Ok),
        // No month is closed and they hold no unit; ReportPageTests has the page with a report.
        ["/report"] = (Ok, Refused, Ok),
        // The seeded expense has no bill; BuildingScreenTests has the page with one.
        ["/building/bill/{Id:int}"] = (HttpStatusCode.NotFound, Refused, HttpStatusCode.NotFound),
        ["/account"] = (Ok, Ok, Ok),
        ["/account/password"] = (Ok, Ok, Ok),
        ["/manager"] = (Refused, Ok, Ok),
        ["/manager/expenses"] = (Refused, Ok, Ok),
        ["/manager/expenses/new"] = (Refused, Ok, Ok),
        ["/manager/expenses/{Id:int}"] = (Refused, Ok, Ok),
        // The seeded expense has no bill; BillTests has the page with one.
        ["/manager/expenses/{Id:int}/bill"] = (Refused, HttpStatusCode.NotFound, HttpStatusCode.NotFound),
        ["/manager/expenses/{Id:int}/cancel"] = (Refused, Ok, Ok),
        ["/manager/expenses/{Id:int}/correct"] = (Refused, Ok, Ok),
        ["/manager/payments"] = (Refused, Ok, Ok),
        ["/manager/payments/new"] = (Refused, Ok, Ok),
        ["/manager/payments/{Id:int}"] = (Refused, Ok, Ok),
        ["/manager/payments/{Id:int}/cancel"] = (Refused, Ok, Ok),
        ["/manager/payments/{Id:int}/correct"] = (Refused, Ok, Ok),
        ["/manager/units"] = (Refused, Ok, Ok),
        ["/manager/units/new"] = (Refused, Ok, Ok),
        ["/manager/units/{Id:int}"] = (Refused, Ok, Ok),
        ["/manager/units/{Id:int}/owner"] = (Refused, Ok, Ok),
        ["/manager/units/{Id:int}/tenant"] = (Refused, Ok, Ok),
        // Unit 1 has no tenant to change; ChangeOfHolderTests has the page with one.
        ["/manager/units/{Id:int}/change-tenant"] = (Refused, HttpStatusCode.NotFound, HttpStatusCode.NotFound),
        ["/manager/units/{Id:int}/change-owner"] = (Refused, Ok, Ok),
        // Unit 1 has had no tenant; CorrectionTests has the page with one.
        ["/manager/units/{Id:int}/correct-tenant"] = (Refused, HttpStatusCode.NotFound, HttpStatusCode.NotFound),
        ["/manager/units/{Id:int}/correct-owner"] = (Refused, Ok, Ok),
        ["/manager/units/{Id:int}/people/{PersonId}/password"] = (Refused, Ok, Ok),
        ["/manager/units/{Id:int}/people/{PersonId}/edit"] = (Refused, Ok, Ok),
        ["/manager/settings"] = (Refused, Ok, Ok),
        ["/manager/settings/categories"] = (Refused, Ok, Ok),
        ["/manager/settings/categories/{Id:int}"] = (Refused, Ok, Ok),
        ["/manager/settings/months"] = (Refused, Ok, Ok),
        ["/manager/settings/months/{Month}/close"] = (Refused, Ok, Ok),
        // No month is closed; MonthPagesTests has the page with one.
        ["/manager/settings/months/{Month}/reopen"] = (Refused, HttpStatusCode.Redirect, HttpStatusCode.Redirect),
        ["/manager/settings/opening-balances"] = (Refused, Ok, Ok),
        ["/manager/settings/payment-instructions"] = (Refused, Ok, Ok),
        ["/manager/settings/backup"] = (Refused, Ok, Ok),
        ["/not-found"] = (Ok, Ok, Ok),
        ["/Error"] = (Ok, Ok, Ok),
    };

    public static TheoryData<string> Addresses => [.. Pages.Keys];

    [Theory]
    [MemberData(nameof(Addresses))]
    public async Task A_visitor_who_is_not_signed_in_is_sent_to_sign_in(string address)
    {
        await using var app = new TestApp();

        var response = await app.Client().GetAsync(Asked(address));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/sign-in", TestApp.PathOf(response.Headers.Location));
    }

    [Theory]
    [MemberData(nameof(Addresses))]
    public async Task A_resident_gets(string address) =>
        await Gets(TestApp.Resident, address, Pages[address].Resident);

    [Theory]
    [MemberData(nameof(Addresses))]
    public async Task A_manager_gets(string address) =>
        await Gets(TestApp.Manager, address, Pages[address].Manager);

    [Theory]
    [MemberData(nameof(Addresses))]
    public async Task A_manager_who_is_also_a_resident_gets(string address) =>
        await Gets(TestApp.Both, address, Pages[address].Both);

    [Theory]
    [InlineData(SignedOut, HttpStatusCode.OK)]
    [InlineData(TestApp.Resident, HttpStatusCode.OK)]
    [InlineData(TestApp.Manager, HttpStatusCode.OK)]
    public async Task The_sign_in_page_is_open(string visitor, HttpStatusCode expected) =>
        await Gets(visitor, "/sign-in", expected);

    [Theory]
    [InlineData("/health")]
    [InlineData("/app.css")]
    [InlineData("/dark.css")]
    [InlineData("/fonts/Vazirmatn-Variable.woff2")]
    [InlineData("/_framework/blazor.web.js")]
    public async Task Health_and_static_files_are_open(string address)
    {
        await using var app = new TestApp();

        var response = await app.Client().GetAsync(address);

        Assert.Equal(Ok, response.StatusCode);
    }

    [Theory]
    [InlineData("/register")]
    [InlineData("/Account/Register")]
    [InlineData("/Identity/Account/Register")]
    [InlineData("/no-such-page")]
    public async Task There_is_no_registration_and_an_unknown_address_is_not_found(string address)
    {
        await using var app = new TestApp();

        var signedOut = await app.Client().GetAsync(address);
        var signedIn = await (await app.SignedIn(TestApp.Manager)).GetAsync(address);

        Assert.StartsWith("/sign-in", TestApp.PathOf(signedOut.Headers.Location));
        Assert.Equal(HttpStatusCode.NotFound, signedIn.StatusCode);
        Assert.Contains("صفحه پیدا نشد", await TestApp.Read(signedIn));
    }

    [Fact]
    public async Task A_refusal_is_a_Persian_page()
    {
        await using var app = new TestApp();

        var response = await (await app.SignedIn(TestApp.Resident)).GetAsync("/manager");

        Assert.Equal(Refused, response.StatusCode);
        Assert.Contains("صفحه پیدا نشد", await TestApp.Read(response));
    }

    [Fact]
    public async Task The_not_found_and_error_pages_use_the_approved_words()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var notFound = await TestApp.Read(await client.GetAsync("/no-such-page"));
        var error = await TestApp.Read(await client.GetAsync("/Error"));

        Assert.Contains("<h1>صفحه پیدا نشد</h1>", notFound);
        Assert.Contains(">→ بازگشت</a>", notFound);
        Assert.Contains("<h2>این صفحه در دسترس نیست</h2>", notFound);
        Assert.Contains("نشانی درست نیست یا اجازه دیدن آن را ندارید.", notFound);
        Assert.Contains(">رفتن به صفحه اصلی</a>", notFound);
        Assert.Contains(">رفتن به صفحه اصلی</a>", error);
    }

    [Fact]
    public async Task Every_page_is_listed_here_and_only_these_are_open()
    {
        await using var app = new TestApp();
        var endpoints = app.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>().ToList();

        var pages = endpoints
            .Where(endpoint => endpoint.Metadata.GetMetadata<ComponentTypeMetadata>() is not null)
            .Select(endpoint => "/" + endpoint.RoutePattern.RawText!.TrimStart('/'))
            .ToList();
        Assert.Equal(Pages.Keys.Append("/sign-in").Order(), pages.Order());

        var openPages = endpoints
            .Where(endpoint => endpoint.Metadata.GetMetadata<ComponentTypeMetadata>() is not null
                && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(endpoint => "/" + endpoint.RoutePattern.RawText!.TrimStart('/'));
        // The two status pages are open so that they can answer a failed request; asked for
        // directly by a visitor who is not signed in, they send them to sign in (above).
        Assert.Equal(["/Error", "/not-found", "/sign-in"], openPages.Order(StringComparer.Ordinal));
    }

    // The addresses that are not pages: files, downloads and the health check. A new one needs a line here.
    private static readonly string[] OtherAddresses =
        ["/expenses/{id:int}/bill", "/health", "/manager/settings/backup/{id}", "/manager/settings/months/{month}/file", "/report/file"];

    [Fact]
    public async Task Every_address_is_listed_here_the_files_and_downloads_too()
    {
        await using var app = new TestApp();

        var others = Routes(app)
            .Where(endpoint => endpoint.Metadata.GetMetadata<ComponentTypeMetadata>() is null)
            .Select(Address);

        Assert.Equal(OtherAddresses, others.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task No_address_is_without_an_access_rule_of_its_own()
    {
        await using var app = new TestApp();

        // For every signed-in user, which is what an address without a rule gets: the two account pages,
        // and the bill file, which decides for itself who may see it.
        Assert.Equal(
            ["/account", "/account/password", "/expenses/{id:int}/bill"],
            WithoutRule(Routes(app)).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void An_address_added_without_a_rule_is_found()
    {
        static RouteEndpoint Added(string pattern, params object[] metadata) => new(
            _ => Task.CompletedTask, RoutePatternFactory.Parse(pattern), 0, new(metadata), pattern);

        Assert.Equal(
            ["/new-page"],
            WithoutRule(
            [
                Added("/new-page"),
                Added("/ruled", new AuthorizeAttribute { Roles = "Manager" }),
                Added("/open", new AllowAnonymousAttribute()),
            ]));
    }

    private static IEnumerable<string> WithoutRule(IEnumerable<RouteEndpoint> endpoints) => endpoints
        .Where(endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() is null
            && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
        .Select(Address);

    // The framework's own, which have no page or file of the building. The last two are there only while
    // developing, as the tests run: the second of them serves files added to wwwroot since the build.
    private static readonly string[] FrameworkAddresses =
        ["/_framework/opaque-redirect", "/_framework/dotnet-browser-tools/hot-reload-settings.json", "/{**path:file}"];

    /// <summary>Every address the application answers, without the files of wwwroot and of the framework.</summary>
    internal static List<RouteEndpoint> Routes(TestApp app) =>
    [
        .. app.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<StaticAssetDescriptor>() is null
                && !FrameworkAddresses.Contains(Address(endpoint))),
    ];

    internal static string Address(RouteEndpoint endpoint) => "/" + endpoint.RoutePattern.RawText!.TrimStart('/');

    // Unit 1 has an owner, unit 2 has none, and there is one expense and one payment, so that every page has
    // something to show.
    private static string Asked(string pattern) => pattern
        .Replace("{Id:int}", pattern.EndsWith("/owner") ? "2" : "1")
        .Replace("{Month}", "1405-09")
        .Replace("{PersonId}", Sample);

    private const string Sample = "sample-person";

    private static async Task SeedOwner(TestApp app)
    {
        using var scope = app.Factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        database.Users.Add(new IdentityUser { Id = Sample, UserName = "09120000011", SecurityStamp = Sample });
        database.People.Add(new Person { Id = Sample, Name = "سارا نمونه" });
        foreach (var kind in new[] { AccountKind.Monthly, AccountKind.Project })
        {
            database.Holdings.Add(new Holding { UnitId = 1, Kind = kind, PersonId = Sample, From = Holding.BooksStart });
        }

        database.Expenses.Add(new ExpenseEntry
        {
            CategoryId = 1, Date = Holding.BooksStart, Token = Guid.NewGuid(),
            Shares = [new ExpenseShare { UnitId = 1, Amount = 1000 }],
        });
        await database.SaveChangesAsync();
        database.Payments.Add(new PaymentEntry
        {
            UnitId = 1, HoldingId = database.Holdings.First().Id, Date = Holding.BooksStart, Amount = 1000,
            Token = Guid.NewGuid(),
        });
        await database.SaveChangesAsync();
    }

    private static async Task Gets(string visitor, string address, HttpStatusCode expected)
    {
        await using var app = new TestApp();
        var client = visitor == SignedOut ? app.Client() : await app.SignedIn(visitor);
        // The first unit, so that the page of one unit has a unit to show.
        await UnitScreenTests.Seed(app, ("1", 1m), ("2", 1m));
        await SeedOwner(app);

        var response = await client.GetAsync(Asked(address));

        Assert.Equal(expected, response.StatusCode);
    }
}
