using MockPlayFab.Server.Infrastructure;
using MockPlayFab.Server.Storage;

namespace MockPlayFab.Server.Endpoints;

/// <summary>
/// Local stand-in for the PlayFab CDN (Game Manager: Content > File Management). LiveOps upload files such as bundle
/// icons there, and clients ask GetContentDownloadUrl for a link. New art reaches players without an app release.
/// Here the files come from backend/cdn.
/// </summary>
internal static class ContentEndpoints
{
    public static void MapContentEndpoints(this WebApplication app)
    {
        app.MapPost("/Client/GetContentDownloadUrl", GetContentDownloadUrl);
        app.MapGet("/Content/{**key}", GetContent);
    }

    private static async Task<IResult> GetContentDownloadUrl(GetContentDownloadUrlRequest request, HttpContext http, PlayerRepository players)
    {
        if (await http.GetPlayFabIdAsync(players) is null)
            return PlayFabResults.NotAuthenticated();
        if (!IsSafeKey(request.Key))
            return PlayFabResults.InvalidParams("Key must be a relative path like icons/bundle_s8_champion.png");

        // Like PlayFab, this doesn't check that the file exists: a missing file is a 404 when the client downloads it.
        return PlayFabResults.Ok(new { URL = $"{http.Request.Scheme}://{http.Request.Host}/Content/{request.Key}" });
    }

    private static IResult GetContent(string key, IConfiguration configuration, IHostEnvironment environment)
    {
        if (!IsSafeKey(key))
            return Results.NotFound();

        var path = Path.Combine(ContentRoot(configuration, environment), key.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(path) ? Results.File(path, ContentType(path)) : Results.NotFound();
    }

    private static bool IsSafeKey(string? key) =>
        !string.IsNullOrWhiteSpace(key)
        && !Path.IsPathRooted(key)
        && !key.Contains('\\')
        && key.Split('/').All(part => part is not ("" or "." or ".."));

    private static string ContentRoot(IConfiguration configuration, IHostEnvironment environment)
    {
        var path = configuration["Content:Path"] ?? "../cdn";
        return Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(environment.ContentRootPath, path));
    }

    private static string ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        _ => "application/octet-stream",
    };
}
