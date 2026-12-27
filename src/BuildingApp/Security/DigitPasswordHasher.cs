using BuildingApp.Domain;
using Microsoft.AspNetCore.Identity;

namespace BuildingApp.Security;

/// <summary>
/// Takes Persian, Arabic and Latin digits in a password as the same digit. Done here, so that
/// every way of setting and of checking a password agrees.
/// </summary>
public class DigitPasswordHasher : PasswordHasher<IdentityUser>
{
    public override string HashPassword(IdentityUser user, string password) =>
        base.HashPassword(user, Digits.ToLatin(password));

    public override PasswordVerificationResult VerifyHashedPassword(
        IdentityUser user, string hashedPassword, string providedPassword) =>
        base.VerifyHashedPassword(user, hashedPassword, Digits.ToLatin(providedPassword));
}
