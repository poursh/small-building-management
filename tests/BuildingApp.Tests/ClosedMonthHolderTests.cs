using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// Changes of tenant and owner while Azar 1405 is closed: docs/design/issue-77/notes.md. All names and
// numbers are invented. The clock of these tests stands at 1405/10/06.
public class ClosedMonthHolderTests
{
    private const string LastClosed = "1405/09/30";
    private const string FirstOpen = "1405/10/01";
    private const string R1 = "آذر ۱۴۰۵ بسته است. تاریخ را ۱۴۰۵/۱۰/۰۱ یا پس از آن بنویسید، یا اول ماه را در «بستن ماه‌ها» بازگشایی کنید.";
    private const string Limit = "ثبت‌ها تا پایان آذر ۱۴۰۵ بسته است؛ از ۱۴۰۵/۱۰/۰۱ بنویسید.";
    private const string Summary = "ادامه ممکن نیست. موارد زیر را درست کنید.";
    private const string Confirm = "name=\"Input.Step\" value=\"save\"";
    private const string Link = "<a href=\"/manager/settings/months\">رفتن به «بستن ماه‌ها»</a>";

    public static TheoryData<string, bool> Changes => new()
    {
        { "tenant", false }, { "change-tenant", false }, { "change-tenant", true }, { "change-owner", false },
    };

