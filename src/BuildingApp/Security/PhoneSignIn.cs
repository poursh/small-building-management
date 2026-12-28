using BuildingApp.Domain;
using Microsoft.AspNetCore.Identity;

namespace BuildingApp.Security;

public enum SignInOutcome
{
    SignedIn,
    Wrong,
    Locked,
    Busy,
}

/// <summary>Signs in with a phone number and a password.</summary>
public class PhoneSignIn(
    SignInManager<IdentityUser> signIns,
    UserManager<IdentityUser> users,
    IPasswordHasher<IdentityUser> hasher,
    SignInQueue queue,
    SignInFailures failures)
{
    private static readonly IdentityUser Nobody = new();
    private static string? nobodysHash;

    public async Task<(SignInOutcome Outcome, IdentityUser? User)> SignInAsync(
        string phone, string password, CancellationToken cancellation)
    {
        if (PhoneNumber.Read(phone) is not { } number)
        {
            return (SignInOutcome.Wrong, null);
        }

        using var turn = await queue.EnterAsync(cancellation);
        if (turn is null)
        {
            return (SignInOutcome.Busy, null);
        }

        if (await failures.RefusalAsync(number) is { } refusal)
        {
            return (refusal, null);
        }

        var user = await users.FindByNameAsync(number);
        if (user is null || !await signIns.CanSignInAsync(user))
        {
            // A wrong password costs one hash check and one write whether or not the number has
            // an account that may sign in. The times are alike, not proven equal.
            nobodysHash ??= hasher.HashPassword(Nobody, Guid.NewGuid().ToString());
            hasher.VerifyHashedPassword(Nobody, nobodysHash, password);
        }
        else if ((await signIns.PasswordSignInAsync(user, password, isPersistent: true, lockoutOnFailure: false)).Succeeded)
        {
            await failures.ClearAsync(number);
            return (SignInOutcome.SignedIn, user);
        }

        return (await failures.RecordAsync(number), null);
    }
}
