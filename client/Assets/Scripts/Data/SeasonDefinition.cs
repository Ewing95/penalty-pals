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

        /// <summary>
        /// Optional name and icon for a track that gives several rewards, keyed "free" or "premium" (2.6). Clients
        /// before 2.6 ignore the field and show the first reward and "+N".
        /// </summary>
        [JsonProperty("bundles")] public Dictionary<string, BundleDisplay> Bundles = new Dictionary<string, BundleDisplay>();

        /// <summary>The bundle shown for a track, or null to show its rewards the usual way.</summary>
        public BundleDisplay BundleFor(string track)
        {
            var rewards = track == "premium" ? Premium : Free;
            return rewards != null && rewards.Count > 1
                && Bundles != null && Bundles.TryGetValue(track, out var bundle)
                && bundle != null && !string.IsNullOrWhiteSpace(bundle.Name)
                ? bundle
                : null;
        }
    }

    public class BundleDisplay
    {
        [JsonProperty("name")] public string Name;

        /// <summary>CDN key, e.g. "icons/bundle_s8_champion.png". Optional: without it only the name is shown.</summary>
        [JsonProperty("icon")] public string Icon;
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
