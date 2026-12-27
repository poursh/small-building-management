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
}
