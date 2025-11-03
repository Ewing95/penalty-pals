using MockPlayFab.CloudScript.Models;

namespace MockPlayFab.CloudScript.Functions;

public static class SeasonProgressStore
{
    public const string Key = "season_progress";

    public static async Task<SeasonProgress> LoadAsync(IServerApi server, string playFabId, string seasonId)
    {
        var progress = await server.GetUserReadOnlyDataAsync<SeasonProgress>(playFabId, Key);

        // Progress from an earlier season is dropped the first time the player touches the new one.
        if (progress is null || progress.SeasonId != seasonId)
            return new SeasonProgress { SeasonId = seasonId };

        return progress;
    }

    public static Task SaveAsync(IServerApi server, string playFabId, SeasonProgress progress) =>
        server.UpdateUserReadOnlyDataAsync(playFabId, Key, progress);

    public static async Task<(TitleConfig Config, SeasonDefinition Season)> LoadActiveSeasonAsync(IServerApi server)
    {
        var config = await server.GetTitleDataAsync<TitleConfig>(TitleDataKeys.Config)
            ?? throw new CloudScriptError("config_missing", "Title config is missing");
        var season = await server.GetTitleDataAsync<SeasonDefinition>(config.ActiveSeasonId)
            ?? throw new CloudScriptError("season_missing", $"No title data for season {config.ActiveSeasonId}");
        return (config, season);
    }
}
