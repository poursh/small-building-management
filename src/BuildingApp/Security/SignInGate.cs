namespace BuildingApp.Security;

/// <summary>
/// Shared by all sign-in attempts. Attempts are taken one at a time, so that wrong passwords sent
/// together are all counted. It also counts them for phone numbers that have no account, which
/// then lock like real ones: a lock does not tell which numbers exist.
/// </summary>
public class SignInGate(TimeProvider clock)
{
    private const int Capacity = 10_000;

    private readonly Dictionary<string, (int Failures, DateTimeOffset LockedUntil)> unknown = [];

    public SemaphoreSlim Turn { get; } = new(1, 1);

    /// <summary>Call only while holding <see cref="Turn"/>.</summary>
    public bool IsLocked(string phone) =>
        unknown.TryGetValue(phone, out var entry) && entry.LockedUntil >= clock.GetUtcNow();

    /// <summary>Counts a wrong password and says whether it locked the number. Call only while holding <see cref="Turn"/>.</summary>
    public bool Fail(string phone, int limit, TimeSpan lockTime)
    {
        if (unknown.Count >= Capacity && !unknown.ContainsKey(phone))
        {
            unknown.Clear();
        }

        var failures = unknown.GetValueOrDefault(phone).Failures + 1;
        var locks = failures >= limit;
        unknown[phone] = locks ? (0, clock.GetUtcNow() + lockTime) : (failures, default);
        return locks;
    }
}
