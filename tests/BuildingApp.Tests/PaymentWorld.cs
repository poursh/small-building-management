using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Tests;

/// <summary>The steps a manager takes to record a payment. All names and amounts are invented.</summary>
internal static class PaymentWorld
{
    public const string List = "/manager/payments";
    public const string New = "/manager/payments/new";

    public static Dictionary<string, string> Fields(
        int unit, string amount = "1000", string date = "1405/10/06", string kind = "monthly") => new()
    {
        ["Input.Unit"] = unit == 0 ? "" : unit.ToString(), ["Input.Kind"] = kind,
        ["Input.Date"] = date, ["Input.Amount"] = amount,
    };

    /// <summary>The form as it is after the payer button: the payer of these values is on it.</summary>
    public static async Task<string> Show(
        SettingsWorld world, Dictionary<string, string> fields, string address = New)
    {
        var response = await TestApp.Submit(
            world.Manager, address, new(fields) { ["Input.Show"] = "true" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    /// <summary>The payer chosen on a page.</summary>
    public static string Payer(string page) =>
        Regex.Match(page, "<option value=\"([^\"]*)\" data-payer-option selected").Groups[1].Value;

    /// <summary>Looks up the payer and saves, choosing the person with this phone or the one offered.</summary>
    public static async Task<HttpResponseMessage> Save(
        SettingsWorld world, Dictionary<string, string> fields, string? phone = null, string address = New)
    {
        var page = await Show(world, fields, address);
        var payer = phone is null ? Payer(page) : await Person(world, phone);
        return await TestApp.Post(world.Manager, address, page, new(fields) { ["Input.Payer"] = payer });
    }

    /// <summary>Records a payment and answers its id.</summary>
    public static async Task<int> Pay(
        SettingsWorld world, int unit, string amount = "1000", string date = "1405/10/06",
        string kind = "monthly", string? phone = null)
    {
        var response = await Save(world, Fields(unit, amount, date, kind), phone);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return await world.InDatabase(database => database.Payments.MaxAsync(payment => payment.Id));
    }

    public static async Task Cancel(SettingsWorld world, int payment)
    {
        var response = await TestApp.Submit(world.Manager, $"{List}/{payment}/cancel", []);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    public static Task<string> Person(SettingsWorld world, string phone) => world.InDatabase(database =>
        database.Users.Where(user => user.UserName == phone).Select(user => user.Id).SingleAsync());

    public static Task<List<PaymentEntry>> Stored(SettingsWorld world) => world.InDatabase(database =>
        database.Payments.AsNoTracking().OrderBy(payment => payment.Id).ToListAsync());

    /// <summary>Unit 3 with its owner, and a tenant from this date.</summary>
    public static async Task<int> Rented(SettingsWorld world, string from = "1405/10/02")
    {
        var unit = await world.Unit("3");
        await world.Change($"/manager/units/{unit}/tenant", from, SettingsWorld.TenantName, SettingsWorld.Tenant);
        return unit;
    }

    public static DateOnly Day(int month, int day) => new JalaliDate(1405, month, day).ToDateOnly();
}
