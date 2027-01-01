namespace BuildingApp.Security;

/// <summary>The headers of a file that only the person who asked for it may keep.</summary>
public static class PrivateDownload
{
    private static readonly object Key = new();

    /// <summary>
    /// Before the authentication: the sign-in cookie is renewed at each request and then sets its own caching
    /// headers as the answer starts. What is registered first is done last.
    /// </summary>
    public static IApplicationBuilder UsePrivateDownloads(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                // An error after all is answered by a page, which keeps its own headers.
                if (context.Items.ContainsKey(Key) && context.Response.StatusCode < StatusCodes.Status400BadRequest)
                {
                    var headers = context.Response.Headers;
                    headers.CacheControl = "private, no-store";
                    headers.Remove("Pragma");
                    headers.Remove("Expires");
                }

                return Task.CompletedTask;
            });
            return next(context);
        });

    /// <summary>Marks the answer as such a file.</summary>
    public static void AsPrivateDownload(this HttpResponse response)
    {
        response.HttpContext.Items[Key] = true;
        response.Headers.XContentTypeOptions = "nosniff";
    }
}
