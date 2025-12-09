namespace PenaltyPals.Backend
{
    public static class BackendConfig
    {
        // The local MockPlayFab server. Production builds point at PlayFab instead.
        public const string BaseUrl = "http://localhost:5080";
        public const string TitleId = "PNLTY";
        public const int TimeoutSeconds = 5;
    }
}
