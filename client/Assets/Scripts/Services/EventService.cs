using System.Collections.Generic;
using System;
using Newtonsoft.Json;
using PenaltyPals.App;
using PenaltyPals.Backend;
using PenaltyPals.Data;

namespace PenaltyPals.Services
{
    public class EventService
    {
        private const string ProgressKey = "event_progress";

        private readonly BackendClient _backend;
        private readonly CloudScriptClient _cloudScript;
        private Dictionary<string, int> _wins = new Dictionary<string, int>();

        public EventService(BackendClient backend, CloudScriptClient cloudScript)
        {
            _backend = backend;
            _cloudScript = cloudScript;
        }

        public List<EventDefinition> Events => AppServices.TitleData.Events;

        public int WinsFor(string eventId) => _wins.TryGetValue(eventId, out var wins) ? wins : 0;

        private class EventProgress
        {
            [JsonProperty("wins")] public Dictionary<string, int> Wins = new Dictionary<string, int>();
        }

        public void Refresh(Action onDone)
        {
            _backend.Post("/Client/GetUserReadOnlyData", new { Keys = new[] { ProgressKey } }, data =>
            {
                var value = (string)data["Data"]?[ProgressKey]?["Value"];
                _wins = string.IsNullOrEmpty(value)
                    ? new Dictionary<string, int>()
                    : JsonConvert.DeserializeObject<EventProgress>(value).Wins;
                onDone?.Invoke();
            }, error => onDone?.Invoke());
        }

        public void Claim(string eventId, Action<List<Reward>> onGranted, Action<string> onFailed)
        {
            _cloudScript.Execute("ClaimEventReward", new { eventId }, result =>
                onGranted(result["granted"].ToObject<List<Reward>>()), error => onFailed(error.Code));
        }
    }
}
