using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Residents;

/// <summary>A person as the manager's screens show one.</summary>
public sealed record Resident(string Id, string Name, string Phone);

/// <summary>Who holds the accounts of a unit now.</summary>
/// <param name="Owner">The holder of the project account; null before an owner is set.</param>
/// <param name="Tenant">The holder of the monthly account, when that is not the owner.</param>
public sealed record UnitResidents(Resident? Owner, Resident? Tenant)
{
    public static readonly UnitResidents None = new(null, null);

    /// <summary>The owner or tenant with this id.</summary>
    public Resident? Find(string id) => Owner?.Id == id ? Owner : Tenant?.Id == id ? Tenant : null;
}

/// <summary>Someone who held an account of a unit and holds none of it now.</summary>
public sealed record FormerHolder(
    string Person, string Name, bool Owner, DateOnly Until, IReadOnlyList<AccountKind> Accounts);

/// <summary>A unit a person holds an account of, and as what.</summary>
public sealed record HeldUnit(int Id, string Number, bool Owner);

public static class ResidentQueries
{
    /// <summary>The current owner and tenant of every unit that has one, or of one unit.</summary>
    public static Dictionary<int, UnitResidents> CurrentResidents(this AppDbContext database, int? unit = null)
    {
        var holdings = (
            from holding in database.Holdings
            where holding.Until == null && (unit == null || holding.UnitId == unit)
            join person in database.People on holding.PersonId equals person.Id
            join account in database.Users on person.Id equals account.Id
            select new { holding.UnitId, holding.Kind, person.Id, person.Name, Phone = account.UserName! })
            .ToList();

        return holdings.GroupBy(holding => holding.UnitId).ToDictionary(group => group.Key, group =>
        {
            Resident? Holder(AccountKind kind) => group.Where(holding => holding.Kind == kind)
                .Select(holding => new Resident(holding.Id, holding.Name, holding.Phone))
                .SingleOrDefault();

            var owner = Holder(AccountKind.Project);
            var monthly = Holder(AccountKind.Monthly);
            return new UnitResidents(owner, monthly?.Id == owner?.Id ? null : monthly);
        });
    }

    public static UnitResidents ResidentsOf(this AppDbContext database, int unit) =>
        database.CurrentResidents(unit).GetValueOrDefault(unit) ?? UnitResidents.None;

    /// <summary>
    /// The ownerships and tenancies of a unit that have ended, the latest first. A monthly holding
    /// that shares days with the same person's project holding is part of that ownership, not a
    /// tenancy.
    /// </summary>
    public static IReadOnlyList<FormerHolder> FormerHolders(this AppDbContext database, int unit)
    {
        var holdings = (
            from holding in database.Holdings
            where holding.UnitId == unit
            join person in database.People on holding.PersonId equals person.Id
            select new { holding.Kind, holding.From, holding.Until, person.Id, person.Name })
            .ToList();
        var owned = holdings.Where(holding => holding.Kind == AccountKind.Project).ToList();

        return
        [
            .. holdings.Where(holding => holding.Until != null
                    && (holding.Kind == AccountKind.Project || !owned.Any(ownership => ownership.Id == holding.Id
                        && holding.From < (ownership.Until ?? DateOnly.MaxValue) && ownership.From < holding.Until)))
                .Select(holding => new FormerHolder(
                    holding.Id, holding.Name, holding.Kind == AccountKind.Project, holding.Until!.Value,
                    // A former owner may have held the monthly account as well.
                    holding.Kind == AccountKind.Monthly ? [AccountKind.Monthly]
                        : holdings.Any(monthly => monthly.Kind == AccountKind.Monthly && monthly.Id == holding.Id
                            && monthly.From < holding.Until
                            && holding.From < (monthly.Until ?? DateOnly.MaxValue))
                            ? [AccountKind.Monthly, AccountKind.Project] : [AccountKind.Project]))
                .OrderByDescending(former => former.Until)
        ];
    }

    /// <summary>
    /// The last day a handover cannot be dated: a new period starts after the one it ends has
    /// begun, and on no day another period of the same account covers.
    /// </summary>
    /// <param name="changed">Monthly for a change of tenant, project for a change of owner.</param>
    /// <param name="ownerMovesIn">A change of tenant with no new tenant.</param>
    public static DateOnly LastTakenDay(
        this AppDbContext database, int unit, AccountKind changed, bool ownerMovesIn = false)
    {
        var holdings = database.Holdings.AsNoTracking().Where(holding => holding.UnitId == unit).ToList();
        var owner = holdings.Single(holding => holding.Kind == AccountKind.Project && holding.Until == null);
        var taken = holdings.Where(holding => holding.Kind == changed
            // A change of owner also moves, or passes by, the old owner's monthly account.
            || (changed == AccountKind.Project && holding.PersonId == owner.PersonId));
        var monthly = holdings.Single(holding => holding.Kind == AccountKind.Monthly && holding.Until == null);
        if (changed == AccountKind.Monthly && !ownerMovesIn && monthly.PersonId == owner.PersonId)
        {
            // A new tenant can take the owner's own period from its first day.
            return (monthly.From > owner.From ? monthly.From : owner.From).AddDays(-1);
        }

        var days = taken.Select(holding => holding.Until?.AddDays(-1) ?? holding.From);
        // The owner who takes back the monthly account must have been the owner on that day.
        return (ownerMovesIn ? days.Append(owner.From.AddDays(-1)) : days).Max();
    }

    /// <summary>
    /// Whether a person is a resident of a unit now, and was one on this day: they see what concerns
    /// that unit alone from the time they held one of its accounts.
    /// </summary>
    public static async Task<bool> IsResidentAsync(this AppDbContext database, string person, int unit, DateOnly day)
    {
        var held = await database.Holdings.AsNoTracking()
            .Where(holding => holding.UnitId == unit && holding.PersonId == person).ToListAsync();
        return held.Any(holding => holding.Until == null)
            && held.Any(holding => holding.From <= day && (holding.Until == null || day < holding.Until));
    }

    /// <summary>The units a person holds an account of now, in unit order.</summary>
    public static IReadOnlyList<HeldUnit> HeldUnits(this AppDbContext database, string person)
    {
        var holdings = (
            from holding in database.Holdings
            where holding.PersonId == person && holding.Until == null
            join unit in database.Units on holding.UnitId equals unit.Id
            select new { unit.Id, unit.Number, holding.Kind })
            .ToList();
        var units = holdings.GroupBy(holding => new { holding.Id, holding.Number })
            .Select(group => new HeldUnit(
                group.Key.Id, group.Key.Number, group.Any(holding => holding.Kind == AccountKind.Project)));

        return UnitNumber.InOrder(units, unit => unit.Number, unit => unit.Id);
    }
}
