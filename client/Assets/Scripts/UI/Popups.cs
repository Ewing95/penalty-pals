using System.Collections.Generic;
using PenaltyPals.Data;
using UnityEngine;

namespace PenaltyPals.UI
{
    public static class Popups
    {
        private static Transform _root;

        public static void Init(Transform root) => _root = root;

        /// <summary>Covers the whole screen and can't be dismissed. Only for states the game can't recover from.</summary>
        public static void ShowBlockingError(string message)
        {
            var overlay = Overlay("BlockingError");
            UIFactory.Label(overlay, "Connection error", 64, UIFactory.Accent);
            UIFactory.Label(overlay, message, 44);
        }

        public static void ShowForceUpdate()
        {
            var overlay = Overlay("ForceUpdate");
            UIFactory.Label(overlay, "Update required", 64, UIFactory.Accent);
            UIFactory.Label(overlay, "A new version of Penalty Pals is available. Please update to keep playing.", 44);
            UIFactory.Button(overlay, "Update", () => Application.OpenURL("https://example.com/penalty-pals/store"));
        }

        public static void ShowRewards(string title, IList<Reward> rewards)
        {
            var overlay = Overlay("Rewards");
            UIFactory.Label(overlay, title, 64, UIFactory.Accent);
            foreach (var reward in rewards)
                UIFactory.Label(overlay, RewardPresenter.Describe(reward), 48);
            UIFactory.Button(overlay, "Nice!", () => Object.Destroy(overlay.parent.gameObject));
        }

        public static void Toast(string message)
        {
            var overlay = Overlay("Toast");
            UIFactory.Label(overlay, message, 48);
            UIFactory.Button(overlay, "OK", () => Object.Destroy(overlay.parent.gameObject));
        }

        private static RectTransform Overlay(string name)
        {
            var background = UIFactory.FullScreen(_root, "Popup: " + name, new Color(0, 0, 0, 0.85f));
            background.SetAsLastSibling();
            var column = UIFactory.Column(background, "Content", 32, 96);
            column.GetComponent<UnityEngine.UI.VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            return column;
        }
    }
}
