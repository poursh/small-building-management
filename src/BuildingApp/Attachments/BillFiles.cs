using System.Security.Cryptography;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Attachments;

/// <summary>Why a chosen file is not stored; null when it was not refused.</summary>
/// <param name="Name">The name it is stored under, when it was.</param>
public sealed record BillSaving(string? Name, string? Error);

/// <summary>
/// The bill files in the data folder: docs/design/issue-14/notes.md. A file is taken by what is in
/// it, stored under a name made here, and never served as a static file.
/// </summary>
public class BillFiles(DataFolder folder, ILogger<BillFiles> log)
{
    /// <summary>5 MB; a file of exactly this size is accepted.</summary>
    public const long Limit = 5 * 1024 * 1024;

    public const string TooLarge = "حجم فایل بیش از ۵ مگابایت است. فایل کوچک‌تر انتخاب کنید.";
    public const string WrongType = "این فایل JPG، PNG یا PDF نیست. فایل دیگری انتخاب کنید.";
    public const string Empty = "این فایل خالی است. فایل دیگری انتخاب کنید.";
    public const string NothingChosen = "یک فایل انتخاب کنید.";
    public const string NotStored = "فایل ذخیره نشد. دوباره تلاش کنید.";

    private sealed record BillType(string Extension, string ContentType, byte[] Start);

    private static readonly BillType[] Types =
    [
        new(".jpg", "image/jpeg", [0xFF, 0xD8, 0xFF]),
        new(".png", "image/png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
        new(".pdf", "application/pdf", "%PDF-"u8.ToArray()),
    ];

    /// <summary>The chosen file of a sent form; null when none was chosen.</summary>
    public static IFormFile? Chosen(HttpRequest request) =>
        request.HasFormContentType && request.Form.Files["Input.File"] is { } file
        && file.FileName.Trim('"').Length > 0
            ? file
            : null;

    /// <summary>Why a chosen file is not taken; null when it is.</summary>
    public static async Task<string?> RefusalAsync(IFormFile file)
    {
        if (file.Length == 0)
        {
            return Empty;
        }

        if (file.Length > Limit)
        {
            return TooLarge;
        }

        if (TypeNamed(file) is not { } type)
        {
            return WrongType;
        }

        // What is in the file must be what its name says.
        var start = new byte[type.Start.Length];
        await using var content = file.OpenReadStream();
        return await content.ReadAtLeastAsync(start, start.Length, throwOnEndOfStream: false) == start.Length
            && start.AsSpan().SequenceEqual(type.Start)
                ? null
                : WrongType;
    }

    /// <summary>The same for two files with the same content, whatever their names.</summary>
    public static async Task<string> FingerprintAsync(IFormFile file)
    {
        await using var content = file.OpenReadStream();
        return Convert.ToHexString(await SHA256.HashDataAsync(content));
    }

    /// <summary>Whether a stored bill has the same content as this file.</summary>
    public async Task<bool> IsSameAsync(string name, IFormFile file)
    {
        if (!Exists(name))
        {
            return false;
        }

        await using var stored = File.OpenRead(PathOf(name));
        return Convert.ToHexString(await SHA256.HashDataAsync(stored)) == await FingerprintAsync(file);
    }

    /// <summary>Stores the file under a new name, or says why not.</summary>
    public async Task<BillSaving> SaveAsync(IFormFile file)
    {
        if (await RefusalAsync(file) is { } refusal)
        {
            return new(null, refusal);
        }

        var name = $"{Guid.NewGuid():N}{TypeNamed(file)!.Extension}";
        try
        {
            await using var content = file.OpenReadStream();
            await using var stored = new FileStream(PathOf(name), FileMode.CreateNew, FileAccess.Write);
            await content.CopyToAsync(stored);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            log.LogError(exception, "A bill file could not be written.");
            Delete(name);
            return new(null, NotStored);
        }

        return new(name, null);
    }

    private static BillType? TypeNamed(IFormFile file)
    {
        var named = Path.GetExtension(file.FileName.Trim('"')).ToLowerInvariant();
        return Types.SingleOrDefault(type => type.Extension == (named == ".jpeg" ? ".jpg" : named));
    }

    public string PathOf(string name) => Path.Combine(folder.BillImages, Path.GetFileName(name));

    public bool Exists(string name) => File.Exists(PathOf(name));

    public static string ContentTypeOf(string name) =>
        Types.Single(type => type.Extension == Path.GetExtension(name)).ContentType;

    /// <summary>Stores what refers to a new file, and removes the file if that fails.</summary>
    public async Task KeepIfSavedAsync(string? name, Func<Task> save)
    {
        try
        {
            await save();
        }
        catch when (name is not null)
        {
            Delete(name);
            throw;
        }
    }

    /// <summary>Removes a file that no expense has: one replaced, or one stored for nothing.</summary>
    public async Task DeleteUnusedAsync(AppDbContext database, string? name)
    {
        // A cancelled expense keeps its bill, which its correction may share.
        if (name is not null && !await database.Expenses.AnyAsync(expense => expense.Bill == name))
        {
            Delete(name);
        }
    }

    public void Delete(string name)
    {
        try
        {
            File.Delete(PathOf(name));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Nothing refers to it any more; it only takes room.
            log.LogWarning(exception, "A bill file could not be removed.");
        }
    }
}