    [Theory]
    [MemberData(nameof(Changes))]
    public async Task A_change_is_refused_on_a_closed_day_before_it_is_confirmed(string page, bool noNew)
    {
        await using var world = await SettingsWorld.Create();
        var address = await Unit(world, page);
        await ClosedWorld.Close(world);
        var before = await Holdings(world);

        var refused = WebUtility.HtmlDecode(await Review(world, address, LastClosed, noNew));

        Assert.Contains($">{R1}</p>", refused);
        Assert.Contains(Summary, refused);
        Assert.Contains($"value=\"{LastClosed}\"", refused);
        Assert.DoesNotContain(Confirm, refused);
        Assert.Equal(before, await Holdings(world));

        var allowed = await Review(world, address, FirstOpen, noNew);
        Assert.Contains(Confirm, allowed);
        Assert.Equal(HttpStatusCode.Redirect, (await world.Save(address, allowed)).StatusCode);
        Assert.NotEqual(before, await Holdings(world));
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public async Task A_change_confirmed_before_closing_is_refused_when_it_is_saved(string page, bool noNew)
    {
        await using var world = await SettingsWorld.Create();
        var address = await Unit(world, page);
        var confirm = await Review(world, address, LastClosed, noNew);
        Assert.Contains(Confirm, confirm);
        await ClosedWorld.Close(world);
        var before = await Holdings(world);

        var response = await world.Save(address, confirm);
        var html = await TestApp.Read(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($">{R1}</p>", html);
        Assert.Contains($"value=\"{LastClosed}\"", html);
        Assert.DoesNotContain(Confirm, html);
        if (!noNew)
        {
            Assert.Contains($"value=\"{NextName}\"", html);
        }

        Assert.Equal(before, await Holdings(world));
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public async Task A_month_closed_while_a_change_is_being_saved_still_refuses_it(string page, bool noNew)
    {
        await using var world = await SettingsWorld.Create();
        var address = await Unit(world, page);
        var confirm = await Review(world, address, LastClosed, noNew);
        var before = await Holdings(world);

        var response = await ClosedWorld.CloseDuring(world, () => world.Save(address, confirm));

        Assert.Contains($">{R1}</p>", await TestApp.Read(response));
        Assert.Equal(before, await Holdings(world));
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public async Task A_change_saved_before_closing_is_saved_when_it_is_sent_again(string page, bool noNew)
    {
        await using var world = await SettingsWorld.Create();
        var address = await Unit(world, page);
        var confirm = await Review(world, address, LastClosed, noNew);
        var first = await world.Save(address, confirm);
        await ClosedWorld.Close(world);

        var again = await world.Save(address, confirm);

        Assert.Contains("?saved=", first.Headers.Location!.OriginalString);
        Assert.Equal(first.Headers.Location, again.Headers.Location);
    }

    [Theory]
    [InlineData("tenant", "روزی که واحد تحویل مستأجر شد. " + Limit)]
    [InlineData("change-tenant", "از این تاریخ، هزینه‌ها به نام نفر تازه است. " + Limit)]
    [InlineData("change-owner", "مانده مالک پیشین نزد او می‌ماند. " + Limit)]
    public async Task The_help_of_the_date_says_the_first_open_day(string page, string help)
    {
        await using var world = await SettingsWorld.Create();
        var address = await Unit(world, page);
        Assert.DoesNotContain("بسته است", await world.Page(address));
        await ClosedWorld.Close(world);

        Assert.Contains($">{help}</p>", await world.Page(address));
    }

    // Recorded on an open day: its date does not go into the closed month, and it can be undone.
    [Theory]
    [InlineData("tenant")]
    [InlineData("owner")]
    public async Task An_open_change_is_corrected_and_undone_on_open_days_only(string who)
    {
        await using var world = await SettingsWorld.Create();
        var (unit, address) = await Recorded(world, who, "1405/10/04");
        await ClosedWorld.Close(world);
        var before = await Holdings(world);
        Assert.Contains($">{Limit}</p>", await world.Page(address));

        var refused = WebUtility.HtmlDecode(await world.Review(address, LastClosed));
        Assert.Contains($">{R1}</p>", refused);
        Assert.DoesNotContain(Confirm, refused);
        Assert.Equal(before, await Holdings(world));

        await world.Change(address, FirstOpen);
        Assert.NotEqual(before, await Holdings(world));
        Assert.Contains($"href=\"{address}\"", await world.Page($"/manager/units/{unit}"));
        var undone = await world.Save(address, await world.ReviewUndo(address));
        Assert.Equal($"/manager/units/{unit}?saved=undo", TestApp.PathOf(undone.Headers.Location));
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("owner")]
    [InlineData("left")]
    public async Task A_change_recorded_on_a_closed_day_is_not_corrected_or_undone(string who)
    {
        await using var world = await SettingsWorld.Create();
        var (unit, address) = await Recorded(world, who, "1405/09/15");
        var form = await world.Manager.GetStringAsync(address);
        var forms = Regex.Matches(form, "<form.*?</form>", RegexOptions.Singleline).Select(m => m.Value).ToList();
        var confirm = await world.Review(address, FirstOpen);
        var undo = await world.ReviewUndo(address);
        Assert.Contains(Confirm, confirm);
        await ClosedWorld.Close(world);
        var before = await Holdings(world);

        var correcting = new Dictionary<string, string> { ["Input.Date"] = FirstOpen };
        foreach (var response in new[]
        {
            await TestApp.Post(world.Manager, address, forms[0], correcting), await world.Save(address, confirm),
        })
        {
            var html = await TestApp.Read(response);
            Assert.Matches("role=\"alert\" tabindex=\"-1\" autofocus>\\s*<p>اصلاح ممکن نیست.</p>\\s*"
                + "<p>ثبت فعلی از ۱۴۰۵/۰۹/۱۵ است و آذر ۱۴۰۵ بسته است. اول ماه را بازگشایی کنید، سپس دوباره اصلاح کنید.</p>", html);
            Assert.Contains("<a class=\"button secondary\" href=\"/manager/settings/months\">رفتن به «بستن ماه‌ها»</a>", html);
            Assert.Contains($"value=\"{FirstOpen}\"", html);
            Assert.Contains(">ادامه و بررسی</button>", html);
        }

        foreach (var response in new[]
        {
            await TestApp.Post(world.Manager, address, forms[1], new() { ["Input.Step"] = "undo" }),
            await world.Save(address, undo),
        })
        {
            Assert.Matches("<p>برگرداندن ممکن نیست.</p>\\s*<p>ثبت فعلی از ۱۴۰۵/۰۹/۱۵ است و آذر ۱۴۰۵ بسته است. "
                + "اول ماه را بازگشایی کنید، سپس دوباره برگردانید.</p>", await TestApp.Read(response));
        }

        Assert.Equal(before, await Holdings(world));
        Assert.Equal($"/manager/units/{unit}", TestApp.PathOf((await world.Manager.GetAsync(address)).Headers.Location));
    }

    [Fact]
    public async Task The_wrong_first_owner_is_not_corrected()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        var address = $"/manager/units/{unit}/correct-owner";
        var form = await world.Manager.GetStringAsync(address);
        await ClosedWorld.Close(world);
        var before = await Holdings(world);

        var html = await TestApp.Read(await TestApp.Post(world.Manager, address, form, new()
        {
            ["Input.Name"] = NextName, ["Input.Phone"] = Next, ["Input.Password"] = "first-pass-1",
        }));

        Assert.Contains("ثبت فعلی از ۱۴۰۵/۰۹/۰۱ است و آذر ۱۴۰۵ بسته است.", html);
        Assert.Contains($"value=\"{NextName}\"", html);
        Assert.Equal(before, await Holdings(world));
    }

    // Only the last closed month is named by its lock; the message names the first one that would change.
    [Fact]
    public async Task The_month_named_is_the_earliest_that_would_change()
    {
        await using var world = await SettingsWorld.Create();
        var (_, address) = await Recorded(world, "tenant", "1405/10/04");
        var form = await world.Manager.GetStringAsync(address);
        world.Clock.Advance(TimeSpan.FromDays(40));
        // The session has ended by then.
        await TestApp.SignIn(world.Manager, TestApp.Manager, TestApp.Password);
        await ClosedWorld.Close(world, through: 10);

        var html = await TestApp.Read(await TestApp.Post(world.Manager, address,
            Regex.Match(form, "<form.*?</form>", RegexOptions.Singleline).Value, new() { ["Input.Date"] = LastClosed }));

        Assert.Contains("ثبت فعلی از ۱۴۰۵/۱۰/۰۴ است و آذر ۱۴۰۵ بسته است.", html);
    }

    [Fact]
    public async Task The_unit_page_says_what_is_closed_and_offers_only_what_is_possible()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/15", TenantName, Tenant);
        var page = $"/manager/units/{unit}";
        Assert.DoesNotContain("بسته است", await world.Page(page));
        await ClosedWorld.Close(world);

        var html = await world.Page(page);

        Assert.Contains("<p>ثبت‌ها تا پایان آذر ۱۴۰۵ بسته است. تغییر مالک یا مستأجر از ۱۴۰۵/۱۰/۰۱ به بعد ثبت می‌شود.</p>", html);
        Assert.Contains(Link, html);
        Assert.Equal(2, Regex.Count(html, "<p class=\"field-help\">ثبت فعلی در ماه بسته است و اصلاح نمی‌شود.</p>"));
        Assert.DoesNotContain("اصلاح ثبت اشتباه", html);
        Assert.Contains($"href=\"{page}/change-tenant\"", html);
        Assert.Contains($"href=\"{page}/change-owner\"", html);

        // A new tenant on an open day: only the owner's record is closed.
        await world.Change($"{page}/change-tenant", FirstOpen, NextName, Next);
        html = await world.Page(page);
        Assert.Single(Regex.Matches(html, "ثبت فعلی در ماه بسته است"));
        Assert.Contains($"href=\"{page}/correct-tenant\">اصلاح ثبت اشتباه</a>", html);
    }

    [Fact]
    public async Task The_unit_page_says_that_the_departure_of_the_last_tenant_is_closed()
    {
        await using var world = await SettingsWorld.Create();
        var (unit, _) = await Recorded(world, "left", "1405/09/15");
        await ClosedWorld.Close(world);

        var html = await world.Page($"/manager/units/{unit}");

        Assert.Contains("<p class=\"field-help\">آخرین تغییر در ماه بسته است و اصلاح نمی‌شود.</p>", html);
        Assert.DoesNotContain("/correct-tenant", html);
    }

    // Judged by its effect: whatever the change, a closed day keeps its holders, or nothing is saved.
    [Fact]
    public async Task No_change_gives_a_closed_day_another_holder()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Unit("4", NextName, Next);
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/20", TenantName, Tenant);
        await world.Change($"/manager/units/{unit}/change-tenant", "1405/10/02", noNew: true);
        await ClosedWorld.Close(world);
        var next = await Person(world, Next);
        int[] days = [-12, -3, -1, 0, 1, 3];
        List<(string Name, Func<ResidentRegistry, Unit, Task> Change)> changes =
        [
            ("undo tenant", (registry, u) => registry.UndoTenantAsync(u)),
            ("undo owner", (registry, u) => registry.UndoOwnerAsync(u)),
        ];
        foreach (var day in days.Select(offset => Day(10, 1).AddDays(offset)))
        {
            changes.Add(($"tenant {day}", (registry, u) => registry.ChangeTenantAsync(u, next, day)));
            changes.Add(($"owner {day}", (registry, u) => registry.ChangeOwnerAsync(u, next, day)));
            changes.Add(($"correct tenant {day}", (registry, u) => registry.CorrectTenantAsync(u, null, day)));
            changes.Add(($"correct owner {day}", (registry, u) => registry.CorrectOwnerAsync(u, null, day)));
            changes.Add(($"correct owner person {day}", (registry, u) => registry.CorrectOwnerAsync(u, next, day)));
        }

        // The state above, and the same after a new owner on an open day.
        var (saved, refused) = (0, 0);
        for (var round = 0; round < 2; round++)
        {
            foreach (var (name, change) in changes)
            {
                using var scope = world.App.Factory.Services.CreateScope();
                var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await using var transaction = await database.Database.BeginTransactionAsync();
                var before = ClosedDays(database, unit);
                try
                {
                    await change(scope.ServiceProvider.GetRequiredService<ResidentRegistry>(),
                        database.Units.Single(u => u.Id == unit));
                    Assert.True(before.SequenceEqual(ClosedDays(database, unit)), name);
                    saved++;
                }
                catch (ClosedMonthException exception)
                {
                    // Refused only for a day that did change, and the first one is named.
                    var first = before.Zip(ClosedDays(database, unit)).First(pair => pair.First != pair.Second).First;
                    Assert.Equal((name, first.Day), (name, exception.Day));
                    refused++;
                }
                catch (InvalidOperationException)
                {
                    // Not possible on that day for another reason.
                }
            }

            if (round == 0)
            {
                Assert.True(saved > 0 && refused > 0, $"{saved} saved, {refused} refused");
                await world.Change($"/manager/units/{unit}/change-owner", "1405/10/04", "هوشنگ خیالی", "09120000021");
                next = await Person(world, Tenant);
            }
        }
    }

    // A tenancy moved later before the closing leaves a payment from before its first day with the tenant.
    // Another tenant would take it, and with it a part of the closed balance.
    [Fact]
    public async Task A_payment_of_a_closed_day_does_not_go_to_another_person()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("3");
        await world.Change($"/manager/units/{unit}/tenant", "1405/09/15", TenantName, Tenant);
        await Pay(world, unit, "500", "1405/09/20");
        var address = $"/manager/units/{unit}/correct-tenant";
        await world.Change(address, "1405/10/02");
        await ClosedWorld.Close(world);
        var before = await Holdings(world);

        var html = WebUtility.HtmlDecode(await world.Review(address, "1405/10/02", NextName, Next));

        Assert.Contains("اصلاح ممکن نیست.", html);
        Assert.DoesNotContain(Confirm, html);
        Assert.Equal(before, await Holdings(world));
    }

