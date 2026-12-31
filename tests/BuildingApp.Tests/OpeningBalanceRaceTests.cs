using System.Net;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// Opening balances saved at the same instant as a change of tenant or owner: issue 80. All names and amounts
// are invented. The clock of these tests stands at 1405/10/06.
public class OpeningBalanceRaceTests
{
    private const string Stale = "اطلاعات واحدها عوض شده است. صفحه را دوباره باز کنید.";
    private const string NotWhole = "فقط ریال کامل و بدون علامت منفی بنویسید.";
    private const string FromTheStart = "1405/09/01";
    private const string Later = "1405/10/01";
    private const AccountKind Monthly = AccountKind.Monthly;
    private const AccountKind Project = AccountKind.Project;

    [Theory]
    [InlineData("new tenant")]
    [InlineData("next tenant")]
    [InlineData("tenant leaves")]
    [InlineData("new owner")]
    [InlineData("tenant's date corrected")]
    [InlineData("later tenant corrected")]
    [InlineData("later owner corrected")]
    [InlineData("next tenant undone")]
    [InlineData("new owner undone")]
    public async Task They_are_saved_when_the_change_leaves_them_with_the_same_people(string change)
    {
        var instant = new SameInstant();
        await using var world = await SettingsWorld.Create(instant.AddTo);
        var (unit, save) = await Prepared(world, change);
        var (monthly, project) = (await world.Holding(unit, Monthly), await world.Holding(unit, Project));
        var holders = await Holders(world, monthly, project);
        var before = await Periods(world);
        var form = await world.Manager.GetStringAsync(Balances);

        var (changed, balances) = await instant.Save(save, () => TestApp.Post(world.Manager, Balances, form,
            BalanceFields("900", (monthly, "150", "owes"), (project, "70", "credit"))));

        AssertSaved(changed);
        Assert.Equal(HttpStatusCode.Redirect, balances.StatusCode);
        Assert.Equal($"{Balances}?saved=true", TestApp.PathOf(balances.Headers.Location));
        Assert.Equal(new[] { (monthly, -150L), (project, 70L) }.Order(), await world.Stored());
        Assert.Equal(900, await Fund(world));
        Assert.Equal(holders, await Holders(world, monthly, project));
        await AssertChanged(world, before, unit);
    }

    [Theory]
    [InlineData("tenant from the start")]
    [InlineData("first tenant corrected")]
    [InlineData("first tenant undone")]
    [InlineData("first owner corrected")]
    public async Task Nothing_is_saved_when_the_change_gives_them_to_another_person(string change)
    {
        var instant = new SameInstant();
        await using var world = await SettingsWorld.Create(instant.AddTo);
        var (unit, save) = await Prepared(world, change);
        var (monthly, project) = (await world.Holding(unit, Monthly), await world.Holding(unit, Project));
        // One that the change allows, which stays as it is.
        await world.SaveBalances("5", (project, "40", "credit"));
        var before = await Periods(world);
        var form = await world.Manager.GetStringAsync(Balances);

        var (changed, balances) = await instant.Save(save, () => TestApp.Post(world.Manager, Balances, form,
            BalanceFields("900", (monthly, "150", "owes"), (project, "70", "credit"))));

        AssertSaved(changed);
        var html = await TestApp.Read(balances);
        Assert.Equal(HttpStatusCode.OK, balances.StatusCode);
        Assert.Contains($"<div class=\"alert error\" role=\"alert\" tabindex=\"-1\" autofocus>{Stale}</div>", html);
        Assert.Equal([(project, 40L)], await world.Stored());
        Assert.Equal(5, await Fund(world));
        await AssertChanged(world, before, unit);
    }

    // The page is shown again for a wrong amount, with the people as the change left them.
    [Theory]
    [InlineData("new tenant", OwnerName, "مالک")]
    [InlineData("next tenant", TenantName, "مستأجر پیشین")]
    [InlineData("next tenant undone", TenantName, "مستأجر")]
    [InlineData("new owner", OwnerName, "مالک پیشین")]
    [InlineData("new owner undone", OwnerName, "مالک")]
    public async Task The_role_next_to_a_name_is_the_one_after_the_change(string change, string name, string role)
    {
        var instant = new SameInstant();
        await using var world = await SettingsWorld.Create(instant.AddTo);
        var (unit, save) = await Prepared(world, change);
        var monthly = await world.Holding(unit, Monthly);
        var form = await world.Manager.GetStringAsync(Balances);

        var (changed, balances) = await instant.Save(save,
            () => TestApp.Post(world.Manager, Balances, form, BalanceFields("900", (monthly, "1.5", "owes"))));

        AssertSaved(changed);
        var html = await TestApp.Read(balances);
        Assert.Contains($">{NotWhole}</p>", html);
        Assert.Contains($"ماهانه · به نام <bdi>{name}</bdi> ({role})", html);
        Assert.Empty(await world.Stored());
    }

