using MockPlayFab.CloudScript.Models;

namespace MockPlayFab.CloudScript;

/// <summary>
/// The subset of the PlayFab Server API that CloudScript functions are allowed to call.
/// Implemented by MockPlayFab.Server.
/// </summary>
public interface IServerApi
{
    Task<T?> GetTitleDataAsync<T>(string key);

    Task<CatalogItem?> GetCatalogItemAsync(string itemId);

    Task<T?> GetUserReadOnlyDataAsync<T>(string playFabId, string key);

    Task UpdateUserReadOnlyDataAsync<T>(string playFabId, string key, T value);

    Task GrantRewardsAsync(string playFabId, IReadOnlyList<Reward> rewards, string source);

    Task<bool> SubtractUserVirtualCurrencyAsync(string playFabId, string currencyCode, int amount);

    /// <summary>
    /// Records a claim in the ledger. Returns null when the claim is new, or the grants JSON
    /// stored by the first claim when the key already exists.
    /// </summary>
    Task<string?> TryRecordClaimAsync(string playFabId, string claimKey, string grantsJson);
}
