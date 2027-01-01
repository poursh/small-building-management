using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using static BuildingApp.Tests.ResidentHomeTests;

namespace BuildingApp.Tests;

// The access sweep of issue 21: every page and file address of the application, asked for by someone
// who must not get what is on it. The addresses are read from the application, so a new one is walked
// too. All names, numbers, amounts and files are invented.
public class AccessSweepTests
{
    private const string Password = "first-pass-1";

    // What only unit 1 and its people have. None of it may reach anyone swept here. Numbers are written
    // here with Latin digits and no separators, and each page is read the same way (see Plain).
    private const string SecretNote = "یادداشت-محرمانه-واحد-یک";
    private const string SecretExpense = "777001";
    private const string SecretPayment = "666002";
    private const string SecretOpening = "555003";
    private const string UnitOwnerName = "هوشنگ خیالی";
    private const string UnitOwner = "09120000021";
    private static readonly string[] Secrets =
    [
        SecretNote, SecretExpense, SecretPayment, SecretOpening, UnitOwnerName, UnitOwner,
        SettingsWorld.TenantName, SettingsWorld.Tenant, SettingsWorld.NextName, SettingsWorld.Next,
    ];

    // Open to anyone, and with nothing of any unit on them.
    private static readonly string[] Open = ["/health", "/sign-in"];

    // What another unit's resident gets for their own pages; "?unit=" names unit 1.
    private static readonly string[] OwnAccount = ["/account", "/account/password"];
    private static readonly string[] OwnUnit = ["/", "/building", "/my-account", "/report", ReportFile, "/units"];
    private const string ReportFile = "/report/file";
    private const string AllUnits = "/manager/settings/months/{month}/file";
    private static readonly string[] StatusPages = ["/Error", "/not-found"];
    private static readonly string[] Bills = ["/building/bill/{Id:int}", "/expenses/{id:int}/bill"];

    [Fact]
    public async Task A_visitor_is_refused_every_page_and_file()
    {
        await using var world = await SettingsWorld.Create();
        var target = await Target.Create(world);
        var visitor = world.App.Client();

        foreach (var (pattern, address) in target.Addresses())
        {
            if (!Open.Contains(pattern))
            {
                await SentToSignIn(visitor, address);
            }
        }
    }

    [Fact]
    public async Task Another_units_resident_is_refused_every_page_and_file_of_the_unit()
    {
        await using var world = await SettingsWorld.Create();
        var target = await Target.Create(world);

        await RefusedAsNeighbour(await Resident(world, SettingsWorld.Owner), target);
    }

    [Fact]
    public async Task A_former_tenant_is_refused_every_page_and_file()
    {
        await using var world = await SettingsWorld.Create();
        var target = await Target.Create(world, leave: false);
        var session = await Session(world, SettingsWorld.Tenant);
        // Before leaving, the session reads the unit and its bill, so the refusals below mean something.
        foreach (var address in new[] { $"/?unit={target.Unit}", $"/expenses/{target.Expense}/bill" })
        {
            Assert.Equal((address, HttpStatusCode.OK), (address, (await session.GetAsync(address)).StatusCode));
        }

        await target.TenantLeaves(world);

        // The cookie of before is sent with each request, so that each one is refused by itself.
        foreach (var (pattern, address) in target.Addresses())
        {
            if (!Open.Contains(pattern))
            {
                await SentToSignIn(session, address);
            }
        }

        var again = await TestApp.SignIn(world.App.Client(), SettingsWorld.Tenant, Password);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
    }

    // Someone who left unit 1 and still holds another unit can sign in, and is then a neighbour of it.
    [Fact]
    public async Task A_former_tenant_who_still_holds_another_unit_is_refused_the_one_they_left()
    {
        await using var world = await SettingsWorld.Create();
        var target = await Target.Create(world, leave: false);
        await world.Unit("3", SettingsWorld.TenantName, SettingsWorld.Tenant);
        await target.TenantLeaves(world);

        // Their own name and number are theirs to see.
        await RefusedAsNeighbour(await Resident(world, SettingsWorld.Tenant), target,
            SettingsWorld.TenantName, SettingsWorld.Tenant);
    }

