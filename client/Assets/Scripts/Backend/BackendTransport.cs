using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine.Networking;

namespace PenaltyPals.Backend
{
    public class TransportResponse
    {
        public long StatusCode;
        public string Body;
        public string Error;
        public bool TimedOut;
    }

    /// <summary>Sends one HTTP POST. BackendClient decides what to do with the answer; tests use a fake.</summary>
    public interface IBackendTransport
    {
        IEnumerator Post(string url, string json, IDictionary<string, string> headers, int timeoutSeconds, Action<TransportResponse> onDone);
    }

    public class UnityWebRequestTransport : IBackendTransport
    {
        public IEnumerator Post(string url, string json, IDictionary<string, string> headers, int timeoutSeconds, Action<TransportResponse> onDone)
        {
            using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = timeoutSeconds;
                foreach (var header in headers)
                    request.SetRequestHeader(header.Key, header.Value);

                yield return request.SendWebRequest();

                onDone(new TransportResponse
                {
                    StatusCode = request.responseCode,
                    Body = request.downloadHandler.text,
                    Error = request.error,
                    TimedOut = IsTimeout(request),
                });
            }
        }

        private static bool IsTimeout(UnityWebRequest request) =>
            request.result == UnityWebRequest.Result.ConnectionError
            && request.error != null
            && request.error.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
