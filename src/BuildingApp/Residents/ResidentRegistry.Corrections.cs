using BuildingApp.Domain;
using BuildingApp.Persistence;

namespace BuildingApp.Residents;

/// <summary>
/// Corrects a wrong entry: the last change of the tenant or of the owner. A holding that stays
/// keeps its identity, so that what is attached to it stays too. Call these in a transaction.
/// </summary>
/// <remarks>
/// When payments, opening balances and shares attach to holdings: a date correction moves the
/// stored shares dated between the old and new date to the other holding, an undo moves the shares
/// of a removed holding to the reopened one, and a holding with a payment or an opening balance
/// is never removed.
/// </remarks>
public partial class ResidentRegistry
{
    /// <param name="person">The right tenant; null when the recorded one is right.</param>
    public async Task CorrectTenantAsync(Unit unit, string? person, DateOnly date)
    {
        var history = Tracked(unit.Id);
        var change = history.LastTenantChange() ?? throw new InvalidOperationException("No tenant change to correct.");
        Allow(date, change.Earliest.AddDays(-1), unchanged: false);
        // A period with an opening balance keeps starting when the records begin. Removing one is
        // refused by the database.
        if (!change.Departure && date > change.Date && database.HasOpeningBalance(change.Holding))
        {
            throw new InvalidOperationException("A period with an opening balance cannot start later.");
        }

        if (person is not null)
        {
            if (change.Departure || person == history.Owner || person == history.PreviousHolder(change))
            {
                throw new InvalidOperationException("This person cannot be the tenant.");
            }

            change.Holding.PersonId = person;
        }

        if (date == change.Date)
        {
            await database.SaveChangesAsync();
            return;
        }

        if (change.Departure)
        {
            change.Holding.Until = date;
            if (date > change.Date)
            {
                Trim([.. history.Monthly.Where(history.BeganAsOwners)], change.Date, date);
            }

            await database.SaveChangesAsync();
            if (date < change.Date)
            {
                await GiveToOwnersAsync(unit.Id, date, change.Date);
            }
        }
        else if (change.Previous is { } previous && history.HandedOn(previous))
        {
            previous.Until = date;
            change.Holding.From = date;
            await database.SaveChangesAsync();
        }
        else
        {
            change.Holding.From = date;
            if (date < change.Date && change.Previous is { } before)
            {
                Trim([before], date, change.Date);
            }

            await database.SaveChangesAsync();
            if (date > change.Date)
            {
                await GiveToOwnersAsync(unit.Id, change.Date, date);
            }
        }
    }

    /// <summary>Removes the last change of tenant, as if it had never happened.</summary>
    public async Task UndoTenantAsync(Unit unit)
    {
        var history = Tracked(unit.Id);
        var change = history.LastTenantChange() ?? throw new InvalidOperationException("No tenant change to undo.");
        if (change.Departure)
        {
            Trim([.. history.Monthly.Where(history.BeganAsOwners)], change.Date, null);
            await database.SaveChangesAsync();
            change.Holding.Until = null;
            change.Holding.TenantLeft = false;
            unit.IsEmpty = false;
            await database.SaveChangesAsync();
            return;
        }

        var previous = change.Previous;
        var tenant = previous is not null && history.HandedOn(previous);
        database.Holdings.Remove(change.Holding);
        await database.SaveChangesAsync();
        if (tenant)
        {
            previous!.Until = null;
            await database.SaveChangesAsync();
        }
        else
        {
            await GiveToOwnersAsync(unit.Id, change.Date, null);
        }
    }

    /// <param name="person">The right owner; null when the recorded one is right.</param>
    public async Task CorrectOwnerAsync(Unit unit, string? person, DateOnly date)
    {
        var history = Tracked(unit.Id);
        var change = history.LastOwnerChange();
        Allow(date, change.Earliest.AddDays(-1), unchanged: change.Previous is null && date != change.Date);
        var project = change.Holding;
        if (person is not null)
        {
            var monthly = history.Current(AccountKind.Monthly).PersonId;
            if ((monthly != project.PersonId && monthly == person) || person == history.PreviousHolder(change))
            {
                throw new InvalidOperationException("This person cannot be the owner.");
            }

            // The owner's own monthly periods since the change go with the ownership.
            foreach (var own in history.Monthly.Where(
                holding => holding.PersonId == project.PersonId && holding.From >= change.Date).ToList())
            {
                own.PersonId = person;
            }

            project.PersonId = person;
            await database.SaveChangesAsync();
        }

        if (date == change.Date)
        {
            return;
        }

        var previous = change.Previous!;
        // The days between the two dates pass from one owner to the other.
        var (loser, from, until) = date > change.Date
            ? (project.PersonId, change.Date, date)
            : (previous.PersonId, date, change.Date);
        // Only periods wholly on the loser's side of the old date. One that runs across it is a
        // tenancy: they rented those days, and it is left whole.
        var lost = history.Monthly
            .Where(holding => holding.PersonId == loser
                && (date > change.Date ? holding.From >= change.Date : End(holding.Until) <= change.Date))
            .ToList();
        project.From = date;
        previous.Until = date;
        Trim(lost, from, until);
        await database.SaveChangesAsync();
        await GiveToOwnersAsync(unit.Id, from, until);
    }

