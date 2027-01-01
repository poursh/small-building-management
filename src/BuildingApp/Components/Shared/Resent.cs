using BuildingApp.Attachments;
using BuildingApp.Domain;
using BuildingApp.Persistence;

namespace BuildingApp.Components.Shared;

/// <summary>
/// A form that saves once by its token, sent again: docs/design/issue-49/notes.md. It answers what the
/// page of the saved entry is told, in its address, when the form now has other values.
/// </summary>
public static class Resent
{
    private const string Other = "resent";

    /// <summary>The form now had another bill file.</summary>
    public const string WithFile = "resent-file";

    public static bool Is(string? done) => done is Other or WithFile;

    /// <summary>Null when the expense form is the same again.</summary>
    public static async Task<string?> DoneAsync(ExpenseEntry saved, ExpenseValues values, IFormFile? file)
    {
        // Saved before the values were kept: nothing to tell by.
        if (saved.Sent is null)
        {
            return null;
        }

        var otherFile = file is null
            ? saved.SentFile is not null
            : await BillFiles.RefusalAsync(file) is not null
                || await BillFiles.FingerprintAsync(file) != saved.SentFile;
        if (!otherFile && !values.Errors.Any && values.Sent == saved.Sent)
        {
            return null;
        }

        return otherFile && file is not null ? WithFile : Other;
    }

    /// <summary>Null when the payment form is the same again.</summary>
    public static string? Done(PaymentEntry saved, PaymentInput input, TimeProvider clock, Currency currency)
    {
        // Only the date and the amount can be unreadable here; the unit and payer are compared as sent.
        var values = PaymentValues.Read(input, PayerList.None, clock, currency);
        return saved.Sent is null
            || (values.Errors is { Date: null, Amount: null } && values.Sent(input) == saved.Sent)
                ? null
                : Other;
    }
}
