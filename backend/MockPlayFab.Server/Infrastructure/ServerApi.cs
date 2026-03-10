using System.Text.Json;
using MockPlayFab.CloudScript;
using MockPlayFab.CloudScript.Models;
using MockPlayFab.Server.Storage;
using MockPlayFab.Server.TitleData;

namespace MockPlayFab.Server.Infrastructure;

internal sealed class ServerApi(
    TitleDataStore titleData,
    UserDataRepository userData,
    EconomyRepository economy,
    ClaimLedger ledger,
    MockLatency latency) : IServerApi
{
    public Task<T?> GetTitleDataAsync<T>(string key)
    {
        var raw = titleData.Get(key);
        return Task.FromResult(raw is null ? default : JsonSerializer.Deserialize<T>(raw, Json.Options));
    }

    public Task<CatalogItem?> GetCatalogItemAsync(string itemId) => Task.FromResult(titleData.FindItem(itemId));

    public async Task<T?> GetUserReadOnlyDataAsync<T>(string playFabId, string key)
    {
        var entry = await userData.GetAsync(playFabId, key);
        return entry is null ? default : JsonSerializer.Deserialize<T>(entry.Value, Json.Options);
    }

    public Task UpdateUserReadOnlyDataAsync<T>(string playFabId, string key, T value) =>
        userData.SetAsync(playFabId, key, JsonSerializer.Serialize(value, Json.Options));

    public async Task GrantRewardsAsync(string playFabId, IReadOnlyList<Reward> rewards, string source)
    {
        await latency.BeforeGrantAsync();

        foreach (var reward in rewards)
        {
            if (RewardTypes.IsCurrency(reward.Type))
            {
                await economy.AddCurrencyAsync(playFabId, RewardTypes.CurrencyCode(reward.Type), reward.Amount);
                continue;
            }

            var item = titleData.FindItem(reward.ItemId ?? "")
                ?? throw new InvalidOperationException($"{reward.Type} reward references unknown item '{reward.ItemId}'");
            await economy.AddItemAsync(playFabId, item.ItemId, item.ItemClass, source);
        }
    }

    public Task<bool> SubtractUserVirtualCurrencyAsync(string playFabId, string currencyCode, int amount) =>
        economy.TrySubtractCurrencyAsync(playFabId, currencyCode, amount);

    public Task<string?> TryRecordClaimAsync(string playFabId, string claimKey, string grantsJson) =>
        ledger.TryRecordAsync(playFabId, claimKey, grantsJson);
}
