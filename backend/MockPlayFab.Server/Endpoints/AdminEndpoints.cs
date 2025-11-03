using System.Text.Json;
using MockPlayFab.CloudScript;
using MockPlayFab.CloudScript.Functions;
using MockPlayFab.Server.Infrastructure;
using MockPlayFab.Server.Storage;
using MockPlayFab.Server.TitleData;

namespace MockPlayFab.Server.Endpoints;

/// <summary>Local stand-ins for the PlayFab Game Manager and the internal WebTools. Need X-Admin-Key.</summary>
internal static class AdminEndpoints
{
    private const string AdminKeyHeader = "X-Admin-Key";

    public static void MapAdminEndpoints(this WebApplication app)
    {
        var admin = app.MapGroup("/Admin").AddEndpointFilter(async (context, next) =>
        {
            var expected = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Admin:Key"];
            var actual = context.HttpContext.Request.Headers[AdminKeyHeader].ToString();
            if (string.IsNullOrEmpty(expected) || actual != expected)
                return PlayFabResults.Error(403, "NotAuthorized", 1089, "Missing or wrong admin key");
            return await next(context);
        });

        admin.MapPost("/ReloadTitleData", (TitleDataStore titleData) =>
        {
            titleData.Load();
            return PlayFabResults.Ok(new { Keys = titleData.All.Keys });
        });

        admin.MapPost("/SetTitleData", (SetTitleDataRequest request, TitleDataStore titleData) =>
        {
            titleData.Set(request.Key, request.Value);
            return PlayFabResults.Ok(new { });
        });

        admin.MapPost("/AddUserVirtualCurrency", async (AddVirtualCurrencyRequest request, EconomyRepository economy, PlayerRepository players) =>
        {
            if (await players.FindAsync(request.PlayFabId) is null)
                return AccountNotFound(request.PlayFabId);
            await economy.AddCurrencyAsync(request.PlayFabId, request.VirtualCurrency, request.Amount);
            return PlayFabResults.Ok(new { Balances = await economy.GetCurrenciesAsync(request.PlayFabId) });
        });

        admin.MapPost("/SetSeasonXp", async (SetSeasonXpRequest request, IServerApi server, PlayerRepository players) =>
        {
            if (await players.FindAsync(request.PlayFabId) is null)
                return AccountNotFound(request.PlayFabId);
            var (_, season) = await SeasonProgressStore.LoadActiveSeasonAsync(server);
            var progress = await SeasonProgressStore.LoadAsync(server, request.PlayFabId, season.SeasonId);
            progress.Xp = request.Xp;
            await SeasonProgressStore.SaveAsync(server, request.PlayFabId, progress);
            return PlayFabResults.Ok(new { progress.SeasonId, progress.Xp });
        });

        // Everything the backend knows about one player.
        admin.MapPost("/GetPlayer", async (GetPlayerRequest request, PlayerRepository players, EconomyRepository economy, UserDataRepository userData) =>
        {
            if (await players.FindAsync(request.PlayFabId) is not { } player)
                return AccountNotFound(request.PlayFabId);

            var data = await userData.GetManyAsync(request.PlayFabId, null);
            return PlayFabResults.Ok(new
            {
                request.PlayFabId,
                player.CustomId,
                player.CreatedAt,
                VirtualCurrency = await economy.GetCurrenciesAsync(request.PlayFabId),
                Inventory = (await economy.GetInventoryAsync(request.PlayFabId)).Select(i => new { i.ItemId, i.ItemClass }),
                ReadOnlyData = data.ToDictionary(kv => kv.Key, kv => JsonDocument.Parse(kv.Value.Value).RootElement),
            });
        });
    }

    private static IResult AccountNotFound(string playFabId) =>
        PlayFabResults.Error(404, "AccountNotFound", 1001, $"No player with PlayFabId {playFabId}");
}
