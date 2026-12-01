using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace MockPlayFab.Tests;

public static class RepoPaths
{
    public static string TitleData { get; } = Find("backend/title-data");

    public static string Cdn { get; } = Find("backend/cdn");

    private static string Find(string relative)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, relative);
            if (Directory.Exists(candidate))
                return candidate;
        }
        throw new DirectoryNotFoundException($"Could not find {relative} above {AppContext.BaseDirectory}");
    }
}

public sealed class PenaltyPalsFactory : WebApplicationFactory<Program>
{
    public const string AdminKey = "test-admin-key";

    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"penaltypals-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Storage:Path", _dbPath);
        builder.UseSetting("TitleData:Path", RepoPaths.TitleData);
        builder.UseSetting("Content:Path", RepoPaths.Cdn);
        builder.UseSetting("Admin:Key", AdminKey);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        // Pooled SQLite connections keep the file open after the server stops. Windows can't delete an open file,
        // so without this every test class fails its cleanup there (macOS and Linux don't mind).
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-wal", "-shm" })
            File.Delete(_dbPath + suffix);
    }
}

/// <summary>A logged-in player talking to the mock, the way the game client does.</summary>
public sealed class PlayerClient
{
    private readonly HttpClient _http;
    private readonly string? _clientVersion;

    private PlayerClient(HttpClient http, string? clientVersion, string playFabId, string ticket)
    {
        _http = http;
        _clientVersion = clientVersion;
        PlayFabId = playFabId;
        SessionTicket = ticket;
    }

    public string PlayFabId { get; }

    public string SessionTicket { get; }

    public static async Task<PlayerClient> LoginAsync(HttpClient http, string? clientVersion = "2.5")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/Client/LoginWithCustomID")
        {
            Content = JsonContent.Create(new { CustomId = $"test-{Guid.NewGuid():N}", CreateAccount = true }),
        };
        if (clientVersion is not null)
            request.Headers.Add("X-Client-Version", clientVersion);

        var response = await http.SendAsync(request);
        var data = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        return new PlayerClient(http, clientVersion, data.GetProperty("PlayFabId").GetString()!, data.GetProperty("SessionTicket").GetString()!);
    }

    public async Task<HttpResponseMessage> SendAsync(string path, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-Authorization", SessionTicket);
        if (_clientVersion is not null)
            request.Headers.Add("X-Client-Version", _clientVersion);
        return await _http.SendAsync(request);
    }

    public async Task<JsonElement> PostAsync(string path, object body)
    {
        var response = await SendAsync(path, body);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Returns the "data" of an ExecuteCloudScript response.</summary>
    public async Task<JsonElement> CloudScriptAsync(string functionName, object? args = null)
    {
        var envelope = await PostAsync("/Client/ExecuteCloudScript", new { FunctionName = functionName, FunctionParameter = args });
        Assert.Equal(200, envelope.GetProperty("code").GetInt32());
        return envelope.GetProperty("data");
    }

    public async Task<int> CurrencyAsync(string code)
    {
        var inventory = await PostAsync("/Client/GetUserInventory", new { });
        return inventory.GetProperty("data").GetProperty("VirtualCurrency").GetProperty(code).GetInt32();
    }

    public async Task AdminAsync(string path, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-Admin-Key", PenaltyPalsFactory.AdminKey);
        (await _http.SendAsync(request)).EnsureSuccessStatusCode();
    }
}
