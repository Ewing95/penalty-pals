using System.Text.Json;

namespace MockPlayFab.CloudScript;

public static class Json
{
    // Title data and CloudScript payloads use camelCase, like the JavaScript CloudScript they replaced.
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}
