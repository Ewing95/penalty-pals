using System.Text.Json;

namespace MockPlayFab.Server.Endpoints;

internal sealed record LoginWithCustomIdRequest(string? CustomId, bool CreateAccount, string? TitleId);

internal sealed record KeysRequest(List<string>? Keys);

internal sealed record GetCatalogItemsRequest(string? CatalogVersion);

internal sealed record PurchaseItemRequest(string? ItemId, string? VirtualCurrency, int Price, string? CatalogVersion);

internal sealed record GetContentDownloadUrlRequest(string? Key, string? HttpMethod, bool? ThruCDN);

internal sealed record ExecuteCloudScriptRequest(string? FunctionName, JsonElement? FunctionParameter, bool GeneratePlayStreamEvent);

internal sealed record SetTitleDataRequest(string Key, string Value);

internal sealed record AddVirtualCurrencyRequest(string PlayFabId, string VirtualCurrency, int Amount);

internal sealed record SetSeasonXpRequest(string PlayFabId, int Xp);

internal sealed record GetPlayerRequest(string PlayFabId);
