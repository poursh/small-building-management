using BuildingApp.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BuildingApp.Security;

public enum SignInOutcome
{
    SignedIn,
    Wrong,
    Locked,
}

/// <summary>Signs in with a phone number and a password.</summary>
public class PhoneSignIn(
    SignInManager<IdentityUser> signIns,
    UserManager<IdentityUser> users,
    IPasswordHasher<IdentityUser> hasher,
    IOptions<IdentityOptions> options,
    SignInGate gate)
{
    private static readonly IdentityUser Nobody = new();
    private static string? nobodysHash;

    public async Task<(SignInOutcome Outcome, IdentityUser? User)> SignInAsync(string phone, string password)
    {
        if (PhoneNumber.Read(phone) is not { } number)
        {
            return (SignInOutcome.Wrong, null);
        }

        await gate.Turn.WaitAsync();
        try
        {
            if (await users.FindByNameAsync(number) is not { } user)
            {
                return (RefuseUnknown(number, password), null);
            }

            var result = await signIns.PasswordSignInAsync(user, password, isPersistent: true, lockoutOnFailure: true);
            return result.Succeeded
                ? (SignInOutcome.SignedIn, user)
                : (result.IsLockedOut ? SignInOutcome.Locked : SignInOutcome.Wrong, null);
        }
        finally
        {
            gate.Turn.Release();
        }
    }

    private SignInOutcome RefuseUnknown(string number, string password)
    {
        if (gate.IsLocked(number))
        {
            return SignInOutcome.Locked;
        }

        // The same work as for a real account, so the time taken does not tell them apart.
        nobodysHash ??= hasher.HashPassword(Nobody, Guid.NewGuid().ToString());
        hasher.VerifyHashedPassword(Nobody, nobodysHash, password);

        var lockout = options.Value.Lockout;
        return gate.Fail(number, lockout.MaxFailedAccessAttempts, lockout.DefaultLockoutTimeSpan)
            ? SignInOutcome.Locked
            : SignInOutcome.Wrong;
    }
}
