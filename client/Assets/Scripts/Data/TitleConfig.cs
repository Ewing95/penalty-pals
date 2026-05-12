using System;

namespace PenaltyPals.Data
{
    /// <summary>The "config" title data key. Parsed with JsonUtility, so field names match the JSON.</summary>
    [Serializable]
    public class TitleConfig
    {
        public string activeSeasonId;
        public bool eventsEnabled;
        public string forceUpdateBelow;
        public bool maintenance;
    }
}
