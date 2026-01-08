using System.Collections.Generic;
using PenaltyPals.App;

namespace PenaltyPals.Services
{
    /// <summary>
    /// Placeholder kept from when analytics went through the client. Events now come from the backend.
    /// </summary>
    public static class AnalyticsStub
    {
        public static void Track(string eventName, Dictionary<string, object> parameters = null)
        {
            Log.Verbose("analytics (ignored): " + eventName);
        }
    }
}
