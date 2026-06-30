using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using PenaltyPals.App;
using PenaltyPals.Backend;
using PenaltyPals.Data;

namespace PenaltyPals.Services
{
    public class SeasonPassService
    {
        public const string Free = "free";
        public const string Premium = "premium";
        private const string ProgressKey = "season_progress";

        private readonly BackendClient _backend;
        private readonly CloudScriptClient _cloudScript;

        public SeasonPassService(BackendClient backend, CloudScriptClient cloudScript)
        {
            _backend = backend;
            _cloudScript = cloudScript;
        }

        public SeasonDefinition Season => AppServices.TitleData.ActiveSeason;
        public SeasonProgress Progress { get; private set; } = new SeasonProgress();

        public bool IsUnlocked(int tier) => Progress.Xp >= Season.XpRequiredFor(tier);

        /// <summary>The pass's price in gems, or null when the catalog doesn't sell it.</summary>
        public int? PremiumPassPrice
        {
            get
            {
                var pass = AppServices.Catalog.Find(Season.PremiumPassItemId);
                return pass != null && pass.VirtualCurrencyPrices.TryGetValue("GM", out var price) ? price : (int?)null;
            }
        }

        public void Refresh(Action onDone)
        {
            _backend.Post("/Client/GetUserReadOnlyData", new { Keys = new[] { ProgressKey } }, data =>
            {
                var value = (string)data["Data"]?[ProgressKey]?["Value"];
                var progress = string.IsNullOrEmpty(value) ? null : JsonConvert.DeserializeObject<SeasonProgress>(value);
                Progress = progress != null && progress.SeasonId == Season.SeasonId
                    ? progress
                    : new SeasonProgress { SeasonId = Season.SeasonId };
                onDone?.Invoke();
            }, error => onDone?.Invoke());
        }

        public void Claim(int tier, string track, Action<List<Reward>> onGranted, Action<string> onFailed)
        {
            var args = new { seasonId = Season.SeasonId, tier, track };
            _cloudScript.Execute("ClaimSeasonReward", args, result =>
            {
                var status = (string)result["status"];
                var granted = result["granted"].ToObject<List<Reward>>();
                if (!Progress.IsClaimed(track, tier))
                    Progress.Claimed.Add(track + ":" + tier);

                if (status == "already_claimed")
                {
                    onFailed("already_claimed");
                    return;
                }
                onGranted(granted);
            }, error => onFailed(error.Code));
        }

        public void BuyPremiumPass(Action onDone, Action<string> onFailed)
        {
            var price = PremiumPassPrice;
            if (price == null)
            {
                onFailed("pass_not_for_sale");
                return;
            }

            _cloudScript.Execute("UnlockPremiumPass", null, result =>
            {
                Progress.Premium = true;
                AppServices.Inventory.Refresh(onDone);
            }, error => onFailed(error.Code == "insufficient_funds" ? "InsufficientFunds" : error.Code));
        }
    }
}
