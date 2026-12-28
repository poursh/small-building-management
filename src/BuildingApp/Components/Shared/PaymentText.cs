using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Components.Shared;

/// <summary>A payment as a screen names it: whose it is and for which unit.</summary>
public sealed record PaymentLine(PaymentEntry Payment, string Unit, string Name, bool Owner);

/// <summary>What the screens say about payments: docs/design/issue-15/notes.md.</summary>
public static class PaymentText
{
    public const string List = "/manager/payments";

    public const string New = "/manager/payments/new";

    public const string Recorded = "ثبت‌شده";

    public static string Role(bool owner) => owner ? "مالک" : "مستأجر";

    public static string Detail(int id) => $"{List}/{id}";

    public static string ListOf(DateOnly day) =>
        $"{List}?month={ExpenseText.MonthValue(JalaliDate.FromDateOnly(day).YearMonth)}";

    /// <summary>
    /// The payments with their unit and payer. The payer is the person of the period, or the name a
    /// cancelled payment kept when its period was removed.
    /// </summary>
    public static IReadOnlyList<PaymentLine> Named(this AppDbContext database, IReadOnlyList<PaymentEntry> payments)
    {
        var people = database.People.AsNoTracking().ToDictionary(person => person.Id, person => person.Name);
        var units = database.Units.AsNoTracking().ToDictionary(unit => unit.Id, unit => unit.Number);
        var holdings = database.Holdings.AsNoTracking().ToList();

        return
        [
            .. payments.Select(payment =>
            {
                var (person, owner) = (payment.PersonId, payment.AsOwner);
                if (payment.HoldingId is { } id)
                {
                    var holding = holdings.Single(holding => holding.Id == id);
                    person = holding.PersonId;
                    owner = new UnitHistory([.. holdings.Where(h => h.UnitId == holding.UnitId)])
                        .HeldAsOwner(holding, payment.Date);
                }

                return new PaymentLine(payment, UnitText.Name(units[payment.UnitId]), people[person!], owner);
            }),
        ];
    }

    /// <summary>Why a date is refused: it would leave no period for the payments of a person.</summary>
    /// <param name="date">The refused date.</param>
    public static string DateRefused(string name, PaymentBlockedException blocked, DateOnly date)
    {
        var reason = $"{name} برای حساب {ExpenseText.Kind(blocked.Kind)} پرداخت ثبت‌شده دارد و با این تاریخ دوره‌ای برایش نمی‌ماند.";
        // A date on or before the first day empties the period from its start; a later one has moved
        // past its end.
        var limit = date > blocked.From && blocked.Until is { } until
            ? $"پیش از {HandoverDate.Show(until)}"
            : $"پس از {HandoverDate.Show(blocked.From)}";

        return $"{reason} تاریخ باید {limit} باشد، یا اول آن پرداخت را لغو کنید.";
    }

    /// <summary>The name of whoever holds the period that has the payments.</summary>
    public static string PayerName(this AppDbContext database, PaymentBlockedException blocked) => (
        from holding in database.Holdings.AsNoTracking()
        join person in database.People on holding.PersonId equals person.Id
        where holding.Id == blocked.Holding
        select person.Name).Single();
}
