using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace PenaltyPals.Data
{
    public class SeasonDefinition
    {
        [JsonProperty("seasonId")] public string SeasonId;
        [JsonProperty("name")] public string Name;
        [JsonProperty("startsAt")] public DateTime StartsAt;
        [JsonProperty("endsAt")] public DateTime EndsAt;
        [JsonProperty("premiumPassItemId")] public string PremiumPassItemId;
        [JsonProperty("xpPerTier")] public int XpPerTier;
        [JsonProperty("tiers")] public List<SeasonTier> Tiers = new List<SeasonTier>();

        public int XpRequiredFor(int tier) => (tier - 1) * XpPerTier;
    }

    public class SeasonTier
    {
        [JsonProperty("tier")] public int Tier;
        [JsonProperty("free")] public List<Reward> Free = new List<Reward>();
        [JsonProperty("premium")] public List<Reward> Premium = new List<Reward>();
    }

    public class SeasonProgress
    {
        [JsonProperty("seasonId")] public string SeasonId;
        [JsonProperty("xp")] public int Xp;
        [JsonProperty("premium")] public bool Premium;
        [JsonProperty("claimed")] public List<string> Claimed = new List<string>();

        public bool IsClaimed(string track, int tier) => Claimed.Contains(track + ":" + tier);
    }
}