    // The holders of both accounts of a unit on every day of Azar.
    private static List<(DateOnly Day, string? Monthly, string? Project)> ClosedDays(AppDbContext database, int unit)
    {
        var history = database.HistoryOf(unit);
        return
        [
            .. Enumerable.Range(0, 30).Select(offset => Start.AddDays(offset)).Select(day =>
                (day, history.HolderOn(AccountKind.Monthly, day), history.HolderOn(AccountKind.Project, day))),
        ];
    }

    // The page of a change, on a unit that it can be made on. The current people came during Azar.
    private static async Task<string> Unit(SettingsWorld world, string page)
    {
        var unit = await world.Unit("3");
        if (page != "tenant")
        {
            await world.Change($"/manager/units/{unit}/tenant", "1405/09/10", TenantName, Tenant);
        }

        return $"/manager/units/{unit}/{page}";
    }

    private static Task<string> Review(SettingsWorld world, string address, string date, bool noNew) =>
        noNew ? world.Review(address, date, noNew: true) : world.Review(address, date, NextName, Next);

    /// <summary>A unit with a change on this day, and the page that corrects it.</summary>
    private static async Task<(int Unit, string Address)> Recorded(SettingsWorld world, string who, string date)
    {
        var unit = await world.Unit("3");
        var page = $"/manager/units/{unit}";
        if (who == "owner")
        {
            await world.Change($"{page}/change-owner", date, NextName, Next);
            return (unit, $"{page}/correct-owner");
        }

        await world.Change($"{page}/tenant", who == "left" ? "1405/09/05" : date, TenantName, Tenant);
        if (who == "left")
        {
            await world.Change($"{page}/change-tenant", date, noNew: true);
        }

        return (unit, $"{page}/correct-tenant");
    }

    private static Task<List<(int, string, DateOnly, DateOnly?)>> Holdings(SettingsWorld world) =>
        world.InDatabase(async database => (await database.Holdings.AsNoTracking().OrderBy(h => h.Id).ToListAsync())
            .Select(h => (h.Id, h.PersonId, h.From, h.Until)).ToList());
}
