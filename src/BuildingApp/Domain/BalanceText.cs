namespace BuildingApp.Domain;

public enum BalanceStatus
{
    Owes,
    Credit,
    Settled,
}

/// <summary>A balance as the interface shows it: the amount, then the word for its direction.</summary>
public sealed record BalanceText(string Amount, BalanceStatus Status)
{
    public string Word => Status switch
    {
        BalanceStatus.Owes => "بدهکار",
        BalanceStatus.Credit => "بستانکار",
        _ => "تسویه",
    };

    public override string ToString() => $"{Amount} {Word}";
}
