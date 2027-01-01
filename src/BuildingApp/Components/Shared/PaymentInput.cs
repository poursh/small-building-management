using System.Globalization;
using System.Text.Json;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;

namespace BuildingApp.Components.Shared;

/// <summary>The fields of a payment as typed, on the form that adds one and the one that corrects one.</summary>
public sealed class PaymentInput
{
    public string? Token { get; set; }

    public string? Unit { get; set; }

    public string? Kind { get; set; }

    public string? Date { get; set; }

    public string? Payer { get; set; }

    /// <summary>The unit, account, date and holder the payer list on the form was made for.</summary>
    public string? For { get; set; }

    public string? Amount { get; set; }

    public string? Description { get; set; }

    public bool Next { get; set; }

    /// <summary>Only asks for the payer of what is chosen.</summary>
    public bool Show { get; set; }

    public AccountKind Account => Kind == "project" ? AccountKind.Project : AccountKind.Monthly;

    public static string KindValue(AccountKind kind) => kind == AccountKind.Project ? "project" : "monthly";
}

/// <param name="Name">The name with the role, as the list of payers shows it.</param>
public sealed record PayerChoice(Payer Payer, string Person, string Name, long Balance);

/// <summary>The payer part of a payment form: who is offered for the unit, account and date typed.</summary>
public sealed class PayerList
{
    public static readonly PayerList None = new();

    public Unit? Unit { get; private init; }

    public DateOnly? Day { get; private init; }

    public IReadOnlyList<PayerChoice> Choices { get; private init; } = [];

    public PayerChoice? Chosen { get; private init; }

    /// <summary>Who holds the account on the date.</summary>
    public PayerChoice? Holder { get; private init; }

    public bool NoOwner { get; private init; }

    public string Key { get; private init; } = "";

    /// <summary>Whether the payer sent is not one the manager has seen for what was sent with it.</summary>
    public bool Unseen { get; private init; }

    public static string KeyOf(int unit, AccountKind kind, DateOnly day) => string.Create(
        CultureInfo.InvariantCulture, $"{unit}|{PaymentInput.KindValue(kind)}|{day:yyyy-MM-dd}");

    /// <param name="recorded">The payment being corrected: its payer stays while nothing they depend on changes.</param>
    public static PayerList Of(
        AppDbContext database, PaymentInput input, IReadOnlyList<Unit> units, TimeProvider clock,
        PaymentEntry? recorded = null)
    {
        var unit = units.SingleOrDefault(unit => unit.Id.ToString() == input.Unit);
        if (unit is null)
        {
            return None;
        }

        var ledger = new UnitLedger(database, unit.Id);
        if (database.Holdings.All(holding => holding.UnitId != unit.Id))
        {
            return new() { Unit = unit, NoOwner = true };
        }

        if (HandoverDate.Read(input.Date, clock, out var day) is not null)
        {
            return new() { Unit = unit };
        }

        var chosenFor = KeyOf(unit.Id, input.Account, day);
        var key = $"{chosenFor}|{ledger.HolderOn(input.Account, day)}";
        // For the same unit, account and date the form showed another holder.
        var holderChanged = input.For != key
            && input.For?.StartsWith($"{chosenFor}|", StringComparison.Ordinal) == true;
        var payers = ledger.Payers(input.Account, day).ToList();
        var kept = recorded?.HoldingId is { } holding
            && KeyOf(recorded.UnitId, recorded.Kind, recorded.Date) == chosenFor
            ? ledger.Recorded(holding, recorded.Date)
            : null;
        if (kept is not null)
        {
            // The list has the period the payment has, also after a correction of its dates.
            var at = payers.FindIndex(payer => payer.Person == kept.Person);
            if (at < 0)
            {
                payers.Add(kept);
            }
            else
            {
                payers[at] = kept;
            }
        }

        var names = database.People.ToDictionary(person => person.Id, person => person.Name);
        var choices = payers.Select(payer => new PayerChoice(
            payer, names[payer.Person],
            $"{names[payer.Person]} ({PaymentText.Role(payer.Owner)}{(payer.Former ? " پیشین" : "")})",
            ledger.Balance(payer.Person, input.Account))).ToList();
        var holder = choices.SingleOrDefault(choice => choice.Payer.Person == ledger.HolderOn(input.Account, day));
        var sent = choices.SingleOrDefault(choice => choice.Payer.Person == input.Payer);
        var usual = choices.SingleOrDefault(choice => choice.Payer.Person == kept?.Person) ?? holder;
        var seen = sent is not null && !holderChanged && (input.For == key || sent == usual);

        return new()
        {
            Unit = unit, Day = day, Key = key, Choices = choices, Holder = holder,
            Chosen = seen ? sent : usual, Unseen = !seen,
        };
    }
}

/// <summary>What is typed, read; the values count only when there is no error.</summary>
public sealed record PaymentValues(long Amount, DateOnly Date, string? Description, PaymentErrors Errors)
{
    /// <summary>The values of the form as one text, the same however they were typed; the amount is in rials.</summary>
    public string Sent(PaymentInput input) => JsonSerializer.Serialize(
        new object?[] { input.Unit, input.Account, Date, input.Payer, Amount, Description });

    /// <param name="currency">The unit of the form.</param>
    public static PaymentValues Read(PaymentInput input, PayerList payers, TimeProvider clock, Currency currency)
    {
        var amountError = AmountError(input.Amount, currency, out var amount);
        var dateError = HandoverDate.Read(input.Date, clock, out var day);
        var description = (input.Description ?? "").Trim();
        // The field takes no more; only a form not sent by it can be longer.
        description = description[..Math.Min(description.Length, ExpenseInput.DescriptionLength)];

        return new(amount, day, description.Length == 0 ? null : description, new(
            payers.Unit is null ? "واحد را انتخاب کنید." : null,
            dateError,
            payers.Chosen is not null && payers.Unseen ? "پرداخت‌کننده را بررسی کنید و دوباره ذخیره کنید." : null,
            amountError));
    }

    // Answers what is wrong, or null and the amount.
    private static string? AmountError(string? typed, Currency currency, out long amount)
    {
        if (currency != Currency.Rial)
        {
            return AmountText.InTomans(typed, out amount);
        }

        var reading = currency.Read(typed, out amount);
        return AmountText.IsNegative(TypedText.Normalize(typed)) ? AmountText.NotPositive
            : reading == AmountReading.Read ? (amount == 0 ? AmountText.NotPositive : null)
            : reading == AmountReading.TooLarge ? AmountText.TooLarge
            : $"مبلغ را به {currency.Word} وارد کنید.";
    }
}

public sealed record PaymentErrors(string? Unit, string? Date, string? Payer, string? Amount)
{
    public static readonly PaymentErrors None = new(null, null, null, null);

    public bool Any => this != None;

    /// <summary>With a day in a closed month as an error too, unless the date is wrong by itself.</summary>
    public PaymentErrors In(ClosedMonths closed, DateOnly day) =>
        Date is null ? this with { Date = MonthText.DateError(closed, day) } : this;
}
