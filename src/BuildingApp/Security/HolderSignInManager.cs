using System.Security.Claims;
using BuildingApp.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BuildingApp.Security;

/// <summary>
/// Refuses an owner or tenant whose holdings have all ended, unless they are a manager: at sign-in,
/// and at the next request of a session that is open.
/// </summary>
public class HolderSignInManager(
    AppDbContext database,
    UserManager<IdentityUser> users,
    IHttpContextAccessor context,
    IUserClaimsPrincipalFactory<IdentityUser> claims,
    IOptions<IdentityOptions> options,
    ILogger<SignInManager<IdentityUser>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<IdentityUser> confirmation)
    : SignInManager<IdentityUser>(users, context, claims, options, logger, schemes, confirmation)
{
    public override async Task<bool> CanSignInAsync(IdentityUser user) =>
        await base.CanSignInAsync(user)
        && (await UserManager.IsInRoleAsync(user, RoleNames.Manager) || !await HasLeftAsync(user.Id));

    public override async Task<IdentityUser?> ValidateSecurityStampAsync(ClaimsPrincipal? principal) =>
        await base.ValidateSecurityStampAsync(principal) is { } user && await CanSignInAsync(user) ? user : null;

    // A handover is never dated after today, so a holding with an end has ended.
    private async Task<bool> HasLeftAsync(string person) =>
        await database.Holdings.AnyAsync(holding => holding.PersonId == person)
        && !await database.Holdings.AnyAsync(holding => holding.PersonId == person && holding.Until == null);
}
