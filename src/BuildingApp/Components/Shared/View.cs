using System.Globalization;
using System.Security.Claims;
using BuildingApp.Security;

namespace BuildingApp.Components.Shared;

/// <summary>Which of the two sides of the application an account is looking at.</summary>
public static class View
{
    public const string ResidentQuery = "resident";

    /// <summary>A manager who is also a resident chooses; the others have one view.</summary>
    public static bool IsResident(ClaimsPrincipal user, string? asked) =>
        user.IsInRole(RoleNames.Resident) && (!user.IsInRole(RoleNames.Manager) || asked == ResidentQuery);

    /// <summary>
    /// The unit an address names, to be carried to the next page. Only a number is carried; whether
    /// it is theirs is for the page that shows it to answer.
    /// </summary>
    public static int? Unit(string? asked) =>
        int.TryParse(asked, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;

    /// <summary>
    /// The address of a page that both sides have, keeping the side and, on the side of a resident,
    /// the chosen unit.
    /// </summary>
    public static string Address(string page, bool resident, string? unit = null) =>
        !resident ? page
        : Unit(unit) is { } id ? $"{page}?view={ResidentQuery}&unit={id}"
        : $"{page}?view={ResidentQuery}";
}
