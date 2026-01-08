using System;
using System.Collections.Generic;
using PenaltyPals.App;
using PenaltyPals.Backend;

namespace PenaltyPals.Services
{
    /// <summary>
    /// Buys catalog items with virtual currency. Used by the shop and the season pass.
    /// </summary>
    public class LegacyStoreManager
    {
        private static LegacyStoreManager _instance;

        public static LegacyStoreManager Instance => _instance ?? (_instance = new LegacyStoreManager());

        public BackendClient Backend;

        // Purchases started but not confirmed yet. Nothing reads this since the 1.8 restore flow was removed.
        public readonly List<string> PendingPurchases = new List<string>();

        public void Purchase(string itemId, string currency, int price, Action onSuccess, Action<string> onFailed)
        {
            PendingPurchases.Add(itemId);
            var body = new { ItemId = itemId, VirtualCurrency = currency, Price = price, CatalogVersion = "main" };
            Backend.Post("/Client/PurchaseItem", body, data =>
            {
                PendingPurchases.Remove(itemId);
                AppServices.Inventory.Refresh();
                onSuccess();
            }, error =>
            {
                PendingPurchases.Remove(itemId);
                Log.Warn("Legacy purchase of " + itemId + " failed: " + error);
                onFailed(error.Code);
            });
        }
    }
}
