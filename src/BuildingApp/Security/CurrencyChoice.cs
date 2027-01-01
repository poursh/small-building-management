using System.Security.Claims;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.AspNetCore.Identity;

namespace BuildingApp.Security;

/// <summary>
/// The unit each person chose for amounts, kept with their account as a claim that is there only for
/// tomans. The signed-in user is made again at each request, with the claims of the account, so the
/// choice applies to all their sessions and costs no query.
/// </summary>
public class CurrencyChoice(AppDbContext database, UserManager<IdentityUser> users)
{
    private const string ClaimType = "currency";

    public static Currency Of(ClaimsPrincipal user) =>
        user.HasClaim(ClaimType, Currency.Toman.Value) ? Currency.Toman : Currency.Rial;

    /// <summary>Changes the choice of the signed-in person; an unknown value changes nothing.</summary>
    public async Task ChooseAsync(ClaimsPrincipal signedIn, string? asked)
    {
        if (Currency.Known(asked) is not { } currency)
        {
            return;
        }

        // Holds the write lock from here, so that choices sent at once follow each other.
        await using var transaction = await database.Database.BeginTransactionAsync();
        var user = await users.GetUserAsync(signedIn)
            ?? throw new InvalidOperationException("The signed-in account does not exist.");
        // The security stamp check loaded the account earlier in this request.
        await database.Entry(user).ReloadAsync();
        var stored = (await users.GetClaimsAsync(user)).Where(claim => claim.Type == ClaimType).ToList();
        if (stored.Count > 0)
        {
            Check(await users.RemoveClaimsAsync(user, stored));
        }

        if (currency != Currency.Rial)
        {
            Check(await users.AddClaimAsync(user, new(ClaimType, currency.Value)));
        }

        await transaction.CommitAsync();
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"The unit was not saved: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }
    }
}
