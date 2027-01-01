using System.Security.Claims;
using BuildingApp.Components.Shared;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using BuildingApp.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Excel;

/// <summary>The monthly report of a resident as an Excel file, made anew for each request.</summary>
public static class ReportDownload
{
    public const string Address = "/report/file";

    public static void MapReportDownload(this IEndpointRouteBuilder app) =>
        app.MapGet(Address, (string? month, string? unit, ClaimsPrincipal user, AppDbContext database,
            Currency currency, TimeProvider clock, HttpContext context) =>
        {
            var person = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            Sheet? sheet = null;
            var name = "";
            // Together, so that a month reopened in between is refused or still has all of its figures.
            database.ReadTogether(() =>
            {
                var shown = ResidentText.Chosen(database.ResidentUnits(person), unit);
                var of = database.ClosedMonths().Closed.FirstOrDefault(closed => ExpenseText.MonthValue(closed) == month);
                if (shown is null || of is null)
                {
                    return;
                }

                sheet = new ReportSheet(shown.Unit, database.ReportOf(person, shown, of), database.ReadyOf(of),
                    database.ExpenseCategories.AsNoTracking().ToDictionary(category => category.Id, category => category.Name),
                    database.FundBalance(), currency, JalaliDate.Today(clock)).Make();
                name = $"report-{month}-unit-{InFileName(shown.Unit.Number)}.xlsx";
            });
            // Every refusal is the same not found, which does not say why.
            if (sheet is null)
            {
                return Results.NotFound();
            }

            context.Response.Headers.CacheControl = "private, no-store";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(XlsxWriter.Write(sheet), XlsxWriter.ContentType, name);
        }).RequireAuthorization(new AuthorizeAttribute { Roles = RoleNames.Resident });

    private static string InFileName(string number) =>
        string.Concat(number.Select(letter => char.IsLetterOrDigit(letter) ? letter : '-'));
}
