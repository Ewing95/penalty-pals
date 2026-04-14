using System.Collections.Generic;
using Newtonsoft.Json;

namespace PenaltyPals.Data
{
    public class EventDefinition
    {
        [JsonProperty("eventId")] public string EventId;
        [JsonProperty("name")] public string Name;
        [JsonProperty("goalWins")] public int GoalWins;
        [JsonProperty("rewards")] public List<Reward> Rewards = new List<Reward>();
    }
}
