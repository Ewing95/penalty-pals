using System.Linq;
using PenaltyPals.App;
using PenaltyPals.Data;
using PenaltyPals.Services;
using UnityEngine;

namespace PenaltyPals.UI.Screens
{
    public class ShopScreen : GameScreen
    {
        private static readonly string[] ShopClasses = { "kit", "ballskin" };

        public override void Build(RectTransform root)
        {
            var column = UIFactory.Column(root, "Column");
            UIFactory.Label(column, "Shop", 72, UIFactory.Accent);
            UIFactory.Label(column, AppServices.Inventory.Coins + " coins   " + AppServices.Inventory.Gems + " gems", 44, UIFactory.Muted);

            var list = UIFactory.ScrollList(column, "Items");
            var forSale = AppServices.Catalog.Items
                .Where(i => ShopClasses.Contains(i.ItemClass) && i.VirtualCurrencyPrices.Count > 0)
                .OrderBy(i => i.ItemClass);
            foreach (var item in forSale)
                AddItemRow(list, item);

            UIFactory.Button(column, "Back", () => Router.Show(ScreenId.Home), 120);
        }

        private void AddItemRow(RectTransform list, CatalogItem item)
        {
            var row = UIFactory.Row(list, item.ItemId, 130);
            UIFactory.Label(row, item.DisplayName, 40);

            if (AppServices.Inventory.OwnedItemIds.Contains(item.ItemId))
            {
                UIFactory.Label(row, "Owned", 36, UIFactory.Muted);
                return;
            }

            var currency = item.VirtualCurrencyPrices.ContainsKey("CO") ? "CO" : "GM";
            var label = item.VirtualCurrencyPrices[currency] + (currency == "CO" ? " coins" : " gems");
            UIFactory.Button(row, label, () => Buy(item, currency), 110);
        }

        private void Buy(CatalogItem item, string currency)
        {
            LegacyStoreManager.Instance.Purchase(item.ItemId, currency, item.VirtualCurrencyPrices[currency],
                () => Router.Show(ScreenId.Shop),
                reason => Popups.Toast(reason == "InsufficientFunds" ? "Not enough currency." : "Purchase failed (" + reason + ")."));
        }
    }
}