    /// <summary>Removes the last change of owner, as if it had never happened.</summary>
    public async Task UndoOwnerAsync(Unit unit)
    {
        var history = Tracked(unit.Id);
        var change = history.LastOwnerChange();
        var previous = change.Previous ?? throw new InvalidOperationException("The first owner cannot be undone.");
        Trim([.. history.Monthly.Where(
            holding => holding.PersonId == change.Holding.PersonId && holding.From >= change.Date)], change.Date, null);
        database.Holdings.Remove(change.Holding);
        await database.SaveChangesAsync();
        previous.Until = null;
        await database.SaveChangesAsync();
        await GiveToOwnersAsync(unit.Id, change.Date, null);
    }

    private UnitHistory Tracked(int unit) =>
        new(database.Holdings.Where(holding => holding.UnitId == unit).ToList());

    // Takes the days from "from" up to "until" out of these periods.
    private void Trim(IReadOnlyList<Holding> periods, DateOnly from, DateOnly? until)
    {
        foreach (var period in periods.Where(period =>
            period.From < End(until) && from < End(period.Until)))
        {
            if (period.From < from)
            {
                period.Until = from;
            }
            else if (End(period.Until) <= End(until))
            {
                database.Holdings.Remove(period);
            }
            else
            {
                period.From = until!.Value;
            }
        }
    }

    // Gives every day without a monthly holder, between the two dates, to whoever owned the unit.
    private async Task GiveToOwnersAsync(int unit, DateOnly from, DateOnly? until)
    {
        foreach (var owned in Tracked(unit).Project.OrderBy(holding => holding.From).ToList())
        {
            var day = owned.From > from ? owned.From : from;
            var end = End(owned.Until) < End(until) ? End(owned.Until) : End(until);
            var taken = Tracked(unit).Monthly
                .Where(holding => holding.From < end && day < End(holding.Until))
                .OrderBy(holding => holding.From)
                .Select(holding => (holding.From, Until: End(holding.Until)))
                .ToList();
            foreach (var (start, stop) in taken.Append((From: end, Until: end)))
            {
                if (day < start)
                {
                    await GiveAsync(unit, owned.PersonId, day, start == DateOnly.MaxValue ? null : start);
                }

                day = stop > day ? stop : day;
            }
        }
    }

    // Lengthens the owner's period next to these days, or adds one.
    private async Task GiveAsync(int unit, string person, DateOnly from, DateOnly? until)
    {
        var history = Tracked(unit);
        var before = history.Monthly.SingleOrDefault(holding => holding.PersonId == person
            && holding.Until == from && !holding.TenantLeft && history.EndedAsOwners(holding));
        // A former owner who stayed on as tenant keeps that period apart.
        var after = history.Monthly.SingleOrDefault(holding => holding.PersonId == person && holding.From == until
            && history.BeganAsOwners(holding) && history.EndedAsOwners(holding));
        if (before is not null && after is not null)
        {
            var (end, left) = (after.Until, after.TenantLeft);
            database.Holdings.Remove(after);
            await database.SaveChangesAsync();
            before.Until = end;
            before.TenantLeft = left;
        }
        else if (before is not null)
        {
            before.Until = until;
        }
        else if (after is not null)
        {
            after.From = from;
        }
        else
        {
            database.Holdings.Add(new Holding
            {
                UnitId = unit, Kind = AccountKind.Monthly, PersonId = person, From = from, Until = until,
            });
        }

        await database.SaveChangesAsync();
    }

    private static DateOnly End(DateOnly? until) => until ?? DateOnly.MaxValue;
}
