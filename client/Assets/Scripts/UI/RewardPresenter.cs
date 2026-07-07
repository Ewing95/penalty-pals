using System;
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

        private static string ItemName(Reward reward) =>
            AppServices.Catalog != null ? AppServices.Catalog.DisplayName(reward.ItemId) : reward.ItemId;
    }
}