    [Fact]
    public async Task A_name_is_the_one_after_it_was_edited()
    {
        var instant = new SameInstant();
        await using var world = await SettingsWorld.Create(instant.AddTo);
        var unit = await world.Unit("3");
        var monthly = await world.Holding(unit, Monthly);
        var address = $"/manager/units/{unit}/people/{await PaymentWorld.Person(world, Owner)}/edit";
        var form = await world.Manager.GetStringAsync(Balances);

        var (_, balances) = await instant.Save(
            () => TestApp.Submit(world.Manager, address, new() { ["Input.Name"] = NextName, ["Input.Phone"] = Owner }),
            () => TestApp.Post(world.Manager, Balances, form, BalanceFields("900", (monthly, "1.5", "owes"))));

        Assert.Contains($"ماهانه · به نام <bdi>{NextName}</bdi> (مالک)", await TestApp.Read(balances));
    }

    // Before it waits for the lock the page reads the records one after another. A person who comes in
    // between is on a period and must be among the people too.
    [Fact]
    public async Task A_person_who_comes_while_the_page_reads_gives_no_error()
    {
        var between = new BetweenReads();
        await using var world = await SettingsWorld.Create(between.AddTo);
        var (unit, save) = await Prepared(world, "first owner corrected");
        var monthly = await world.Holding(unit, Monthly);
        var form = await world.Manager.GetStringAsync(Balances);
        between.Make(async () => AssertSaved(await save()));

        var response = await TestApp.Post(world.Manager, Balances, form, BalanceFields("900", (monthly, "150", "owes")));

        Assert.True(between.Made);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(Stale, await TestApp.Read(response));
        Assert.Empty(await world.Stored());
    }

    /// <summary>A unit on which this change is confirmed but not saved, and what saves it.</summary>
    private static async Task<(int Unit, Func<Task<HttpResponseMessage>> Save)> Prepared(
        SettingsWorld world, string change)
    {
        var unit = await world.Unit("3");
        var page = $"/manager/units/{unit}";
        if (change is "next tenant" or "tenant leaves" or "tenant's date corrected" or "later tenant corrected"
            or "next tenant undone" or "first tenant corrected" or "first tenant undone")
        {
            await world.Change($"{page}/tenant",
                change is "tenant's date corrected" or "later tenant corrected" ? Later : FromTheStart, TenantName, Tenant);
        }

        if (change is "next tenant undone")
        {
            await world.Change($"{page}/change-tenant", Later, NextName, Next);
        }

        if (change is "later owner corrected" or "new owner undone")
        {
            await world.Change($"{page}/change-owner", Later, TenantName, Tenant);
        }

        var (address, review) = change switch
        {
            "new tenant" => await Review("tenant", Later, TenantName, Tenant),
            "tenant from the start" => await Review("tenant", FromTheStart, TenantName, Tenant),
            "next tenant" => await Review("change-tenant", Later, NextName, Next),
            "tenant leaves" => await Review("change-tenant", Later, noNew: true),
            "new owner" => await Review("change-owner", Later, NextName, Next),
            "tenant's date corrected" => await Review("correct-tenant", "1405/10/03"),
            "later tenant corrected" => await Review("correct-tenant", Later, NextName, Next),
            "later owner corrected" => await Review("correct-owner", Later, NextName, Next),
            "first tenant corrected" => await Review("correct-tenant", FromTheStart, NextName, Next),
            "first owner corrected" => await Review("correct-owner", FromTheStart, NextName, Next),
            "next tenant undone" or "first tenant undone" => await Undo("correct-tenant"),
            "new owner undone" => await Undo("correct-owner"),
            _ => throw new ArgumentOutOfRangeException(nameof(change)),
        };
        Assert.Contains("name=\"Input.Step\" value=\"save\"", review);
        return (unit, () => world.Save(address, review));

        async Task<(string, string)> Review(
            string form, string date, string name = "", string phone = "", bool noNew = false) =>
            ($"{page}/{form}", await world.Review($"{page}/{form}", date, name, phone, noNew));

        async Task<(string, string)> Undo(string form) => ($"{page}/{form}", await world.ReviewUndo($"{page}/{form}"));
    }

    private static void AssertSaved(HttpResponseMessage change)
    {
        Assert.Equal(HttpStatusCode.Redirect, change.StatusCode);
        Assert.Contains("?saved=", TestApp.PathOf(change.Headers.Location));
    }

    // Another state than before, in which both accounts have one holder on every day.
    private static async Task AssertChanged(SettingsWorld world, List<Period> before, int unit)
    {
        var after = await Periods(world);
        Assert.NotEqual(before, after);
        foreach (var kind in new[] { Monthly, Project })
        {
            DateOnly? next = Start;
            foreach (var period in after.Where(p => p.Unit == unit && p.Kind == kind).OrderBy(p => p.From))
            {
                Assert.Equal(next, period.From);
                next = period.Until;
            }

            Assert.Null(next);
        }
    }

    private sealed record Period(int Id, int Unit, AccountKind Kind, string Person, DateOnly From, DateOnly? Until);

    private static Task<List<Period>> Periods(SettingsWorld world) => world.InDatabase(database =>
        database.Holdings.OrderBy(h => h.Id)
            .Select(h => new Period(h.Id, h.UnitId, h.Kind, h.PersonId, h.From, h.Until)).ToListAsync());

    private static async Task<(string, string)> Holders(SettingsWorld world, int monthly, int project)
    {
        var periods = await Periods(world);
        return (periods.Single(p => p.Id == monthly).Person, periods.Single(p => p.Id == project).Person);
    }

    private static Task<long> Fund(SettingsWorld world) =>
        world.InDatabase(database => Task.FromResult(database.OpeningFund()));
}
