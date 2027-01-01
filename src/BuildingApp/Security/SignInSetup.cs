using BuildingApp.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BuildingApp.Security;

public static class SignInSetup
{
    public static IServiceCollection AddSignIn(this IServiceCollection services)
    {
        services.AddIdentity<IdentityUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequiredUniqueChars = 1;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                // Read by SignInFailures, which counts in place of Identity.
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager<HolderSignInManager>()
            .AddDefaultTokenProviders();
        services.AddScoped<IPasswordHasher<IdentityUser>, DigitPasswordHasher>();
        services.AddScoped<PhoneSignIn>();
        services.AddScoped<PasswordChange>();
        services.AddScoped<CurrencyChoice>();
        // The unit of whoever asks for the page. A page or part that shows an amount asks for it here,
        // or is given the unit of its form.
        services.AddScoped(request => CurrencyChoice.Of(
            request.GetRequiredService<IHttpContextAccessor>().HttpContext!.User));
        services.AddSingleton<SignInQueue>();
        services.AddScoped<SignInFailures>();
        services.AddSingleton(TimeProvider.System);

        // The container is reached over plain HTTP, so a cookie is marked secure only when the
        // request is secure.
        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/sign-in";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = true;
            // The sign-in page redirects to the return address itself; the handler would put
            // the address into the header as it was typed.
            options.Events.OnRedirectToReturnUrl = _ => Task.CompletedTask;
            // A refusal, answered by the not-found page, which does not say why.
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });
        // The account is read again at each request, so that a new password or number ends its
        // other sessions at once, and a new role applies at once.
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
        services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);

        // Every address needs a signed-in user unless it says otherwise.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        // The keys that protect the sign-in cookie stay with the data, so a new container keeps
        // users signed in.
        services.AddDataProtection().SetApplicationName("BuildingApp");
        services.AddOptions<KeyManagementOptions>().Configure<DataFolder, ILoggerFactory>(
            (options, folder, loggers) => options.XmlRepository =
                new FileSystemXmlRepository(new DirectoryInfo(folder.Keys), loggers));

        return services;
    }
}
