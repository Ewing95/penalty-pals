using PenaltyPals.Backend;
using PenaltyPals.Services;

namespace PenaltyPals.App
{
    /// <summary>Global access to the game services. Filled by AppRoot on startup.</summary>
    public static class AppServices
    {
        public static BackendClient Backend;
        public static CloudScriptClient CloudScript;
        public static TitleDataService TitleData;
        public static CatalogService Catalog;
        public static InventoryService Inventory;
        public static SeasonPassService SeasonPass;
        public static StoreService Store;
        public static EventService Events;
        public static IconService Icons;
    }
}
