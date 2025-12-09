using UnityEngine;

namespace PenaltyPals.App
{
    public static class Log
    {
        // Left on in release builds since 2.1 to help support read player logs.
        public static bool VerboseEnabled = true;

        public static void Verbose(string message)
        {
            if (VerboseEnabled)
                Debug.Log("[PP] " + message);
        }

        public static void Info(string message) => Debug.Log("[PP] " + message);

        public static void Warn(string message) => Debug.LogWarning("[PP] " + message);

        public static void Error(string message) => Debug.LogError("[PP] " + message);
    }
}
