using System.Security.Claims;
using BuildingApp.Persistence;
using Microsoft.AspNetCore.Identity;

namespace BuildingApp.Security;

public enum PasswordChangeOutcome
{
    /// <summary>The current password was right; a new one, if given, is saved.</summary>
    Accepted,
    WrongCurrent,
    Locked,
    Busy,
}

/// <summary>
/// Changes the password of the signed-in user. The current password is checked in the same line
/// and counted by the same lockout as at sign-in.
/// </summary>
public class PasswordChange(
    AppDbContext database,
    SignInManager<IdentityUser> signIns,
    UserManager<IdentityUser> users,
    SignInQueue queue,
    SignInFailures failures)
{
    /// <param name="replacement">
    /// Null when the new password cannot be used: the current one is then only checked, and counted.
    /// </param>
    public async Task<PasswordChangeOutcome> ChangeAsync(
        ClaimsPrincipal signedIn, string current, string? replacement, CancellationToken cancellation)
    {
        using var turn = await queue.EnterAsync(cancellation);
        if (turn is null)
        {
            return PasswordChangeOutcome.Busy;
        }

        var user = await users.GetUserAsync(signedIn)
            ?? throw new InvalidOperationException("The signed-in account does not exist.");
        // The security stamp check may have loaded the account earlier in this request. Read it
        // again while holding the turn, so that a change made just before is seen.
        await database.Entry(user).ReloadAsync(cancellation);
        var phone = user.UserName!;
        if (await failures.RefusalAsync(phone) is { } refusal)
        {
            return Outcome(refusal);
        }

        if (!await users.CheckPasswordAsync(user, current))
        {
            return Outcome(await failures.RecordAsync(phone));
        }

        await failures.ClearAsync(phone);
        if (replacement is null)
        {
            return PasswordChangeOutcome.Accepted;
        }

        // Fails only when the account was changed from elsewhere at the same moment.
        if (!(await users.ChangePasswordAsync(user, current, replacement)).Succeeded)
        {
            return PasswordChangeOutcome.Busy;
        }

        // The change ends every session at its next check; this one gets a new cookie.
        await signIns.RefreshSignInAsync(user);
        return PasswordChangeOutcome.Accepted;
    }

    private static PasswordChangeOutcome Outcome(SignInOutcome refused) => refused switch
    {
        SignInOutcome.Locked => PasswordChangeOutcome.Locked,
        SignInOutcome.Busy => PasswordChangeOutcome.Busy,
        _ => PasswordChangeOutcome.WrongCurrent,
    };
}
