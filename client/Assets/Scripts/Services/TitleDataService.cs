using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using PenaltyPals.Backend;
using PenaltyPals.Data;
using PenaltyPals.UI;
using UnityEngine;

namespace PenaltyPals.Services
{
    public class TitleDataService
    {
        private readonly BackendClient _backend;

        public TitleDataService(BackendClient backend)
        {
            _backend = backend;
        }

        public TitleConfig Config { get; private set; }
        public SeasonDefinition ActiveSeason { get; private set; }
        public List<EventDefinition> Events { get; private set; } = new List<EventDefinition>();

        public void Load(Action onDone)
        {
            _backend.Post("/Client/GetTitleData", new { }, data =>
            {
                var values = data["Data"];
                Config = JsonUtility.FromJson<TitleConfig>((string)values["config"]);
                ActiveSeason = JsonConvert.DeserializeObject<SeasonDefinition>((string)values[Config.activeSeasonId]);
                var events = (string)values["events"];
                Events = string.IsNullOrEmpty(events) ? new List<EventDefinition>() : JsonConvert.DeserializeObject<List<EventDefinition>>(events);
                onDone();
            }, error => Popups.ShowBlockingError("Couldn't load the game. Please restart."));
        }
    }
}
