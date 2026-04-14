using PenaltyPals.App;
using PenaltyPals.Data;
using UnityEngine;

namespace PenaltyPals.UI.Screens
{
    public class EventsScreen : GameScreen
    {
        private RectTransform _list;
        private bool _disposed;

        public override void Build(RectTransform root)
        {
            var column = UIFactory.Column(root, "Column");
            UIFactory.Label(column, "Events", 72, UIFactory.Accent);
            UIFactory.Label(column, "Win matches to complete events.", 40, UIFactory.Muted);
            _list = UIFactory.ScrollList(column, "Events");
            UIFactory.Button(column, "Back", () => Router.Show(ScreenId.Home), 120);

            AppServices.Events.Refresh(() =>
            {
                if (_disposed)
                    return;
                foreach (var ev in AppServices.Events.Events)
                    AddEventRow(ev);
            });
        }

        public override void Dispose() => _disposed = true;

        private void AddEventRow(EventDefinition ev)
        {
            var wins = Mathf.Min(AppServices.Events.WinsFor(ev.EventId), ev.GoalWins);
            var row = UIFactory.Row(_list, ev.EventId, 130);
            UIFactory.Label(row, ev.Name + "  " + wins + "/" + ev.GoalWins, 40);

            if (wins >= ev.GoalWins)
                UIFactory.Button(row, "Claim", () => Claim(ev), 110);
            else
                UIFactory.Label(row, RewardPresenter.Describe(ev.Rewards[0]), 34, UIFactory.Muted);
        }

        private void Claim(EventDefinition ev)
        {
            AppServices.Events.Claim(ev.EventId, granted =>
            {
                AppServices.Inventory.Refresh();
                Popups.ShowRewards(ev.Name, granted);
            }, reason => Popups.Toast("Couldn't claim (" + reason + ")."));
        }
    }
}
