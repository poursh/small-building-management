using BuildingApp.Domain;
using BuildingApp.Security;
using Microsoft.AspNetCore.Identity;

namespace BuildingApp;

/// <summary>
/// The server command that creates a manager account, or resets the password of an account and
/// makes it a manager.
/// </summary>
public static class ManagerCommand
{
    public const string Name = "set-manager";

    public static async Task<int> RunAsync(IServiceProvider services, string[] arguments, TextWriter output)
    {
        if (arguments is not [var typedPhone, var password])
        {
            output.WriteLine($"Usage: {Name} <phone> <password>");
            return 1;
        }

        if (PhoneNumber.Read(typedPhone) is not { } phone)
        {
            output.WriteLine("The phone number must be 11 digits starting with 0.");
            return 1;
        }

        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await users.FindByNameAsync(phone);
        var isNew = user is null;

        IdentityResult result;
        if (user is null)
        {
            user = new IdentityUser { UserName = phone, PhoneNumber = phone };
            result = await users.CreateAsync(user, password);
        }
        else
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            result = await users.ResetPasswordAsync(user, token, password);
            if (result.Succeeded)
            {
                result = await users.SetLockoutEndDateAsync(user, null);
            }

            if (result.Succeeded)
            {
                result = await users.ResetAccessFailedCountAsync(user);
            }
        }

        if (result.Succeeded && !await users.IsInRoleAsync(user, RoleNames.Manager))
        {
            result = await users.AddToRoleAsync(user, RoleNames.Manager);
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                output.WriteLine(error.Description);
            }

            return 1;
        }

        output.WriteLine(isNew
            ? $"Manager account {phone} created."
            : $"Password of {phone} reset. The account is a manager.");
        return 0;
    }
}
