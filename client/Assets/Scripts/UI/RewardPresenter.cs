using System;
using System.Collections.Generic;
using PenaltyPals.App;
using PenaltyPals.Data;

namespace PenaltyPals.UI
{
    public static class RewardPresenter
    {
        public static string Describe(Reward reward)
        {
            switch (reward.Type)
            {
                case RewardType.Coins:
                    return reward.Amount + " coins";
                case RewardType.Gems:
                    return reward.Amount + " gems";
                case RewardType.Kit:
                    return "Kit: " + ItemName(reward);
                case RewardType.BallSkin:
                    return "Ball: " + ItemName(reward);
                case RewardType.Celebration:
                    return "Celebration: " + ItemName(reward);
                default:
                    throw new ArgumentOutOfRangeException(nameof(reward), reward.Type, "Unknown reward type");
            }
        }

        /// <summary>
        /// Text for a season pass cell: a named bundle shows its name and item count, anything else the first
        /// reward and "+N", as clients before 2.6 do.
        /// </summary>
        public static string DescribeTrack(IList<Reward> rewards, BundleDisplay bundle) =>
            bundle != null
                ? bundle.Name + " (" + rewards.Count + " items)"
                : Describe(rewards[0]) + (rewards.Count > 1 ? " +" + (rewards.Count - 1) : "");

        private static string ItemName(Reward reward) =>
            AppServices.Catalog != null ? AppServices.Catalog.DisplayName(reward.ItemId) : reward.ItemId;
    }
}
