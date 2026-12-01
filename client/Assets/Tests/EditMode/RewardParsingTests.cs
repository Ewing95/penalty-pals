using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using PenaltyPals.Data;
using PenaltyPals.UI;
using UnityEngine;

namespace PenaltyPals.Tests
{
    public class RewardParsingTests
    {
        [TestCase("{\"type\":\"Coins\",\"amount\":100}", RewardType.Coins)]
        [TestCase("{\"type\":\"Gems\",\"amount\":5}", RewardType.Gems)]
        [TestCase("{\"type\":\"Kit\",\"itemId\":\"kit_s7_neon\"}", RewardType.Kit)]
        [TestCase("{\"type\":\"BallSkin\",\"itemId\":\"ball_s7_glow\"}", RewardType.BallSkin)]
        [TestCase("{\"type\":\"Celebration\",\"itemId\":\"celeb_robot\"}", RewardType.Celebration)]
        public void ParsesKnownRewardTypes(string json, RewardType expected)
        {
            var reward = JsonConvert.DeserializeObject<Reward>(json);

            Assert.AreEqual(expected, reward.Type);
        }

        [Test]
        public void UnknownRewardType_Throws()
        {
            Assert.Throws<JsonSerializationException>(() =>
                JsonConvert.DeserializeObject<Reward>("{\"type\":\"Mystery\",\"amount\":1}"));
        }

        [Test]
        public void ParsesSeasonFromTitleData()
        {
            const string json = @"{
                ""seasonId"": ""season_7"", ""name"": ""Neon Nights"",
                ""startsAt"": ""2026-10-01T00:00:00Z"", ""endsAt"": ""2026-11-26T00:00:00Z"",
                ""premiumPassItemId"": ""premium_pass_s7"", ""xpPerTier"": 100,
                ""tiers"": [ { ""tier"": 1, ""free"": [ { ""type"": ""Coins"", ""amount"": 100 } ], ""premium"": [] } ]
            }";

            var season = JsonConvert.DeserializeObject<SeasonDefinition>(json);

            Assert.AreEqual("season_7", season.SeasonId);
            Assert.AreEqual(1, season.Tiers.Count);
            Assert.AreEqual(100, season.Tiers[0].Free[0].Amount);
        }

        [Test]
        public void Season8File_BundleTiersParse_AndEveryRewardCanBeShown()
        {
            // The real content file. A bundle is a tier track with several rewards; the reward popup lists each one
            // through RewardPresenter, which throws on anything it can't show.
            var path = Path.Combine(Application.dataPath, "..", "..", "backend", "title-data", "seasons", "season_8.json");
            var season = JsonConvert.DeserializeObject<SeasonDefinition>(File.ReadAllText(path));

            var bundles = season.Tiers.SelectMany(t => new[] { t.Free, t.Premium }).Where(rewards => rewards.Count > 1).ToList();

            Assert.GreaterOrEqual(bundles.Count, 2);
            foreach (var reward in bundles.SelectMany(rewards => rewards))
                Assert.IsNotEmpty(RewardPresenter.Describe(reward));
        }

        [Test]
        public void XpRequired_StartsAtZeroForTierOne()
        {
            var season = new SeasonDefinition { XpPerTier = 100, Tiers = new List<SeasonTier>() };

            Assert.AreEqual(0, season.XpRequiredFor(1));
            Assert.AreEqual(700, season.XpRequiredFor(8));
        }
    }
}
