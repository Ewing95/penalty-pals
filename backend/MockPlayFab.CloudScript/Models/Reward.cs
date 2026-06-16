namespace MockPlayFab.CloudScript.Models;

public sealed class Reward
{
    public string Type { get; set; } = "";

    /// <summary>Catalog item id. Only for item rewards.</summary>
    public string? ItemId { get; set; }

    /// <summary>Only for currency rewards.</summary>
    public int Amount { get; set; }
}

public static class RewardTypes
{
    public const string Coins = "Coins";
    public const string Gems = "Gems";
    public const string Kit = "Kit";
    public const string BallSkin = "BallSkin";
    public const string Celebration = "Celebration";

    public static bool IsCurrency(string type) => type is Coins or Gems;

    public static string CurrencyCode(string type) => type switch
    {
        Coins => "CO",
        Gems => "GM",
        _ => throw new ArgumentException($"{type} is not a currency reward", nameof(type)),
    };
}
