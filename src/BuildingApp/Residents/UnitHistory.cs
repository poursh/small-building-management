using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Residents;

/// <summary>The last change of the tenant or of the owner of a unit, which can be corrected or undone.</summary>
/// <param name="Holding">The period the change began, or for a departure the one it ended.</param>
/// <param name="Previous">The period before, of the same account; null for a departure.</param>
/// <param name="Date">The handover date as recorded.</param>
/// <param name="Earliest">The first day the date can be moved to.</param>
public sealed record LastChange(Holding Holding, Holding? Previous, bool Departure, DateOnly Date, DateOnly Earliest);

/// <summary>Every holding of one unit, which has an owner.</summary>
public sealed class UnitHistory(IReadOnlyList<Holding> holdings)
{
    public IEnumerable<Holding> Monthly => holdings.Where(holding => holding.Kind == AccountKind.Monthly);

    public IEnumerable<Holding> Project => holdings.Where(holding => holding.Kind == AccountKind.Project);

    public Holding Current(AccountKind kind) =>
        holdings.Single(holding => holding.Kind == kind && holding.Until == null);

    public string Owner => Current(AccountKind.Project).PersonId;

    /// <summary>Who had the account on a day; null before the unit has an owner.</summary>
    public string? HolderOn(AccountKind kind, DateOnly day) => holdings.SingleOrDefault(holding =>
        holding.Kind == kind && holding.From <= day && (holding.Until == null || day < holding.Until))?.PersonId;

    /// <summary>The days on which the holder of an account can differ from the day before.</summary>
    public IEnumerable<DateOnly> FirstDaysOfPeriods => holdings.SelectMany(holding =>
        holding.Until is { } until ? new[] { holding.From, until } : [holding.From]);

    public bool HasSameHoldersOn(DateOnly day, UnitHistory other) => Enum.GetValues<AccountKind>()
        .All(kind => HolderOn(kind, day) == other.HolderOn(kind, day));

    public bool Owned(string person, DateOnly day) => Project.Any(owned =>
        owned.PersonId == person && owned.From <= day && (owned.Until == null || day < owned.Until));

    /// <summary>
    /// Whether the holder of a period is named as the owner for a day, which need not be in it:
    /// they own the unit on that day, or did on the nearest day of the period. So a tenant who buys
    /// the unit is the owner from then on, and an owner who has sold stays a former owner.
    /// </summary>
    public bool HeldAsOwner(Holding holding, DateOnly day)
    {
        var nearest = day < holding.From ? holding.From
            : holding.Until is { } until && day >= until ? until.AddDays(-1)
            : day;

        return Owned(holding.PersonId, day) || Owned(holding.PersonId, nearest);
    }

    /// <summary>Whether a monthly period began as the owner's own, not as a tenancy.</summary>
    public bool BeganAsOwners(Holding monthly) => Owned(monthly.PersonId, monthly.From);

    /// <summary>Whether a monthly period ended, or goes on, as the owner's own.</summary>
    public bool EndedAsOwners(Holding monthly) => monthly.Until is { } until
        ? Owned(monthly.PersonId, until.AddDays(-1))
        : monthly.PersonId == Owner;

    /// <summary>
    /// Whether the period before runs on into the one after it: a tenancy that was handed straight
    /// to the next tenant. One that ended with a departure stays ended, whatever happens later.
    /// </summary>
    public bool HandedOn(Holding previous) => !previous.TenantLeft && !EndedAsOwners(previous);

    /// <summary>A tenant who came, or one who left with nothing recorded since; null if neither.</summary>
    public LastChange? LastTenantChange()
    {
        var monthly = Current(AccountKind.Monthly);
        if (monthly.PersonId != Owner)
        {
            var previous = Before(monthly);
            // The owner's own period can be replaced from its first day; a tenancy is never emptied,
            // and nobody comes before the day the last tenant left.
            var earliest = previous is null ? Holding.BooksStart
                : previous.TenantLeft ? previous.Until!.Value
                : BeganAsOwners(previous) ? previous.From
                : previous.From.AddDays(1);
            return new(monthly, previous, false, monthly.From, earliest);
        }

        // A period that began or ended as a tenancy; a former owner may have stayed on as tenant.
        var tenancy = Monthly.Where(holding => !BeganAsOwners(holding) || !EndedAsOwners(holding))
            .MaxBy(holding => holding.From);
        return tenancy?.Until is { } left && !EndedAsOwners(tenancy)
            ? new(tenancy, null, true, left, tenancy.From.AddDays(1))
            : null;
    }

    /// <summary>
    /// Who had the account before the last change. Correcting to them would mean the change never
    /// happened, which is an undo. A period of the owner's own does not count for the tenant.
    /// </summary>
    public string? PreviousHolder(LastChange change) => change.Previous is { } previous
        && (previous.Kind == AccountKind.Project || HandedOn(previous))
            ? previous.PersonId
            : null;

    /// <summary>The current ownership; without a previous one, the first owner's.</summary>
    public LastChange LastOwnerChange()
    {
        var project = Current(AccountKind.Project);
        var previous = Before(project);
        return new(project, previous, false, project.From, previous?.From.AddDays(1) ?? project.From);
    }

    private Holding? Before(Holding holding) =>
        holdings.SingleOrDefault(other => other.Kind == holding.Kind && other.Until == holding.From);
}

public static class UnitHistoryQueries
{
    /// <summary>The holdings of a unit as they are now, for reading only.</summary>
    public static UnitHistory HistoryOf(this AppDbContext database, int unit) =>
        new(database.Holdings.AsNoTracking().Where(holding => holding.UnitId == unit).ToList());
}
