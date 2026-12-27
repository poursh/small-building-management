namespace BuildingApp.Security;

/// <summary>The bounds that keep a flood of sign-ins from growing without end.</summary>
public class SignInLimits
{
    /// <summary>How many phone numbers wrong passwords are remembered for.</summary>
    public int TrackedNumbers { get; set; } = 10_000;

    /// <summary>How many sign-ins may be in the line at once, the one being checked included.</summary>
    public int InLine { get; set; } = 20;
}
