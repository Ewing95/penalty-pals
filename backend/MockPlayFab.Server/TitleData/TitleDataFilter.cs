using System.Text.Json;
using MockPlayFab.CloudScript;
using MockPlayFab.CloudScript.Models;
using MockPlayFab.CloudScript.Versioning;

namespace MockPlayFab.Server.TitleData;

internal static class TitleDataFilter
{
    // Events can set minClientVersion when they use something older clients can't show.
    // Every other key goes out exactly as LiveOps published it.
    public static string Apply(string key, string value, ClientVersion client)
    {
        if (key != TitleDataKeys.Events)
            return value;

        var events = JsonSerializer.Deserialize<List<EventDefinition>>(value, Json.Options) ?? [];
        var visible = events.Where(e => VersionGate.IsSupported(client, e.MinClientVersion)).ToList();
        return JsonSerializer.Serialize(visible, Json.Options);
    }
}
