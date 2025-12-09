using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PenaltyPals.App;
using PenaltyPals.UI;
using UnityEngine;

namespace PenaltyPals.Backend
{
    /// <summary>Sends PlayFab Client API calls. One automatic retry when a request times out.</summary>
    public class BackendClient : MonoBehaviour
    {
        private const int MaxAttempts = 2;

        public string SessionTicket { get; set; }

        public IBackendTransport Transport { get; set; } = new UnityWebRequestTransport();

        public void Post(string path, object body, Action<JToken> onSuccess, Action<BackendError> onError)
        {
            var json = JsonConvert.SerializeObject(body ?? new object());
            StartCoroutine(Send(path, json, onSuccess, onError));
        }

        public IEnumerator Send(string path, string json, Action<JToken> onSuccess, Action<BackendError> onError)
        {
            for (var attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                var headers = new Dictionary<string, string>
                {
                    ["Content-Type"] = "application/json",
                };
                if (!string.IsNullOrEmpty(SessionTicket))
                    headers["X-Authorization"] = SessionTicket;

                Log.Verbose("POST " + path + " (attempt " + attempt + ") " + json);
                TransportResponse response = null;
                yield return Transport.Post(BackendConfig.BaseUrl + path, json, headers, BackendConfig.TimeoutSeconds, r => response = r);

                if (response.TimedOut && attempt < MaxAttempts)
                {
                    Log.Warn("POST " + path + " timed out, retrying");
                    continue;
                }

                var result = PlayFabEnvelope.Read(response.StatusCode, response.Body, response.Error);
                if (result.Error != null)
                {
                    Log.Warn("POST " + path + " failed: " + result.Error);
                    Popups.ShowBlockingError("Something went wrong. Please restart the game.");
                    yield break;
                }

                Log.Verbose("POST " + path + " OK " + response.Body);
                onSuccess?.Invoke(result.Data);
                yield break;
            }
        }
    }
}
