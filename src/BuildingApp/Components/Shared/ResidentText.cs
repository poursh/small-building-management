using System.Globalization;
using BuildingApp.Domain;
using BuildingApp.Residents;

namespace BuildingApp.Components.Shared;

/// <summary>What the screens of a resident say.</summary>
public static class ResidentText
{
    public const string LoadFailed = "اطلاعات دریافت نشد. اتصال اینترنت را بررسی کنید و دوباره تلاش کنید.";

    public static string Account(SeenAccount account) =>
        account.Old ? "حساب ماهانه قبلی"
        : account.Kind == AccountKind.Monthly ? "حساب ماهانه" : "حساب عمرانی";

    /// <summary>
    /// The unit an address asks for, or the first without one; null when it is not among their units.
    /// </summary>
    public static ResidentUnit? Chosen(IReadOnlyList<ResidentUnit> units, string? asked) =>
        asked is null ? units.FirstOrDefault()
        : units.FirstOrDefault(unit => unit.Unit.Id.ToString(CultureInfo.InvariantCulture) == asked);
}
