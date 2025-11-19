using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MockPlayFab.Tests;

public class LoginTests(PenaltyPalsFactory factory) : IClassFixture<PenaltyPalsFactory>
{
    [Fact]
    public async Task Login_CreatesAccount_AndReturnsSessionTicket()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());

        Assert.Equal(16, player.PlayFabId.Length);
        Assert.StartsWith(player.PlayFabId, player.SessionTicket);
    }

    [Fact]
    public async Task Login_WithSameCustomId_ReturnsSamePlayer()
    {
        var http = factory.CreateClient();
        var body = new { CustomId = "same-device", CreateAccount = true };

        var first = await http.PostAsJsonAsync("/Client/LoginWithCustomID", body);
        var second = await http.PostAsJsonAsync("/Client/LoginWithCustomID", body);

        var firstData = (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        var secondData = (await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal(firstData.GetProperty("PlayFabId").GetString(), secondData.GetProperty("PlayFabId").GetString());
        Assert.False(secondData.GetProperty("NewlyCreated").GetBoolean());
    }

    [Fact]
    public async Task Login_WithoutCustomId_IsRejected()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/Client/LoginWithCustomID", new { CreateAccount = true });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ClientCalls_WithoutSession_AreRejected()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/Client/GetTitleData", new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
