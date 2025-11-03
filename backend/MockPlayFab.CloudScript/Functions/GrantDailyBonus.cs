using System.Text.Json;
using MockPlayFab.CloudScript.Models;

namespace MockPlayFab.CloudScript.Functions;

public sealed class GrantDailyBonus : ICloudScriptFunction
{
    private const string Key = "daily_bonus";
    private const int BonusCoins = 50;

    public string Name => "GrantDailyBonus";

    private sealed class DailyBonusState
    {
        public string LastClaimedOn { get; set; } = "";
    }

    public async Task<object?> ExecuteAsync(CloudScriptContext context, JsonElement? args)
    {
        var server = context.Server;
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var state = await server.GetUserReadOnlyDataAsync<DailyBonusState>(context.PlayFabId, Key) ?? new DailyBonusState();

        if (state.LastClaimedOn == today)
            return new { status = "already_claimed", granted = Array.Empty<Reward>() };

        var rewards = new List<Reward> { new() { Type = RewardTypes.Coins, Amount = BonusCoins } };
        await server.GrantRewardsAsync(context.PlayFabId, rewards, "daily_bonus");
        await server.UpdateUserReadOnlyDataAsync(context.PlayFabId, Key, new DailyBonusState { LastClaimedOn = today });

        return new { status = "granted", granted = rewards };
    }
}
