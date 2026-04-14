using PenaltyPals.App;
using UnityEngine;
using UnityEngine.UI;

namespace PenaltyPals.UI.Screens
{
    public class HomeScreen : GameScreen
    {
        private Text _wallet;

        public override void Build(RectTransform root)
        {
            var column = UIFactory.Column(root, "Column", 32);
            UIFactory.Label(column, "PENALTY PALS", 96, UIFactory.Accent);
            _wallet = UIFactory.Label(column, "", 44, UIFactory.Muted);
            UIFactory.Label(column, AppServices.TitleData.ActiveSeason.Name, 52);

            UIFactory.Button(column, "Play", () => Router.Show(ScreenId.Match), 200);
            UIFactory.Button(column, "Season Pass", () => Router.Show(ScreenId.SeasonPass));
            UIFactory.Button(column, "Shop", () => Router.Show(ScreenId.Shop));
            if (AppServices.TitleData.Config.eventsEnabled)
                UIFactory.Button(column, "Events", () => Router.Show(ScreenId.Events));

            UIFactory.Label(column, "v" + AppVersion.Current, 32, UIFactory.Muted);

            AppServices.Inventory.Changed += UpdateWallet;
            UpdateWallet();
        }

        public override void Dispose() => AppServices.Inventory.Changed -= UpdateWallet;

        private void UpdateWallet() =>
            _wallet.text = AppServices.Inventory.Coins + " coins   " + AppServices.Inventory.Gems + " gems";
    }
}
