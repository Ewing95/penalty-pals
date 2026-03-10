using System.Text.Json;
using MockPlayFab.CloudScript.Models;
using MockPlayFab.CloudScript.Versioning;

namespace MockPlayFab.CloudScript.Functions;

public sealed class ReportMatchResult : ICloudScriptFunction
{
    private const int XpForWin = 30;
    private const int XpForLoss = 10;

    public string Name => "ReportMatchResult";

    public sealed class Arguments
    {
        public bool Won { get; set; }
        public int GoalsScored { get; set; }
        public int GoalsConceded { get; set; }
    }

    public async Task<object?> ExecuteAsync(CloudScriptContext context, JsonElement? args)
    {
        var request = Args.Parse<Arguments>(args);
        var server = context.Server;
        var (config, season) = await SeasonProgressStore.LoadActiveSeasonAsync(server);

        // No validation of the score: the match is played on the client. Accepted risk since 2.0.
        var progress = await SeasonProgressStore.LoadAsync(server, context.PlayFabId, season.SeasonId);
        progress.Xp += request.Won ? XpForWin : XpForLoss;
        await SeasonProgressStore.SaveAsync(server, context.PlayFabId, progress);

        if (request.Won && config.EventsEnabled)
        {
            var events = await server.GetTitleDataAsync<List<EventDefinition>>(TitleDataKeys.Events) ?? [];
            var eventProgress = await server.GetUserReadOnlyDataAsync<EventProgress>(context.PlayFabId, EventProgress.Key)
                ?? new EventProgress();

            foreach (var ev in events.Where(e => VersionGate.IsSupported(context.ClientVersion, e.MinClientVersion)))
                eventProgress.Wins[ev.EventId] = eventProgress.Wins.GetValueOrDefault(ev.EventId) + 1;

            await server.UpdateUserReadOnlyDataAsync(context.PlayFabId, EventProgress.Key, eventProgress);
        }

        return new { seasonId = season.SeasonId, seasonXp = progress.Xp };
    }
}
