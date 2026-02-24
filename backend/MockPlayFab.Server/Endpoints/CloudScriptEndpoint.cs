using System.Diagnostics;
using System.Text.Json;
using MockPlayFab.CloudScript;
using MockPlayFab.Server.Infrastructure;
using MockPlayFab.Server.Storage;

namespace MockPlayFab.Server.Endpoints;

internal static class CloudScriptEndpoint
{
    public static void MapCloudScriptEndpoint(this WebApplication app) =>
        app.MapPost("/Client/ExecuteCloudScript", ExecuteCloudScript);

    private static async Task<IResult> ExecuteCloudScript(
        ExecuteCloudScriptRequest request, HttpContext http, PlayerRepository players,
        CloudScriptRegistry registry, IServerApi server)
    {
        if (await http.GetPlayFabIdAsync(players) is not { } playFabId)
            return PlayFabResults.NotAuthenticated();

        var function = registry.Find(request.FunctionName ?? "");
        if (function is null)
        {
            return PlayFabResults.Ok(new
            {
                FunctionName = request.FunctionName,
                Error = new { Error = "CloudScriptNotFound", Message = $"No function named '{request.FunctionName}'" },
            });
        }

        var context = new CloudScriptContext
        {
            PlayFabId = playFabId,
            ClientVersion = http.Request.GetClientVersion(),
            Server = server,
        };

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var result = await function.ExecuteAsync(context, request.FunctionParameter);
            return PlayFabResults.Ok(new
            {
                FunctionName = function.Name,
                FunctionResult = result is null ? (JsonElement?)null : JsonSerializer.SerializeToElement(result, Json.Options),
                ExecutionTimeSeconds = stopwatch.Elapsed.TotalSeconds,
            });
        }
        catch (CloudScriptError error)
        {
            return PlayFabResults.Ok(new
            {
                FunctionName = function.Name,
                Error = new { Error = error.Code, Message = error.Message },
                ExecutionTimeSeconds = stopwatch.Elapsed.TotalSeconds,
            });
        }
    }
}
