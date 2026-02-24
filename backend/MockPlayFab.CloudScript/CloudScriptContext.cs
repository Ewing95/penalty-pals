using System.Text.Json;
using MockPlayFab.CloudScript.Versioning;

namespace MockPlayFab.CloudScript;

public sealed class CloudScriptContext
{
    public required string PlayFabId { get; init; }

    public required ClientVersion ClientVersion { get; init; }

    public required IServerApi Server { get; init; }
}

public interface ICloudScriptFunction
{
    string Name { get; }

    Task<object?> ExecuteAsync(CloudScriptContext context, JsonElement? args);
}

/// <summary>
/// An expected failure. Returned to the client in the Error field of a 200 response, like PlayFab does.
/// </summary>
public sealed class CloudScriptError(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public static class Args
{
    public static T Parse<T>(JsonElement? args) where T : new()
    {
        if (args is null || args.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return new T();
        return args.Value.Deserialize<T>(Json.Options) ?? new T();
    }
}
