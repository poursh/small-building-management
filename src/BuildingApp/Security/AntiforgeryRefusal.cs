using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Diagnostics;

namespace BuildingApp.Security;

public static class AntiforgeryRefusal
{
    /// <summary>
    /// A form sent without a valid token, such as one left open too long, is answered by the
    /// Persian status page. Without this the framework writes a line of English.
    /// </summary>
    public static IApplicationBuilder UsePersianAntiforgeryRefusal(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            if (context.Features.Get<IAntiforgeryValidationFeature>() is not { IsValid: false })
            {
                return next(context);
            }

            if (context.Features.Get<IStatusCodeReExecuteFeature>() is null)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return Task.CompletedTask;
            }

            // Now drawing the status page: it is only shown, the refused form is not read.
            context.Features.Set<IAntiforgeryValidationFeature>(null);
            context.Request.Method = HttpMethods.Get;
            return next(context);
        });
}
