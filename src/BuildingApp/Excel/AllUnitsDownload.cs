using BuildingApp.Components.Shared;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using BuildingApp.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Excel;

/// <summary>
/// The table of all units of a closed month as an Excel file, for the manager only and made anew for each request.
/// What it reads is private to this class, so that nothing for residents can reach it.
/// </summary>
public static class AllUnitsDownload
{
    public static void MapAllUnitsDownload(this IEndpointRouteBuilder app) =>
        app.MapGet(MonthText.FilePattern, (string month, AppDbContext database, Currency currency, TimeProvider clock,
            HttpContext context) =>
        {
            Sheet? sheet = null;
            // Together, so that a month reopened in between is refused or still has all of its figures.
            database.ReadTogether(() =>
            {
                if (database.ClosedMonths().Closed.FirstOrDefault(closed => ExpenseText.MonthValue(closed) == month) is { } of)
                {
                    sheet = new AllUnitsSheet(Read(database, of), database.ReadyOf(of),
                        database.ExpenseCategories.AsNoTracking().ToDictionary(category => category.Id, category => category.Name),
                        database.FundBalance(), currency, JalaliDate.Today(clock)).Make();
                }
            });
            if (sheet is null)
            {
                return Results.NotFound();
            }

            context.Response.AsPrivateDownload();
            return Results.File(XlsxWriter.Write(sheet), XlsxWriter.ContentType, $"building-report-{month}.xlsx");
        }).RequireAuthorization(new AuthorizeAttribute { Roles = RoleNames.Manager });

    private static AllUnitsReport Read(AppDbContext database, JalaliMonth month)
    {
        var (first, last) = (month.FirstDay.ToDateOnly(), month.LastDay.ToDateOnly());
        var units = UnitNumber.InOrder(database.Units.AsNoTracking().ToList(), unit => unit.Number, unit => unit.Id);
        var names = units.ToDictionary(unit => unit.Id, unit => UnitText.NameInFile(unit.Number));
        var expenses = database.Expenses.AsNoTracking().Include(expense => expense.Shares)
            .Where(expense => expense.CancelledOn == null && expense.Date >= first && expense.Date <= last)
            .OrderBy(expense => expense.Date).ThenBy(expense => expense.Id).ToList();

        return new(units.SelectMany(unit => AccountsOf(unit)).ToLookup(row => row.Kind, row => row.Row),
            [.. expenses.Select(expense => new ExpenseRow(expense,
                expense.Shares is [{ Weight: null } only] ? names[only.UnitId] : null))]);

        IEnumerable<(AccountKind Kind, AccountRow Row)> AccountsOf(Unit unit)
        {
            var ledger = new UnitLedger(database, unit.Id);
            foreach (var at in ledger.BalancesAt(last))
            {
                var start = ledger.Balance(at.Person, at.Kind, first.AddDays(-1));
                var entries = ledger.StatementOf(at.Person, at.Kind).Entries
                    .Where(entry => (entry.Expense?.Date ?? entry.Payment!.Date) is var date && date >= first && date <= last)
                    .ToList();
                var holds = ledger.HolderOn(at.Kind, last) == at.Person;
                if (holds || start != 0 || at.Balance != 0 || entries.Count > 0)
                {
                    yield return (at.Kind, new(unit.Number, AllUnitsSheet.RoleOf(at.Owner, at.LastDay, holds), start,
                        [.. entries.Where(entry => entry.Expense is not null)],
                        entries.Where(entry => entry.Payment is not null).Sum(entry => entry.Amount), at.Balance));
                }
            }
        }
    }
}
