namespace MockPlayFab.CloudScript.Versioning;

public static class VersionGate
{
    public const string HeaderName = "X-Client-Version";

    // Every client we support sends X-Client-Version, so a request without it comes from
    // curl, Postman or the admin tools. Treat those as the latest client.
    public static ClientVersion FromHeader(string? headerValue) =>
        ClientVersion.TryParse(headerValue, out var version) ? version : ClientVersion.Latest;

    /// <summary>True when content marked with <paramref name="minClientVersion"/> can be shown to this client.</summary>
    public static bool IsSupported(ClientVersion client, string? minClientVersion)
    {
        if (!ClientVersion.TryParse(minClientVersion, out var minimum))
            return true;
        return client >= minimum;
    }
}
