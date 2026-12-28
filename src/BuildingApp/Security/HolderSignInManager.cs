using System.Security.Claims;
using BuildingApp.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BuildingApp.Security;

/// <summary>
/// Refuses someone recorded as an owner or tenant who holds nothing now, unless they are a manager:
/// at sign-in, and at the next request of a session that is open.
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

    // A handover is never dated after today, so a holding with an end has ended. A correction can
    // leave a person with no holding at all, so the person's record is what is looked for.
    private async Task<bool> HasLeftAsync(string person) =>
        await database.People.AnyAsync(recorded => recorded.Id == person)
        && !await database.Holdings.AnyAsync(holding => holding.PersonId == person && holding.Until == null);
}
