using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.ResidentHomeTests;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

/// <summary>The worked examples of docs/design/issue-78/notes.md. All names and amounts are invented.</summary>
internal static class ReportWorld
{
    private const string Rest = "09120000014";
    private const string RestName = "مینا ساختگی";

    /// <summary>
    /// Azar 1405, closed: unit 3 of an owner who lives there, unit 4 with a tenant from 09/15 and unit 7
    /// bought on 10/05, among twelve with equal weights. Answers the ids of the three.
    /// </summary>
    public static async Task<(int Three, int Four, int Seven)> Azar(SettingsWorld world)
    {
        var units = new Dictionary<int, int>();
        for (var number = 1; number <= 12; number++)
        {
            units[number] = number == 3
                ? await world.Unit("3")
                : await world.Unit($"{number}", RestName, Rest);
        }

        var three = units[3];
        await world.SaveBalances("",
            (await world.Holding(three, AccountKind.Monthly), "1150000", "owes"),
            (await world.Holding(three, AccountKind.Project), "2000000", "credit"));
        await world.Change($"/manager/units/{units[4]}/tenant", "1405/09/15", TenantName, Tenant);
        await Spend(world, "بیمه و سرویس آسانسور", "4200000", "1405/09/28", paid: true);
        await Spend(world, "سایر", "640000", "1405/09/21", description: "تعمیر شیر آب", unit: three);
        await Spend(world, "آب", "3240000", "1405/09/19", paid: true);
        await Spend(world, "برق مشاعات", "2520000", "1405/09/17");
        await Spend(world, "لابی و محوطه", "18000000", "1405/09/12", kind: "project");
        await Spend(world, "نظافت", "6000000", "1405/09/10", paid: true);
        await Spend(world, "گاز", "2880000", "1405/09/05", paid: true);
        await Pay(world, three, "2000000", "1405/09/08");
        await Pay(world, three, "500000", "1405/09/22");
        await Pay(world, units[4], "1000000", "1405/09/20", phone: Tenant);
        await world.Change($"/manager/units/{units[7]}/change-owner", "1405/10/05", NextName, Next);
        await ClosedWorld.Close(world);
        return (three, units[4], units[7]);
    }

    /// <summary>
    /// Dey 1405, closed: unit 5 of an owner who rents it out and has something left on the monthly
    /// account, among twelve with equal weights. Answers its id.
    /// </summary>
    public static async Task<int> Dey(SettingsWorld world)
    {
        var five = 0;
        for (var number = 1; number <= 12; number++)
        {
            if (number == 5)
            {
                five = await world.Unit("5");
            }
            else
            {
                await world.Unit($"{number}", RestName, Rest);
            }
        }

        await world.SaveBalances("",
            (await world.Holding(five, AccountKind.Monthly), "300000", "owes"),
            (await world.Holding(five, AccountKind.Project), "500000", "credit"));
        await world.Change($"/manager/units/{five}/tenant", "1405/09/10", TenantName, Tenant);
        await ClosedWorld.Close(world);
        await Later(world, 30);
        await Spend(world, "سایر", "14400000", "1405/10/12", kind: "project");
        await Spend(world, "آب", "3120000", "1405/10/15");
        await Spend(world, "نظافت", "6000000", "1405/10/20");
        await Pay(world, five, "300000", "1405/10/18", phone: Owner);
        await ClosedWorld.Close(world, 10);
        return five;
    }

    public static async Task Spend(SettingsWorld world, string category, string amount, string date,
        string kind = "monthly", bool paid = false, string description = "", int unit = 0) =>
        await Expense(world, await Category(world, category), amount, date, kind, paid, description, unit);

    /// <summary>Moves the clock and signs the manager in again, whose session has ended by then.</summary>
    public static async Task Later(SettingsWorld world, double days)
    {
        world.Clock.Advance(TimeSpan.FromDays(days));
        await TestApp.SignIn(world.Manager, TestApp.Manager, TestApp.Password);
    }

    /// <summary>The report as the page gets it, for a person who holds the unit now.</summary>
    public static async Task<MonthReport> Report(SettingsWorld world, string phone, int unit, int month = 9)
    {
        var person = await Person(world, phone);
        return await world.InDatabase(database => Task.FromResult(database.ReportOf(
            person, database.ResidentUnits(person).Single(of => of.Unit.Id == unit), new(1405, month))));
    }
}
