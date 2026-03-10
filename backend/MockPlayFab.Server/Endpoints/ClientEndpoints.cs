using MockPlayFab.CloudScript;
using MockPlayFab.CloudScript.Functions;
using MockPlayFab.Server.Infrastructure;
using MockPlayFab.Server.Storage;
using MockPlayFab.Server.TitleData;

namespace MockPlayFab.Server.Endpoints;

/// <summary>The PlayFab Client API calls the game uses. Names and shapes follow PlayFab's.</summary>
internal static class ClientEndpoints
{
    private const string PremiumPassClass = "premium_pass";

    public static void MapClientEndpoints(this WebApplication app)
    {
        var client = app.MapGroup("/Client");
        client.MapPost("/LoginWithCustomID", LoginWithCustomId);
        client.MapPost("/GetTitleData", GetTitleData);
        client.MapPost("/GetCatalogItems", GetCatalogItems);
        client.MapPost("/GetUserInventory", GetUserInventory);
        client.MapPost("/GetUserReadOnlyData", GetUserReadOnlyData);
        client.MapPost("/PurchaseItem", PurchaseItem);
    }

    private static async Task<IResult> LoginWithCustomId(LoginWithCustomIdRequest request, HttpContext http, PlayerRepository players)
    {
        if (string.IsNullOrWhiteSpace(request.CustomId))
            return PlayFabResults.InvalidParams("CustomId is required");

        var player = await players.FindOrCreateAsync(request.CustomId, request.CreateAccount);
        if (player is null)
            return PlayFabResults.Error(400, "AccountNotFound", 1001, "User not found");

        var (playFabId, newlyCreated) = player.Value;
        await players.RecordClientVersionAsync(playFabId, http.Request.GetRawClientVersion());
        var ticket = await players.CreateSessionAsync(playFabId);

        return PlayFabResults.Ok(new { SessionTicket = ticket, PlayFabId = playFabId, NewlyCreated = newlyCreated });
    }

    private static async Task<IResult> GetTitleData(KeysRequest? request, HttpContext http, PlayerRepository players, TitleDataStore titleData)
    {
        if (await http.GetPlayFabIdAsync(players) is null)
            return PlayFabResults.NotAuthenticated();

        var version = http.Request.GetClientVersion();
        var keys = request?.Keys is { Count: > 0 } requested ? requested : titleData.All.Keys.ToList();

        var data = new Dictionary<string, string>();
        foreach (var key in keys)
        {
            if (titleData.Get(key) is { } value)
                data[key] = TitleDataFilter.Apply(key, value, version);
        }

        return PlayFabResults.Ok(new { Data = data });
    }

    private static async Task<IResult> GetCatalogItems(GetCatalogItemsRequest? request, HttpContext http, PlayerRepository players, TitleDataStore titleData)
    {
        if (await http.GetPlayFabIdAsync(players) is null)
            return PlayFabResults.NotAuthenticated();

        return PlayFabResults.Ok(new { Catalog = titleData.Catalog });
    }

    private static async Task<IResult> GetUserInventory(HttpContext http, PlayerRepository players, EconomyRepository economy)
    {
        if (await http.GetPlayFabIdAsync(players) is not { } playFabId)
            return PlayFabResults.NotAuthenticated();

        var inventory = await economy.GetInventoryAsync(playFabId);
        var currencies = await economy.GetCurrenciesAsync(playFabId);
        return PlayFabResults.Ok(new { Inventory = inventory, VirtualCurrency = currencies });
    }

    private static async Task<IResult> GetUserReadOnlyData(KeysRequest? request, HttpContext http, PlayerRepository players, UserDataRepository userData)
    {
        if (await http.GetPlayFabIdAsync(players) is not { } playFabId)
            return PlayFabResults.NotAuthenticated();

        var entries = await userData.GetManyAsync(playFabId, request?.Keys);
        return PlayFabResults.Ok(new { Data = entries });
    }

    private static async Task<IResult> PurchaseItem(
        PurchaseItemRequest request, HttpContext http, PlayerRepository players,
        TitleDataStore titleData, EconomyRepository economy, IServerApi server)
    {
        if (await http.GetPlayFabIdAsync(players) is not { } playFabId)
            return PlayFabResults.NotAuthenticated();

        var item = titleData.FindItem(request.ItemId ?? "");
        if (item is null)
            return PlayFabResults.Error(400, "ItemNotFound", 1047, $"No catalog item {request.ItemId}");

        if (request.VirtualCurrency is null
            || !item.VirtualCurrencyPrices.TryGetValue(request.VirtualCurrency, out var price)
            || price != request.Price)
            return PlayFabResults.Error(400, "WrongPrice", 1081, "Price or currency doesn't match the catalog");

        if (!await economy.TrySubtractCurrencyAsync(playFabId, request.VirtualCurrency, price))
            return PlayFabResults.Error(400, "InsufficientFunds", 1059, "Not enough virtual currency");

        var instanceId = await economy.AddItemAsync(playFabId, item.ItemId, item.ItemClass, "purchase");

        // Season pass items unlock the premium track of the season they belong to.
        if (item.ItemClass == PremiumPassClass)
        {
            var (_, season) = await SeasonProgressStore.LoadActiveSeasonAsync(server);
            if (season.PremiumPassItemId == item.ItemId)
            {
                var progress = await SeasonProgressStore.LoadAsync(server, playFabId, season.SeasonId);
                progress.Premium = true;
                await SeasonProgressStore.SaveAsync(server, playFabId, progress);
            }
        }

        return PlayFabResults.Ok(new
        {
            Items = new[] { new InventoryItem(instanceId, item.ItemId, item.ItemClass) },
        });
    }
}
