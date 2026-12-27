using BuildingApp.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BuildingApp.Security;

/// <summary>
/// Counts wrong passwords and locks. A number with an account and a number without one are
/// treated alike in every way, including when there is no room left, so that no answer tells
/// which numbers exist. Used while holding the turn of <see cref="SignInQueue"/>.
/// </summary>
public class SignInFailures(
    AppDbContext database,
    TimeProvider clock,
    IOptions<IdentityOptions> identity,
    IOptions<SignInLimits> limits)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>Why a password for this number may not be checked now, or null when it may.</summary>
    public async Task<SignInOutcome?> RefusalAsync(string phone)
    {
        if (await database.SignInFailures.FindAsync(phone) is { } entry)
        {
            return entry.LockedUntil >= Now ? SignInOutcome.Locked : null;
        }

        // With no room to count a wrong password, no password is checked: even a right one
        // would otherwise be open to guessing without limit.
        var now = Now;
        var full = await database.SignInFailures.CountAsync() >= limits.Value.TrackedNumbers
            && !await database.SignInFailures.AnyAsync(other => other.LockedUntil == null || other.LockedUntil < now);
        return full ? SignInOutcome.Busy : null;
    }

    /// <summary>Counts a wrong password and says whether it locked the number.</summary>
    public async Task<SignInOutcome> RecordAsync(string phone)
    {
        var entry = await database.SignInFailures.FindAsync(phone);
        if (entry is null)
        {
            await MakeRoomAsync();
            entry = database.SignInFailures.Add(new SignInFailure { Phone = phone }).Entity;
        }

        var lockout = identity.Value.Lockout;
        var locks = ++entry.Count >= lockout.MaxFailedAccessAttempts;
        entry.LockedUntil = locks ? Now + lockout.DefaultLockoutTimeSpan : null;
        entry.Count = locks ? 0 : entry.Count;
        entry.LastFailure = Now;
        await database.SaveChangesAsync();
        return locks ? SignInOutcome.Locked : SignInOutcome.Wrong;
    }

    /// <summary>Forgets the wrong passwords of a number and removes its lock.</summary>
    public Task ClearAsync(string phone) =>
        database.SignInFailures.Where(entry => entry.Phone == phone).ExecuteDeleteAsync();

    /// <summary>Removes expired locks first, then the oldest counts. A lock still running stays.</summary>
    private async Task MakeRoomAsync()
    {
        var excess = await database.SignInFailures.CountAsync() - limits.Value.TrackedNumbers + 1;
        if (excess <= 0)
        {
            return;
        }

        var now = Now;
        database.SignInFailures.RemoveRange(await database.SignInFailures
            .Where(entry => entry.LockedUntil == null || entry.LockedUntil < now)
            .OrderBy(entry => entry.LockedUntil == null)
            .ThenBy(entry => entry.LastFailure)
            .Take(excess)
            .ToListAsync());
    }
}
