using System.Collections.Generic;
using PenaltyPals.App;
using PenaltyPals.Data;
using PenaltyPals.Services;
using UnityEngine;

namespace PenaltyPals.UI.Screens
{
    public class SeasonPassScreen : GameScreen
    {
        private RectTransform _list;

        public override void Build(RectTransform root)
        {
            var pass = AppServices.SeasonPass;
            var column = UIFactory.Column(root, "Column");
            UIFactory.Label(column, pass.Season.Name, 72, UIFactory.Accent);
            UIFactory.Label(column, "XP " + pass.Progress.Xp + "   Ends " + pass.Season.EndsAt.ToString("d MMM"), 44, UIFactory.Muted);

            if (!pass.Progress.Premium)
            {
                var price = pass.PremiumPassPrice;
                var label = price == null ? "Unlock premium track" : "Unlock premium track: " + price + " gems";
                UIFactory.Button(column, label, BuyPass, 120, UIFactory.Panel);
            }

            _list = UIFactory.ScrollList(column, "Tiers");
            foreach (var tier in pass.Season.Tiers)
                AddTierRow(tier);

            UIFactory.Button(column, "Back", () => Router.Show(ScreenId.Home), 120);
        }

        private void AddTierRow(SeasonTier tier)
        {
            var pass = AppServices.SeasonPass;
            var row = UIFactory.Row(_list, "Tier " + tier.Tier, 130);
            UIFactory.Label(row, "Tier " + tier.Tier, 40);
            AddTrackCell(row, tier, SeasonPassService.Free, tier.Free, pass.IsUnlocked(tier.Tier));
            AddTrackCell(row, tier, SeasonPassService.Premium, tier.Premium, pass.IsUnlocked(tier.Tier) && pass.Progress.Premium);
        }

        private void AddTrackCell(RectTransform row, SeasonTier tier, string track, List<Reward> rewards, bool claimable)
        {
            if (rewards.Count == 0)
            {
                UIFactory.Label(row, "-", 36, UIFactory.Muted);
                return;
            }

            var text = RewardPresenter.DescribeTrack(rewards, tier.BundleFor(track));
            if (AppServices.SeasonPass.Progress.IsClaimed(track, tier.Tier))
                UIFactory.Label(row, "✓ " + text, 34, UIFactory.Muted);
            else if (claimable)
                UIFactory.Button(row, text, () => Claim(tier.Tier, track), 110);
            else
                UIFactory.Label(row, text, 34, UIFactory.Muted);
        }

        private void Claim(int tier, string track)
        {
            AppServices.SeasonPass.Claim(tier, track, granted =>
            {
                AppServices.Inventory.Refresh();
                Router.Show(ScreenId.SeasonPass);
                var bundle = AppServices.SeasonPass.Season.Tiers.Find(t => t.Tier == tier)?.BundleFor(track);
                Popups.ShowRewards(bundle != null ? bundle.Name : "Tier " + tier + " rewards", granted, bundle?.Icon);
            }, reason =>
            {
                Router.Show(ScreenId.SeasonPass);
                if (reason != "already_claimed")
                    Popups.Toast("Couldn't claim this reward (" + reason + ").");
            });
        }

        private void BuyPass()
        {
            AppServices.SeasonPass.BuyPremiumPass(
                () => Router.Show(ScreenId.SeasonPass),
                reason => Popups.Toast(reason == "InsufficientFunds"
                    ? "Not enough gems. The premium track costs " + AppServices.SeasonPass.PremiumPassPrice + " gems."
                    : "Purchase failed (" + reason + ")."));
        }
    }
}
