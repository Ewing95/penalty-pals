using PenaltyPals.Backend;
using PenaltyPals.Services;
using PenaltyPals.UI;
using UnityEngine;

namespace PenaltyPals.App
{
    /// <summary>Entry point. Lives on the "App" object in Main.unity.</summary>
    public class AppRoot : MonoBehaviour
    {
        private ScreenRouter _router;

        private void Start()
        {
            Log.Info("Penalty Pals " + AppVersion.Current);
            Application.targetFrameRate = 60;

            var canvas = UIFactory.CreateCanvas("Canvas");
            Popups.Init(canvas.transform);
            _router = new ScreenRouter(canvas.transform);

            var backend = gameObject.AddComponent<BackendClient>();
            AppServices.Backend = backend;
            AppServices.CloudScript = new CloudScriptClient(backend);
            AppServices.TitleData = new TitleDataService(backend);
            AppServices.Catalog = new CatalogService(backend);
            AppServices.Inventory = new InventoryService(backend);
            AppServices.SeasonPass = new SeasonPassService(backend, AppServices.CloudScript);
            AppServices.Store = new StoreService(backend);
            AppServices.Events = new EventService(backend, AppServices.CloudScript);
            LegacyStoreManager.Instance.Backend = backend;

            _router.Show(ScreenId.Loading);
            Boot();
        }

        private void Boot()
        {
            new LoginService(AppServices.Backend).Login(() =>
                AppServices.TitleData.Load(() =>
                {
                    if (ForceUpdateCheck.IsRequired(AppServices.TitleData.Config))
                    {
                        Popups.ShowForceUpdate();
                        return;
                    }

                    AppServices.Catalog.Load(() =>
                        AppServices.Inventory.Refresh(() =>
                            AppServices.SeasonPass.Refresh(() =>
                                _router.Show(ScreenId.Home))));
                }));
        }
    }
}
