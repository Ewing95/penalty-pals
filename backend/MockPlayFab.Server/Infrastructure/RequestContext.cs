using MockPlayFab.CloudScript.Versioning;
using MockPlayFab.Server.Storage;

namespace MockPlayFab.Server.Infrastructure;

internal static class RequestContext
{
    public const string SessionHeader = "X-Authorization";

    public static Task<string?> GetPlayFabIdAsync(this HttpContext context, PlayerRepository players)
    {
        var ticket = context.Request.Headers[SessionHeader].ToString();
        return string.IsNullOrEmpty(ticket) ? Task.FromResult<string?>(null) : players.FindBySessionAsync(ticket);
    }

    public static string? GetRawClientVersion(this HttpRequest request)
    {
        var value = request.Headers[VersionGate.HeaderName].ToString();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    public static ClientVersion GetClientVersion(this HttpRequest request) =>
        VersionGate.FromHeader(request.GetRawClientVersion());
}
