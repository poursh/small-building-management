using BuildingApp.Domain;
using BuildingApp.Persistence;

namespace BuildingApp.Components.Shared;

/// <summary>A typed handover date.</summary>
public static class HandoverDate
{
    /// <summary>Answers what is wrong with the date by itself, or null and the day.</summary>
    public static string? Read(string? typed, TimeProvider clock, out DateOnly day)
    {
        day = default;
        if (!JalaliDate.TryParse(typed, out var date))
        {
            return "تاریخ را به شکل ۱۴۰۵/۱۰/۰۶ بنویسید.";
        }

        day = date!.ToDateOnly();
        if (day < Holding.BooksStart)
        {
            return "تاریخ پیش از ۱ آذر ۱۴۰۵ پذیرفته نمی‌شود.";
        }

        // The pages show who holds a unit now, and the old holder keeps access until the handover.
        return day > JalaliDate.Today(clock).ToDateOnly() ? "تاریخ آینده پذیرفته نمی‌شود." : null;
    }

    public static string Show(DateOnly day) => JalaliDate.FromDateOnly(day).ToString();

    /// <summary>Whether an address is a page about the owner, not about the tenant.</summary>
    public static bool IsOwnerPage(string address) =>
        new Uri(address).AbsolutePath.TrimEnd('/').EndsWith("-owner", StringComparison.OrdinalIgnoreCase);
}
