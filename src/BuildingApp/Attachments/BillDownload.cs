using System.Security.Claims;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using BuildingApp.Security;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Attachments;

/// <summary>The one address a bill file is served at, which checks every request.</summary>
public static class BillDownload
{
    public static string Address(int expense) => $"/expenses/{expense}/bill";

    // Signed in by the fallback policy; who sees what is decided here.
    public static void MapBillDownload(this IEndpointRouteBuilder app) =>
        app.MapGet("/expenses/{id:int}/bill", async (
            int id, ClaimsPrincipal user, AppDbContext database, BillFiles bills, HttpContext context) =>
        {
            var expense = await database.Expenses.AsNoTracking().Include(e => e.Shares)
                .SingleOrDefaultAsync(e => e.Id == id);
            // Every refusal is the same not found, which does not say whether there is a file.
            if (expense?.Bill is null || !await MaySeeAsync(database, user, expense) || !bills.Exists(expense.Bill))
            {
                return Results.NotFound();
            }

            var headers = context.Response.Headers;
            headers.CacheControl = "private, no-store";
            headers.XContentTypeOptions = "nosniff";
            // Should a browser ever open the file as a page, nothing in it runs.
            headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
            // Sent as an attachment, which a picture on a page still shows.
            return TypedResults.PhysicalFile(bills.PathOf(expense.Bill), BillFiles.ContentTypeOf(expense.Bill),
                $"bill-{id}{Path.GetExtension(expense.Bill)}");
        });

    private static async Task<bool> MaySeeAsync(AppDbContext database, ClaimsPrincipal user, ExpenseEntry expense)
    {
        if (user.IsInRole(RoleNames.Manager))
        {
            return true;
        }

        if (!user.IsInRole(RoleNames.Resident) || expense.CancelledOn is not null)
        {
            return false;
        }

        return expense.Shares is not [{ Weight: null } only]
            || await database.IsResidentAsync(
                user.FindFirstValue(ClaimTypes.NameIdentifier)!, only.UnitId, expense.Date);
    }
}
