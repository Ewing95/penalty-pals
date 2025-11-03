using System.Text.Json;
using MockPlayFab.CloudScript.Models;

namespace MockPlayFab.CloudScript.Functions;

public sealed class ClaimSeasonReward : ICloudScriptFunction
{
    public string Name => "ClaimSeasonReward";

    public sealed class Arguments
    {
        public string SeasonId { get; set; } = "";
        public int Tier { get; set; }
        public string Track { get; set; } = "free";
    }

    public async Task<object?> ExecuteAsync(CloudScriptContext context, JsonElement? args)
    {
        var request = Args.Parse<Arguments>(args);
        var server = context.Server;
        var (_, season) = await SeasonProgressStore.LoadActiveSeasonAsync(server);

        if (request.SeasonId != season.SeasonId)
            throw new CloudScriptError("season_not_active", $"Season {request.SeasonId} is not active");

        var tier = season.Tiers.FirstOrDefault(t => t.Tier == request.Tier)
            ?? throw new CloudScriptError("tier_missing", $"Season {season.SeasonId} has no tier {request.Tier}");

        var rewards = request.Track switch
        {
            "free" => tier.Free,
            "premium" => tier.Premium,
            _ => throw new CloudScriptError("invalid_track", $"Unknown track '{request.Track}'"),
        };

        var progress = await SeasonProgressStore.LoadAsync(server, context.PlayFabId, season.SeasonId);
        var claimKey = $"{request.Track}:{request.Tier}";

        if (progress.Claimed.Contains(claimKey))
            return Result("already_claimed", request, []);

        if (progress.Xp < season.XpRequiredFor(request.Tier))
            throw new CloudScriptError("tier_locked", $"Tier {request.Tier} needs {season.XpRequiredFor(request.Tier)} XP");

        if (request.Track == "premium" && !progress.Premium)
            throw new CloudScriptError("premium_required", "The premium track needs the season pass");

        await server.GrantRewardsAsync(context.PlayFabId, rewards, $"season:{season.SeasonId}:{claimKey}");

        progress.Claimed.Add(claimKey);
        await SeasonProgressStore.SaveAsync(server, context.PlayFabId, progress);

        return Result("granted", request, rewards);
    }

    private static object Result(string status, Arguments request, IReadOnlyList<Reward> granted) => new
    {
        status,
        seasonId = request.SeasonId,
        tier = request.Tier,
        track = request.Track,
        granted,
    };
}
