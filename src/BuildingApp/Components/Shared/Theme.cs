namespace BuildingApp.Components.Shared;

/// <summary>
/// The colours a visitor chose for this browser, kept in a cookie. Null is no choice: the colours
/// follow the device.
/// </summary>
public static class Theme
{
    public const string Light = "light";
    public const string Dark = "dark";

    private const string Cookie = "theme";

    // The longest browsers keep a cookie.
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(400);

    public static string? Chosen(HttpRequest request) => Known(request.Cookies[Cookie]);

    /// <summary>Remembers a choice; anything but light or dark forgets the one before.</summary>
    public static void Choose(HttpContext context, string? asked)
    {
        var options = new CookieOptions
        {
            Path = context.Request.PathBase.HasValue ? context.Request.PathBase.Value : "/",
            SameSite = SameSiteMode.Lax,
            HttpOnly = true,
            Secure = context.Request.IsHttps,
        };
        if (Known(asked) is not { } choice)
        {
            context.Response.Cookies.Delete(Cookie, options);
            return;
        }

        options.MaxAge = Lifetime;
        context.Response.Cookies.Append(Cookie, choice, options);
    }

    private static string? Known(string? value) => value is Light or Dark ? value : null;
}
