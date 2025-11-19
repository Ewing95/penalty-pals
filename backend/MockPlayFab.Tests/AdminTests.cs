using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MockPlayFab.Tests;

public class AdminTests(PenaltyPalsFactory factory) : IClassFixture<PenaltyPalsFactory>
{
    private async Task<HttpResponseMessage> AdminAsync(HttpClient http, string path, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-Admin-Key", PenaltyPalsFactory.AdminKey);
        return await http.SendAsync(request);
    }

    private async Task<JsonElement> GetPlayerAsync(HttpClient http, string playFabId)
    {
        var response = await AdminAsync(http, "/Admin/GetPlayer", new { PlayFabId = playFabId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
    }

    [Fact]
    public async Task GetPlayer_ReturnsCurrencyAndSeasonProgress()
    {
        var http = factory.CreateClient();
        var player = await PlayerClient.LoginAsync(http);
        await player.AdminAsync("/Admin/AddUserVirtualCurrency", new { player.PlayFabId, VirtualCurrency = "GM", Amount = 50 });
        await player.AdminAsync("/Admin/SetSeasonXp", new { player.PlayFabId, Xp = 300 });

        var data = await GetPlayerAsync(http, player.PlayFabId);

        Assert.Equal(50, data.GetProperty("VirtualCurrency").GetProperty("GM").GetInt32());
        Assert.Equal(300, data.GetProperty("ReadOnlyData").GetProperty("season_progress").GetProperty("xp").GetInt32());
    }

    [Theory]
    [InlineData("/Admin/GetPlayer")]
    [InlineData("/Admin/SetSeasonXp")]
    [InlineData("/Admin/AddUserVirtualCurrency")]
    public async Task UnknownPlayer_IsAccountNotFound(string path)
    {
        var body = new { PlayFabId = "NOT-A-PLAYER", Xp = 100, VirtualCurrency = "GM", Amount = 10 };

        var response = await AdminAsync(factory.CreateClient(), path, body);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("AccountNotFound", error.GetProperty("error").GetString());
    }
}
