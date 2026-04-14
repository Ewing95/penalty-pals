using System.Collections.Generic;
using PenaltyPals.UI.Screens;
using UnityEngine;

namespace PenaltyPals.UI
{
    public enum ScreenId
    {
        Loading,
        Home,
        Match,
        SeasonPass,
        Shop,
        Events,
    }

    public abstract class GameScreen
    {
        protected ScreenRouter Router { get; private set; }

        public void Attach(ScreenRouter router) => Router = router;

        public abstract void Build(RectTransform root);

        public virtual void Dispose()
        {
        }
    }

    /// <summary>One screen at a time. Showing a screen destroys the previous one and builds the new one from scratch.</summary>
    public class ScreenRouter
    {
        private readonly Transform _parent;
        private readonly Dictionary<ScreenId, System.Func<GameScreen>> _factories = new Dictionary<ScreenId, System.Func<GameScreen>>
        {
            { ScreenId.Loading, () => new LoadingScreen() },
            { ScreenId.Home, () => new HomeScreen() },
            { ScreenId.Match, () => new MatchScreen() },
            { ScreenId.SeasonPass, () => new SeasonPassScreen() },
            { ScreenId.Shop, () => new ShopScreen() },
            { ScreenId.Events, () => new EventsScreen() },
        };

        private GameScreen _current;
        private GameObject _currentRoot;

        public ScreenRouter(Transform parent)
        {
            _parent = parent;
        }

        public void Show(ScreenId id)
        {
            _current?.Dispose();
            if (_currentRoot != null)
                Object.Destroy(_currentRoot);

            var root = UIFactory.FullScreen(_parent, "Screen: " + id, UIFactory.Background);
            root.SetAsFirstSibling();
            _current = _factories[id]();
            _current.Attach(this);
            _current.Build(root);
            _currentRoot = root.gameObject;
        }
    }
}
