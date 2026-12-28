using System.Security.Cryptography;
using BuildingApp.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace BuildingApp.Components.Shared;

/// <summary>What a change of holder carries from its form to its confirmation and back.</summary>
public class Confirmations(AppDbContext database, IDataProtectionProvider protection, IMemoryCache done)
{
    private IDataProtector Protector => protection.CreateProtector("BuildingApp.Handover.Password");

    /// <summary>
    /// The holdings of a unit as one text. A confirmation made for other holdings than these is
    /// stale, and changes nothing.
    /// </summary>
    public string Stamp(int unit) => string.Join(';', database.Holdings.AsNoTracking()
        .Where(holding => holding.UnitId == unit)
        .OrderBy(holding => holding.Id)
        .AsEnumerable()
        .Select(holding => $"{holding.Id}:{holding.PersonId}:{holding.From:O}:{holding.Until:O}"));

    /// <summary>Remembers a confirmation that was saved, to tell it apart when it is sent again.</summary>
    public void Saved(string? confirmation) => done.Set(Key(confirmation), true, TimeSpan.FromHours(1));

    public bool WasSaved(string? confirmation) => done.TryGetValue(Key(confirmation), out _);

    private static (string, string?) Key(string? confirmation) => (nameof(Confirmations), confirmation);

    // The password waits on the confirmation page, which must not show it.
    public string Protect(string password) => Protector.Protect(password);

    public string Unprotect(string? sent)
    {
        try
        {
            return string.IsNullOrEmpty(sent) ? "" : Protector.Unprotect(sent);
        }
        catch (CryptographicException)
        {
            return "";
        }
    }
}