    // The addresses are real ones: someone who may, gets them.
    [Fact]
    public async Task The_walked_files_are_there_for_those_who_may_see_them()
    {
        await using var world = await SettingsWorld.Create();
        var target = await Target.Create(world);

        foreach (var address in new[] { $"/expenses/{target.Expense}/bill", target.Backup })
        {
            var response = await world.Manager.GetAsync(address);
            Assert.Equal((address, HttpStatusCode.OK), (address, response.StatusCode));
        }

        // The table of all units has the amounts and the note of unit 1, and nobody's name or number.
        var (_, all) = target.Addresses().Single(walked => walked.Pattern == AllUnits);
        var table = Plain(await Content(await world.Manager.GetAsync(all)));
        Assert.All(new[] { SecretNote, SecretExpense, SecretPayment, SecretOpening }, secret => Assert.Contains(secret, table));
        Assert.All(Secrets[4..], secret => Assert.DoesNotContain(secret, table));
    }

    // Each secret is on some page of the manager, so that its absence from another's page means something.
    [Fact]
    public async Task Every_secret_is_shown_to_the_manager()
    {
        await using var world = await SettingsWorld.Create();
        var target = await Target.Create(world, leave: false);
        var shown = new List<string>();

        async Task ReadAll()
        {
            foreach (var (_, address) in target.Addresses())
            {
                var response = await world.Manager.GetAsync(address);
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    shown.Add(Plain(await TestApp.Read(response)));
                }
            }
        }

        // Before the tenant leaves and after, which between them have both tenants.
        await ReadAll();
        await target.TenantLeaves(world);
        await ReadAll();

