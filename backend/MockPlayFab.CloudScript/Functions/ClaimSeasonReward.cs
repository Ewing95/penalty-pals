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

        await EnsureGrantableAsync(server, rewards);

        // Record the claim before granting. The ledger insert is atomic, so when the client retries (or the player
        // taps twice) while the first request is still granting (4-7 s on launch days, longer than the client's 5 s
        // timeout), the second request stops here instead of granting again. Every live client retries, so this
        // can't be fixed on the client. The `Claimed` check above still covers claims made before the ledger existed.
        var source = $"season:{season.SeasonId}:{claimKey}";
        var grantsJson = JsonSerializer.Serialize(rewards, Json.Options);
        if (await server.TryRecordClaimAsync(context.PlayFabId, source, grantsJson) is not null)
            return Result("already_claimed", request, []);

        await server.GrantRewardsAsync(context.PlayFabId, rewards, source);

        // Reload before saving: the grant can take seconds, and XP or the premium pass may have changed meanwhile.
        // Saving the copy loaded before the grant would wipe those changes.
        progress = await SeasonProgressStore.LoadAsync(server, context.PlayFabId, season.SeasonId);
        if (!progress.Claimed.Contains(claimKey))
            progress.Claimed.Add(claimKey);
        await SeasonProgressStore.SaveAsync(server, context.PlayFabId, progress);

        return Result("granted", request, rewards);
    }

    // Once the claim is in the ledger it can't be claimed again, so anything that would make the grant fail has to
    // be caught first. A content mistake (an item missing from the catalog) becomes a handled error instead of a
    // lost reward and a 500.
    private static async Task EnsureGrantableAsync(IServerApi server, IReadOnlyList<Reward> rewards)
    {
        foreach (var reward in rewards.Where(r => !RewardTypes.IsCurrency(r.Type)))
        {
            if (await server.GetCatalogItemAsync(reward.ItemId ?? "") is null)
                throw new CloudScriptError("reward_unavailable", $"{reward.Type} reward references unknown item '{reward.ItemId}'");
        }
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
