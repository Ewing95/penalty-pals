using UnityEngine;

namespace PenaltyPals.UI.Screens
{
    public class LoadingScreen : GameScreen
    {
        public override void Build(RectTransform root)
        {
            var column = UIFactory.Column(root, "Column");
            UIFactory.Label(column, "PENALTY PALS", 96, UIFactory.Accent);
            UIFactory.Label(column, "Loading...", 48, UIFactory.Muted);
        }
    }
}