        Assert.All(Secrets, secret =>
            Assert.True(shown.Any(page => page.Contains(secret)), $"No page shows {secret}"));
    }

    private static async Task RefusedAsNeighbour(HttpClient client, Target target, params string[] theirOwn)
    {
        var secrets = Secrets.Except(theirOwn).ToArray();
        foreach (var (pattern, address) in target.Addresses())
        {
            if (Open.Contains(pattern) || StatusPages.Contains(pattern))
            {
                await Clean(await client.GetAsync(address), address, secrets);
            }
            else if (OwnAccount.Contains(pattern) || OwnUnit.Contains(pattern))
            {
                // Their own page, with nothing of unit 1 even when the address names it.
                var own = await client.GetAsync(address);
                if (pattern == ReportFile)
                {
                    Assert.Equal((address, HttpStatusCode.OK), (address, own.StatusCode));
                }

                await Clean(own, address, secrets);
                var named = $"{address}{(address.Contains('?') ? '&' : '?')}unit={target.Unit}";
                var response = await client.GetAsync(named);
                if (OwnUnit.Contains(pattern))
                {
                    Assert.Equal((named, HttpStatusCode.NotFound), (named, response.StatusCode));
                }

                await Clean(response, named, secrets);
            }
            else
            {
                var response = await client.GetAsync(address);
                var expected = Bills.Contains(pattern) ? HttpStatusCode.NotFound : HttpStatusCode.Forbidden;
                Assert.Equal((address, expected), (address, response.StatusCode));
                await Clean(response, address, secrets);
                if (pattern == Bills[0])
                {
                    // Opened from the report it is the same page.
                    await ResidentHomeTests.NotFound(client, $"{address}?from=report");
                }
            }
        }
    }

    // The report of a closed month, which has the expenses of the building and the shares and payments of unit 1.
    [Fact]
    public async Task The_report_of_the_month_shows_a_neighbour_nothing_of_the_unit()
    {
        await using var world = await SettingsWorld.Create();
        var target = await Target.Create(world);
        var neighbour = await Resident(world, SettingsWorld.Owner);
        const string month = "/report?month=1405-09";

        var own = await neighbour.GetAsync(month);
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        Assert.Contains("واحد ۲", await TestApp.Read(own));
        await Clean(own, month, Secrets);
        await ResidentHomeTests.NotFound(neighbour, $"{month}&unit={target.Unit}");

        // The same in the Excel file.
        const string file = $"{ReportFile}?month=1405-09";
        var saved = await neighbour.GetAsync(file);
        Assert.Contains("واحد ۲", await Content(saved));
        await Clean(saved, file, Secrets);
        await ResidentHomeTests.NotFound(neighbour, $"{file}&unit={target.Unit}");

        // The owner of unit 1 has the expense in theirs, so its absence above means something.
        var client = await Resident(world, UnitOwner);
        foreach (var address in new[] { month, file })
        {
            var owner = Plain(await Content(await client.GetAsync(address)));
            Assert.Contains(SecretExpense, owner);
            Assert.Contains(SecretNote, owner);
            // The payment and the opening balance were the tenant's, who has left.
            Assert.DoesNotContain(SecretPayment, owner);
            Assert.DoesNotContain(SecretOpening, owner);
        }
    }

    private static async Task SentToSignIn(HttpClient client, string address)
    {
        var response = await client.GetAsync(address);
        Assert.Equal((address, HttpStatusCode.Redirect), (address, response.StatusCode));
        Assert.StartsWith("/sign-in", TestApp.PathOf(response.Headers.Location));
        await Clean(response, address, Secrets);
    }

    private static async Task Clean(HttpResponseMessage response, string address, string[] secrets)
    {
        var shown = Plain(await Content(response));
        Assert.All(secrets, secret => Assert.False(shown.Contains(secret), $"{address} shows {secret}"));
    }

    // An Excel file is an archive, so its parts are read.
    private static async Task<string> Content(HttpResponseMessage response) =>
        response.Content.Headers.ContentType?.MediaType == Excel.XlsxWriter.ContentType
            ? string.Concat(SheetFile.Parts(await response.Content.ReadAsByteArrayAsync()).Select(part => part.Key + part.Value))
            : await TestApp.Read(response);

    // A page with its Persian digits as Latin ones and without thousands separators, so that a number is
    // found however it is written. Not done by the application's code.
    private static string Plain(string page) => string.Concat(page
        .Where(c => c != '\u066C')
        .Select(c => c is >= '\u06F0' and <= '\u06F9' ? (char)('0' + (c - '\u06F0')) : c));

    /// <summary>A client that sends the cookie of one sign-in and keeps no change to it.</summary>
    private static async Task<HttpClient> Session(SettingsWorld world, string phone)
    {
        var client = world.App.Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
        });
        var page = await client.GetAsync("/sign-in");
        var antiforgery = string.Join("; ", page.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]));
        client.DefaultRequestHeaders.Add("Cookie", antiforgery);
        var signedIn = await TestApp.Post(client, "/sign-in", await page.Content.ReadAsStringAsync(),
            new() { ["Input.Phone"] = phone, ["Input.Password"] = Password });
        Assert.Equal(HttpStatusCode.Redirect, signedIn.StatusCode);
        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie",
            string.Join("; ", signedIn.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0])));
        return client;
    }

    /// <summary>
    /// Unit 1, rented, with an opening balance, a one-unit expense with a bill, and a payment; unit 2
    /// with another owner. The tenant then leaves and another one comes.
    /// </summary>
    private sealed class Target
    {
        private List<string> patterns = [];
        private string person = "";

        public int Unit { get; private set; }

        public int Expense { get; private set; }

        public int Payment { get; private set; }

        public string Backup { get; private set; } = "";

        public static async Task<Target> Create(SettingsWorld world, bool leave = true)
        {
            var target = new Target();
            var other = await world.Unit("2");
            target.Unit = await world.Unit("1", UnitOwnerName, UnitOwner);
            await world.Change($"/manager/units/{target.Unit}/tenant", "1405/09/01",
                SettingsWorld.TenantName, SettingsWorld.Tenant);
            var opening = await world.Holding(target.Unit, AccountKind.Monthly);
            var saved = await world.SaveBalances("", (opening, "555003", "owes"));
            Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
            await ResidentHomeTests.Expense(
                world, 2, "777001", "1405/09/10", description: SecretNote, unit: target.Unit);
            target.Expense = await world.InDatabase(database =>
                Task.FromResult(database.Expenses.Single().Id));
            await AddBill(world, target.Expense);
            target.Payment = await PaymentWorld.Pay(world, target.Unit, "666002", "1405/09/12");
            // A second payment, so that the building's total of all payments is not unit 1's payment.
            await PaymentWorld.Pay(world, other, "1000", "1405/09/12");
            target.person = await PaymentWorld.Person(world, SettingsWorld.Tenant);

            var made = await TestApp.Submit(world.Manager, "/manager/settings/backup", []);
            var ready = await world.Manager.GetStringAsync(TestApp.PathOf(made.Headers.Location));
            target.Backup = Regex.Match(ready, "href=\"(/manager/settings/backup/[^\"#]+)\"").Groups[1].Value;
            Assert.NotEqual("", target.Backup);

            target.patterns = [.. AccessTests.Routes(world.App).Select(AccessTests.Address).Order()];
            // So that the monthly report is there.
            await ClosedWorld.Close(world);
            if (leave)
            {
                await target.TenantLeaves(world);
            }

            return target;
        }

        public Task TenantLeaves(SettingsWorld world) => world.Change(
            $"/manager/units/{Unit}/change-tenant", "1405/10/05", SettingsWorld.NextName, SettingsWorld.Next);

        /// <summary>Every address pattern of the application with what it names of unit 1.</summary>
        public IEnumerable<(string Pattern, string Address)> Addresses() => patterns.Select(pattern =>
        {
            var id = pattern switch
            {
                _ when pattern.StartsWith("/manager/units") => Unit,
                _ when pattern.StartsWith("/manager/payments") => Payment,
                _ when pattern.StartsWith("/manager/settings/categories") => 2,
                _ => Expense,
            };
            var address = pattern == "/manager/settings/backup/{id}"
                ? Backup
                : Regex.Replace(pattern, @"\{[Ii]d(:int)?\}", $"{id}").Replace("{PersonId}", person)
                    .Replace("{Month}", "1405-09").Replace("{month}", "1405-09") + (pattern == ReportFile ? "?month=1405-09" : "");
            // A pattern with a part this test cannot fill would be walked as a wrong address.
            Assert.DoesNotContain("{", address);
            return (pattern, address);
        });

        // A bill is added through the expense page, as the manager does it.
        private static async Task AddBill(SettingsWorld world, int expense)
        {
            var address = $"/manager/expenses/{expense}";
            var form = Regex.Matches(await world.Manager.GetStringAsync(address), "<form.*?</form>",
                    RegexOptions.Singleline)
                .Select(match => match.Value)
                .Single(html => html.Contains("multipart/form-data"));
            var body = new MultipartFormDataContent();
            foreach (Match hidden in Regex.Matches(form,
                         "<input type=\"hidden\" name=\"([^\"]+)\" value=\"([^\"]*)\""))
            {
                body.Add(new StringContent(WebUtility.HtmlDecode(hidden.Groups[2].Value)),
                    $"\"{hidden.Groups[1].Value}\"");
            }

            body.Add(new ByteArrayContent("%PDF-1.7 invented bill"u8.ToArray()), "\"Input.File\"", "\"bill.pdf\"");
            var response = await world.Manager.PostAsync(address, body);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }
    }
}
