namespace BuildingApp.Security;

public static class LocalAddress
{
    /// <summary>
    /// Whether an address stays inside the application. Browsers read a backslash as a slash and
    /// drop tabs and line breaks, so those are refused.
    /// </summary>
    public static bool IsLocal(string? address) =>
        address is ['/', ..] and not ['/', '/', ..]
        && !address.Contains('\\')
        && !address.Any(char.IsControl);
}
