using PenaltyPals.App;
using PenaltyPals.Game;
using UnityEngine;
using UnityEngine.UI;

namespace PenaltyPals.UI.Screens
{
    public class MatchScreen : GameScreen
    {
        private readonly PenaltyMatch _match = new PenaltyMatch(new System.Random());
        private Text _score;
        private Text _commentary;
        private RectTransform _aimRow;

        public override void Build(RectTransform root)
        {
            var column = UIFactory.Column(root, "Column", 40);
            _score = UIFactory.Label(column, "", 72, UIFactory.Accent);
            _commentary = UIFactory.Label(column, "Pick a corner!", 52);

            var goal = UIFactory.Rect(column, "Goal");
            goal.gameObject.AddComponent<Image>().color = UIFactory.Pitch;
            goal.gameObject.AddComponent<LayoutElement>().preferredHeight = 600;

            _aimRow = UIFactory.Row(column, "Aim", 220);
            UIFactory.Button(_aimRow, "Left", () => Shoot(ShotDirection.Left), 220);
            UIFactory.Button(_aimRow, "Center", () => Shoot(ShotDirection.Center), 220);
            UIFactory.Button(_aimRow, "Right", () => Shoot(ShotDirection.Right), 220);

            UpdateScore();
        }

        private void Shoot(ShotDirection aim)
        {
            if (_match.IsOver)
                return;

            var result = _match.Shoot(aim);
            _commentary.text = result.IsGoal
                ? "GOAL! The keeper went " + result.KeeperDive.ToString().ToLower() + "."
                : "Saved! The keeper guessed " + result.KeeperDive.ToString().ToLower() + ".";
            UpdateScore();

            if (_match.IsOver)
                Finish();
        }

        private void UpdateScore() =>
            _score.text = _match.Goals + " goals   " + _match.ShotsTaken + "/" + PenaltyMatch.ShotsPerMatch + " shots";

        private void Finish()
        {
            _aimRow.gameObject.SetActive(false);
            var args = new { won = _match.Won, goalsScored = _match.Goals, goalsConceded = _match.ShotsTaken - _match.Goals };
            AppServices.CloudScript.Execute("ReportMatchResult", args, result =>
            {
                var xp = (int?)result["seasonXp"] ?? 0;
                AppServices.SeasonPass.Progress.Xp = xp;
                Popups.Toast((_match.Won ? "You win!" : "You lose.") + " Season XP: " + xp);
                Router.Show(ScreenId.Home);
            }, error =>
            {
                Popups.Toast("Couldn't save the match result.");
                Router.Show(ScreenId.Home);
            });
        }
    }
}
