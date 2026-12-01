using System;
using System.Collections;
using System.Collections.Generic;
using PenaltyPals.App;
using PenaltyPals.Backend;
using UnityEngine;
using UnityEngine.Networking;

namespace PenaltyPals.Services
{
    /// <summary>
    /// Downloads icons from the PlayFab CDN: GetContentDownloadUrl gives a link, then the PNG is fetched and decoded.
    /// New art ships with content, not app releases. Any failure gives null, and the caller keeps its text-only look.
    /// </summary>
    public class IconService
    {
        private readonly BackendClient _backend;
        private readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, List<Action<Texture2D>>> _waiting = new Dictionary<string, List<Action<Texture2D>>>();

        public IconService(BackendClient backend)
        {
            _backend = backend;
        }

        public void Load(string key, Action<Texture2D> onDone)
        {
            if (string.IsNullOrEmpty(key))
            {
                onDone(null);
                return;
            }
            if (_cache.TryGetValue(key, out var cached))
            {
                onDone(cached);
                return;
            }
            if (_waiting.TryGetValue(key, out var callbacks))
            {
                callbacks.Add(onDone);
                return;
            }

            _waiting[key] = new List<Action<Texture2D>> { onDone };
            _backend.Post("/Client/GetContentDownloadUrl", new { Key = key, ThruCDN = true },
                data => _backend.StartCoroutine(Download(key, (string)data["URL"])),
                error => Finish(key, null));
        }

        private IEnumerator Download(string key, string url)
        {
            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = BackendConfig.TimeoutSeconds;
                yield return request.SendWebRequest();

                Texture2D texture = null;
                if (request.result == UnityWebRequest.Result.Success)
                {
                    texture = new Texture2D(2, 2);
                    if (!texture.LoadImage(request.downloadHandler.data))
                    {
                        UnityEngine.Object.Destroy(texture);
                        texture = null;
                    }
                }
                else
                {
                    Log.Warn("Icon " + key + " not loaded: " + request.error);
                }

                if (texture != null)
                    _cache[key] = texture; // failures aren't cached, so the next screen tries again
                Finish(key, texture);
            }
        }

        private void Finish(string key, Texture2D texture)
        {
            if (!_waiting.TryGetValue(key, out var callbacks))
                return;
            _waiting.Remove(key);
            foreach (var callback in callbacks)
            {
                try
                {
                    callback(texture);
                }
                catch (Exception e)
                {
                    Log.Warn("Icon " + key + " callback failed: " + e.Message);
                }
            }
        }
    }
}
