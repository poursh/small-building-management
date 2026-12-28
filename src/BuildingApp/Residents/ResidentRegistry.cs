using System.Security.Claims;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BuildingApp.Residents;

/// <summary>What is wrong with each typed field about a person.</summary>
public sealed record PersonErrors(string? Name = null, string? Phone = null, string? Password = null)
{
    public bool Any => Name is not null || Phone is not null || Password is not null;
}

/// <summary>A typed owner or tenant, checked.</summary>
/// <param name="Account">The account the number already has, which is then used.</param>
public sealed record Candidate(
    string Name, string Phone, string Password, IdentityUser? Account, PersonErrors Errors);

/// <summary>
/// The accounts of owners and tenants and the accounts of units they hold. A phone number has at
/// most one account, whatever the person holds.
/// </summary>
public class ResidentRegistry(
    AppDbContext database,
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIns,
    SignInFailures failures,
    IOptions<IdentityOptions> identity)
{
    private const string NameMissing = "نام را وارد کنید.";
    private const string PhoneWrong = "شماره موبایل ۱۱ رقم است.";
    private const string PasswordShort = "دست‌کم ۸ نویسه لازم است.";

    /// <summary>
    /// Checks a typed owner or tenant. Call it, and <see cref="SaveAsync"/>, in one transaction,
    /// so that nothing changes in between.
    /// </summary>
    public async Task<Candidate> CheckAsync(string? typedName, string? typedPhone, string? typedPassword)
    {
        var name = PersonName.Normalize(typedName);
        var phone = PhoneNumber.Read(typedPhone);
        var password = typedPassword ?? "";
        var account = phone is null ? null : await users.FindByNameAsync(phone);
        var stored = account is null ? null : (await database.People.FindAsync(account.Id))?.Name;

        var errors = new PersonErrors(
            name.Length == 0 ? NameMissing
                : stored is not null && stored != name
                    ? $"این شماره به نام «{stored}» ثبت شده است. همان نام را بنویسید."
                    : null,
            phone is null ? PhoneWrong : null,
            account is not null
                ? password.Length > 0 ? "این شماره حساب دارد. رمز اولیه را خالی بگذارید." : null
                : string.IsNullOrWhiteSpace(password) ? "رمز اولیه را وارد کنید."
                : TooShort(password) ? PasswordShort
                : null);

        return new Candidate(name, phone ?? "", password, account, errors);
    }

    /// <summary>
    /// Creates the account if the number has none, records the name and makes the account a
    /// resident. Answers the id of the person.
    /// </summary>
    public async Task<string> SaveAsync(Candidate candidate)
    {
        if (candidate.Errors.Any)
        {
            throw new InvalidOperationException("A person with errors cannot be saved.");
        }

        var account = candidate.Account;
        if (account is null)
        {
            account = new IdentityUser { UserName = candidate.Phone, PhoneNumber = candidate.Phone };
            Succeeded(await users.CreateAsync(account, candidate.Password));
            // Guesses made before the number had an account do not lock the new one.
            await failures.ClearAsync(candidate.Phone);
        }

        if (await database.People.FindAsync(account.Id) is null)
        {
            database.People.Add(new Person { Id = account.Id, Name = candidate.Name });
            await database.SaveChangesAsync();
        }

        if (!await users.IsInRoleAsync(account, RoleNames.Resident))
        {
            Succeeded(await users.AddToRoleAsync(account, RoleNames.Resident));
        }

        return account.Id;
    }

    /// <summary>Gives both accounts of a unit to its owner, from the start of the records.</summary>
    public async Task SetOwnerAsync(int unit, string person)
    {
        database.Holdings.AddRange(
            FromTheStart(unit, AccountKind.Monthly, person), FromTheStart(unit, AccountKind.Project, person));
        await database.SaveChangesAsync();
    }

    /// <summary>
    /// Records the tenant a unit has had from the start of the records, in place of the owner on
    /// the monthly account. Only where <see cref="ResidentQueries.CanAddFirstTenant"/> allows it.
    /// </summary>
    public async Task AddFirstTenantAsync(Unit unit, string person)
    {
        // Removed and added, not changed: anything attached to the owner's holding by then must
        // stop this, and not move to the tenant.
        database.Holdings.Remove(database.Holdings.Single(
            holding => holding.UnitId == unit.Id && holding.Kind == AccountKind.Monthly));
        await database.SaveChangesAsync();
        database.Holdings.Add(FromTheStart(unit.Id, AccountKind.Monthly, person));
        unit.IsEmpty = false;
        await database.SaveChangesAsync();
    }

    /// <summary>
    /// Hands the monthly account to a new tenant, or with no tenant back to the owner, from the
    /// handover date. Also records the tenant of a unit that has none. Call it in a transaction.
    /// </summary>
    public async Task ChangeTenantAsync(Unit unit, string? tenant, DateOnly date)
    {
        var person = tenant ?? Current(unit.Id, AccountKind.Project).PersonId;
        var monthly = Current(unit.Id, AccountKind.Monthly);
        Allow(date, database.LastTakenDay(unit.Id, AccountKind.Monthly, ownerMovesIn: tenant is null),
            unchanged: monthly.PersonId == person);
        unit.IsEmpty = false;
        await HandOverAsync([monthly], person, date);
    }

    /// <summary>
    /// Hands the project account to a new owner from the handover date, and the monthly account
    /// too when the old owner holds it. Call it in a transaction.
    /// </summary>
    public async Task ChangeOwnerAsync(Unit unit, string owner, DateOnly date)
    {
        var project = Current(unit.Id, AccountKind.Project);
        var monthly = Current(unit.Id, AccountKind.Monthly);
        Allow(date, database.LastTakenDay(unit.Id, AccountKind.Project), unchanged: project.PersonId == owner);
        await HandOverAsync(
            monthly.PersonId == project.PersonId ? [monthly, project] : [project], owner, date);
    }

    /// <summary>Changes the name and phone number of a person, unless something is wrong with them.</summary>
    public async Task<PersonErrors> EditAsync(string person, string? typedName, string? typedPhone)
    {
        var name = PersonName.Normalize(typedName);
        var phone = PhoneNumber.Read(typedPhone);
        var account = await AccountAsync(person);
        var other = phone is null ? null : await users.FindByNameAsync(phone);
        var errors = new PersonErrors(
            name.Length == 0 ? NameMissing : null,
            phone is null ? PhoneWrong
                : other is not null && other.Id != person ? "این شماره برای حساب دیگری ثبت شده است."
                : null);
        if (errors.Any)
        {
            return errors;
        }

        (await database.People.FindAsync(person))!.Name = name;
        var before = account.UserName!;
        if (before != phone)
        {
            account.UserName = phone;
            account.PhoneNumber = phone;
            // Saves the account and ends its sessions.
            Succeeded(await users.UpdateSecurityStampAsync(account));
            await failures.ClearAsync(before);
            await failures.ClearAsync(phone!);
        }

        await database.SaveChangesAsync();
        return errors;
    }

    /// <summary>
    /// Sets a new password, which ends a lock and the person's sessions. Answers what is wrong
    /// with the password, or null when it is set.
    /// </summary>
    public async Task<string?> SetPasswordAsync(string person, string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || TooShort(password))
        {
            return PasswordShort;
        }

        var account = await AccountAsync(person);
        var token = await users.GeneratePasswordResetTokenAsync(account);
        Succeeded(await users.ResetPasswordAsync(account, token, password));
        await failures.ClearAsync(account.UserName!);
        return null;
    }

    /// <summary>Keeps the manager signed in after a change to their own account.</summary>
    public async Task KeepSignedInAsync(ClaimsPrincipal signedIn, string person)
    {
        if (users.GetUserId(signedIn) == person)
        {
            await signIns.RefreshSignInAsync(await AccountAsync(person));
        }
    }

    private Holding Current(int unit, AccountKind kind) => database.Holdings.Single(
        holding => holding.UnitId == unit && holding.Kind == kind && holding.Until == null);

    // The database does not stop two periods of one account from overlapping.
    private static void Allow(DateOnly date, DateOnly lastTaken, bool unchanged)
    {
        if (unchanged || date < Holding.BooksStart || date <= lastTaken)
        {
            throw new InvalidOperationException("The account cannot be handed over on this date.");
        }
    }

    // Ended, never removed: what is attached to a holding stays with whoever held the account.
    private async Task HandOverAsync(Holding[] ended, string person, DateOnly date)
    {
        foreach (var holding in ended)
        {
            holding.Until = date;
        }

        // Saved first: an account has one current holder at any moment.
        await database.SaveChangesAsync();
        database.Holdings.AddRange(ended.Select(holding =>
            new Holding { UnitId = holding.UnitId, Kind = holding.Kind, PersonId = person, From = date }));
        await database.SaveChangesAsync();
    }

    private bool TooShort(string password) => password.Length < identity.Value.Password.RequiredLength;

    private async Task<IdentityUser> AccountAsync(string person) =>
        await users.FindByIdAsync(person) ?? throw new InvalidOperationException("The account does not exist.");

    private static Holding FromTheStart(int unit, AccountKind kind, string person) =>
        new() { UnitId = unit, Kind = kind, PersonId = person, From = Holding.BooksStart };

    private static void Succeeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }
}
