using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace PenaltyPals.Data
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum RewardType
    {
        Coins,
        Gems,
        Kit,
        BallSkin,
        Celebration,
    }

    public class Reward
    {
        [JsonProperty("type", Required = Required.Always)]
        public RewardType Type;

        [JsonProperty("itemId")]
        public string ItemId;

        [JsonProperty("amount")]
        public int Amount;
    }
}
