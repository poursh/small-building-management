namespace BuildingApp.Components.Shared;

/// <summary>What the screens say about opening balances: docs/design/issue-11/notes.md.</summary>
public static class OpeningBalanceText
{
    public const string Title = "مانده‌های اول دوره";

    public const string Address = "/manager/settings/opening-balances";

    /// <summary>The start of a refusal on the tenant screens.</summary>
    public static string Recorded(string name) => $"مانده اول دوره حساب ماهانه به نام {name} ثبت شده است.";
}
