using System;
using PenaltyPals.App;
using PenaltyPals.Backend;
using PenaltyPals.UI;
using UnityEngine;

namespace PenaltyPals.Services
{
    public class LoginService
    {
        private const string CustomIdKey = "pp.customId";
        private readonly BackendClient _backend;

        public LoginService(BackendClient backend)
        {
            _backend = backend;
        }

        public static string PlayFabId { get; private set; }

        public void Login(Action onDone)
        {
            var body = new { TitleId = BackendConfig.TitleId, CustomId = GetCustomId(), CreateAccount = true };
            _backend.Post("/Client/LoginWithCustomID", body, data =>
            {
                _backend.SessionTicket = (string)data["SessionTicket"];
                PlayFabId = (string)data["PlayFabId"];
                Log.Info("Logged in as PlayFabId " + PlayFabId);
                onDone();
            }, error => Popups.ShowBlockingError("Can't reach the server. Check your connection and restart the game."));
        }

        // One id per install. Delete the PlayerPrefs key to play as a new player.
        private static string GetCustomId()
        {
            var id = PlayerPrefs.GetString(CustomIdKey, "");
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(CustomIdKey, id);
                PlayerPrefs.Save();
            }
            return id;
        }
    }
}
