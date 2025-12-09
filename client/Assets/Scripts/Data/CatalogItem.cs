using System.Collections.Generic;
using Newtonsoft.Json;

namespace PenaltyPals.Data
{
    public class CatalogItem
    {
        [JsonProperty("ItemId")] public string ItemId;
        [JsonProperty("DisplayName")] public string DisplayName;
        [JsonProperty("ItemClass")] public string ItemClass;
        [JsonProperty("VirtualCurrencyPrices")] public Dictionary<string, int> VirtualCurrencyPrices = new Dictionary<string, int>();
    }
}
