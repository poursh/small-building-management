namespace BuildingApp.Persistence;

/// <summary>
/// The wrong passwords given for one phone number, whether or not it has an account. Times are UTC.
/// </summary>
public class SignInFailure
{
    public required string Phone { get; set; }

    /// <summary>Wrong passwords since the last success or lock.</summary>
    public int Count { get; set; }

    public DateTime? LockedUntil { get; set; }

    public DateTime LastFailure { get; set; }
}
