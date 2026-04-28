using System;
using PenaltyPals.App;
using PenaltyPals.Backend;
using PenaltyPals.Data;

namespace PenaltyPals.Services
{
    /// <summary>Shop purchases with coins or gems.</summary>
    public class StoreService
    {
        private readonly BackendClient _backend;

        public StoreService(BackendClient backend)
        {
            _backend = backend;
        }

        public void Buy(CatalogItem item, string currency, Action onDone, Action<string> onFailed)
        {
            if (!item.VirtualCurrencyPrices.TryGetValue(currency, out var price))
            {
                onFailed("not_for_sale");
                return;
            }

            var body = new { ItemId = item.ItemId, VirtualCurrency = currency, Price = price, CatalogVersion = "main" };
            _backend.Post("/Client/PurchaseItem", body, data => AppServices.Inventory.Refresh(onDone), error => onFailed(error.Code));
        }
    }
}
