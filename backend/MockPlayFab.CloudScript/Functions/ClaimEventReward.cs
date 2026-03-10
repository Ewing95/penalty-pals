using System.Text.Json;
using MockPlayFab.CloudScript.Models;
using MockPlayFab.CloudScript.Versioning;

namespace MockPlayFab.CloudScript.Functions;

public sealed class ClaimEventReward : ICloudScriptFunction
{
    public string Name => "ClaimEventReward";

    public sealed class Arguments
    {
        public string EventId { get; set; } = "";
    }

    public async Task<object?> ExecuteAsync(CloudScriptContext context, JsonElement? args)
    {
        var request = Args.Parse<Arguments>(args);
        var server = context.Server;

        var events = await server.GetTitleDataAsync<List<EventDefinition>>(TitleDataKeys.Events) ?? [];
        var ev = events.FirstOrDefault(e => e.EventId == request.EventId);
        if (ev is null || !VersionGate.IsSupported(context.ClientVersion, ev.MinClientVersion))
            throw new CloudScriptError("event_missing", $"Event {request.EventId} is not available");

        var progress = await server.GetUserReadOnlyDataAsync<EventProgress>(context.PlayFabId, EventProgress.Key)
            ?? new EventProgress();
        if (progress.Wins.GetValueOrDefault(ev.EventId) < ev.GoalWins)
            throw new CloudScriptError("event_goal_not_reached", $"Event {ev.EventId} needs {ev.GoalWins} wins");

        // Ledger first: a retried request gets the original grants back instead of a second grant.
        var grantsJson = JsonSerializer.Serialize(ev.Rewards, Json.Options);
        var existing = await server.TryRecordClaimAsync(context.PlayFabId, $"event:{ev.EventId}", grantsJson);
        if (existing is not null)
        {
            var original = JsonSerializer.Deserialize<List<Reward>>(existing, Json.Options) ?? [];
            return new { status = "granted", eventId = ev.EventId, granted = original };
        }

        await server.GrantRewardsAsync(context.PlayFabId, ev.Rewards, $"event:{ev.EventId}");
        return new { status = "granted", eventId = ev.EventId, granted = ev.Rewards };
    }
}
