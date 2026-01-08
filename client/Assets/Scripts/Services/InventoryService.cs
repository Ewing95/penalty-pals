using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PenaltyPals.Backend;

namespace PenaltyPals.Services
{
    public class InventoryService
    {
        private readonly BackendClient _backend;

        public InventoryService(BackendClient backend)
        {
            _backend = backend;
        }

        public int Coins { get; private set; }
        public int Gems { get; private set; }
        public HashSet<string> OwnedItemIds { get; } = new HashSet<string>();

        public event Action Changed;

        public void Refresh(Action onDone = null)
        {
            _backend.Post("/Client/GetUserInventory", new { }, data =>
            {
                Coins = (int?)data["VirtualCurrency"]?["CO"] ?? 0;
                Gems = (int?)data["VirtualCurrency"]?["GM"] ?? 0;
                OwnedItemIds.Clear();
                foreach (JToken item in data["Inventory"])
                    OwnedItemIds.Add((string)item["ItemId"]);

                Changed?.Invoke();
                onDone?.Invoke();
            }, error => onDone?.Invoke());
        }
    }
}
