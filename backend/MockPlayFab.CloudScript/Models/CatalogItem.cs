namespace MockPlayFab.CloudScript.Models;

public sealed class CatalogItem
{
    public string ItemId { get; set; } = "";

    public string DisplayName { get; set; } = "";

    /// <summary>kit, ballskin, celebration or premium_pass.</summary>
    public string ItemClass { get; set; } = "";

    public Dictionary<string, int> VirtualCurrencyPrices { get; set; } = new();
}
