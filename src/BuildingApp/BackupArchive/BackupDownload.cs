using BuildingApp.Security;
using Microsoft.AspNetCore.Authorization;

namespace BuildingApp.BackupArchive;

/// <summary>The page that makes a backup, and the one address the file is downloaded from.</summary>
public static class BackupDownload
{
    public const string Page = "/manager/settings/backup";

    public static string Address(string id) => $"{Page}/{Uri.EscapeDataString(id)}";

    public static string ReadyAddress(string id) => $"{Page}?file={Uri.EscapeDataString(id)}";

    public static void MapBackupDownload(this IEndpointRouteBuilder app) =>
        app.MapGet($"{Page}/{{id}}", (string id, BackupStore backups, HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "private, no-store";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            if (backups.Find(id) is not { } backup)
            {
                // The page says that the file is no longer on the server.
                return Results.Redirect(ReadyAddress(id));
            }

            // Shared for deletion, so that a new backup can take its place while this one is sent.
            var content = new FileStream(backup.Path, FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete);
            return Results.File(content, "application/zip", backup.FileName);
        }).RequireAuthorization(new AuthorizeAttribute { Roles = RoleNames.Manager });
}
