using System.Text.Json;

namespace MockPlayFab.CloudScript.Functions;

// Takes the gems and unlocks the premium track of the active season (2.5).
public sealed class UnlockPremiumPass : ICloudScriptFunction
{
    private const string GemsCode = "GM";

    public string Name => "UnlockPremiumPass";

    public async Task<object?> ExecuteAsync(CloudScriptContext context, JsonElement? args)
    {
        var server = context.Server;
        var (_, season) = await SeasonProgressStore.LoadActiveSeasonAsync(server);
        var progress = await SeasonProgressStore.LoadAsync(server, context.PlayFabId, season.SeasonId);

        if (progress.Premium)
            return new { status = "already_unlocked", seasonId = season.SeasonId };

        var pass = await server.GetCatalogItemAsync(season.PremiumPassItemId)
            ?? throw new CloudScriptError("pass_missing", $"Catalog has no item {season.PremiumPassItemId}");
        var price = pass.VirtualCurrencyPrices.GetValueOrDefault(GemsCode);

        if (!await server.SubtractUserVirtualCurrencyAsync(context.PlayFabId, GemsCode, price))
            throw new CloudScriptError("insufficient_funds", "Not enough gems");

        progress.Premium = true;
        await SeasonProgressStore.SaveAsync(server, context.PlayFabId, progress);

        return new { status = "unlocked", seasonId = season.SeasonId };
    }
}
