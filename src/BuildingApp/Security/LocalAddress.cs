using System.Text;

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

    /// <summary>
    /// The address as a response header may carry it: spaces and characters outside ASCII
    /// percent-encoded, the rest left as it is.
    /// </summary>
    public static string Encode(string address)
    {
        var encoded = new StringBuilder();
        Span<byte> bytes = stackalloc byte[4];
        foreach (var rune in address.EnumerateRunes())
        {
            if (rune.Value is > ' ' and <= '~')
            {
                encoded.Append((char)rune.Value);
                continue;
            }

            foreach (var value in bytes[..rune.EncodeToUtf8(bytes)])
            {
                encoded.Append('%').Append(value.ToString("X2"));
            }
        }

        return encoded.ToString();
    }
}
