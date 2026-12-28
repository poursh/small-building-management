using System.Globalization;

namespace BuildingApp.Persistence;

/// <summary>What the manager has set for the building, kept by name in the settings.</summary>
public static class BuildingSettings
{
    /// <summary>Stored from the first save of the opening balances, also when it is zero.</summary>
    public const string OpeningFundKey = "opening.fund";

    public const string PaymentTextKey = "payment.text";

    public const string CardNumberKey = "payment.card";

    public const string CardHolderKey = "payment.name";

    public static string? Value(this AppDbContext database, string key) =>
        database.Settings.Where(setting => setting.Key == key).Select(setting => setting.Value).SingleOrDefault();

    /// <summary>Sets or, with no value, removes a setting. The caller saves.</summary>
    public static void Set(this AppDbContext database, string key, string? value)
    {
        var setting = database.Settings.Find(key);
        if (string.IsNullOrEmpty(value))
        {
            if (setting is not null)
            {
                database.Settings.Remove(setting);
            }
        }
        else if (setting is null)
        {
            database.Settings.Add(new Setting { Key = key, Value = value });
        }
        else
        {
            setting.Value = value;
        }
    }

    /// <summary>The opening balance of the fund; zero until it is entered.</summary>
    public static long OpeningFund(this AppDbContext database) =>
        long.Parse(database.Value(OpeningFundKey) ?? "0", CultureInfo.InvariantCulture);

    /// <summary>Whether this period has an opening balance, and so must stay as it is.</summary>
    public static bool HasOpeningBalance(this AppDbContext database, Holding holding) =>
        database.OpeningBalances.Any(balance => balance.HoldingId == holding.Id);
}
