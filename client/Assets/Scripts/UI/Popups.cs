using System.Collections.Generic;
using PenaltyPals.App;
using PenaltyPals.Data;
using UnityEngine;
using UnityEngine.UI;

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

        /// <param name="iconKey">Optional CDN key of a bundle icon. The rewards are always listed, icon or not.</param>
        public static void ShowRewards(string title, IList<Reward> rewards, string iconKey = null)
        {
            var overlay = Overlay("Rewards");
            if (!string.IsNullOrEmpty(iconKey))
                AddIcon(overlay, iconKey, 256);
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

        // The icon arrives from the CDN a moment later. If it can't be loaded, its space is removed and the popup
        // looks exactly like a popup without an icon.
        private static void AddIcon(Transform parent, string key, float size)
        {
            var slot = UIFactory.Rect(parent, "Icon");
            slot.gameObject.AddComponent<LayoutElement>().preferredHeight = size;
            var image = UIFactory.Rect(slot, "Image").gameObject.AddComponent<RawImage>();
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            image.rectTransform.sizeDelta = new Vector2(size, size);
            image.enabled = false;

            if (AppServices.Icons == null)
            {
                Object.Destroy(slot.gameObject);
                return;
            }
            AppServices.Icons.Load(key, texture =>
            {
                if (slot == null)
                    return; // the popup was closed before the icon arrived
                if (texture == null)
                {
                    Object.Destroy(slot.gameObject);
                    return;
                }
                image.texture = texture;
                image.enabled = true;
            });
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
