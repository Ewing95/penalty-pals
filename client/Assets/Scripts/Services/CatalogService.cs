using System;
using System.Collections.Generic;
using System.Linq;
using PenaltyPals.Backend;
using PenaltyPals.Data;
using PenaltyPals.UI;

namespace PenaltyPals.Services
{
    public class CatalogService
    {
        private readonly BackendClient _backend;
        private Dictionary<string, CatalogItem> _items = new Dictionary<string, CatalogItem>();

        public CatalogService(BackendClient backend)
        {
            _backend = backend;
        }

        public IEnumerable<CatalogItem> Items => _items.Values;

        public void Load(Action onDone)
        {
            _backend.Post("/Client/GetCatalogItems", new { CatalogVersion = "main" }, data =>
            {
                _items = data["Catalog"].ToObject<List<CatalogItem>>().ToDictionary(i => i.ItemId);
                onDone();
            }, error => Popups.ShowBlockingError("Couldn't load the game. Please restart."));
        }

        public CatalogItem Find(string itemId) =>
            itemId != null && _items.TryGetValue(itemId, out var item) ? item : null;

        public string DisplayName(string itemId) => Find(itemId)?.DisplayName ?? itemId;
    }
}
