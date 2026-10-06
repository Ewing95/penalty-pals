using System.Text.Json;

namespace MockPlayFab.Tests;

public class TitleDataTests(PenaltyPalsFactory factory) : IClassFixture<PenaltyPalsFactory>
{
    [Fact]
    public async Task GetTitleData_ReturnsActiveSeason()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());

        var response = await player.PostAsync("/Client/GetTitleData", new { Keys = new[] { "config", "season_7" } });

        var data = response.GetProperty("data").GetProperty("Data");
        Assert.Contains("season_7", data.GetProperty("config").GetString());
        Assert.Contains("Neon Nights", data.GetProperty("season_7").GetString());
    }

    [Theory]
    [InlineData("2.4", false)]
    [InlineData("2.5", true)]
    [InlineData("2.6.1", true)]
    public async Task Events_WithMinClientVersion_AreHiddenFromOlderClients(string clientVersion, bool expectGoldenBoot)
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient(), clientVersion);

        var response = await player.PostAsync("/Client/GetTitleData", new { Keys = new[] { "events" } });

        var events = response.GetProperty("data").GetProperty("Data").GetProperty("events").GetString()!;
        Assert.Contains("weekend_cup", events);
        Assert.Equal(expectGoldenBoot, events.Contains("golden_boot"));
    }

    [Fact]
    public async Task GetCatalogItems_ReturnsWholeCatalog()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());

        var response = await player.PostAsync("/Client/GetCatalogItems", new { CatalogVersion = "main" });

        var catalog = response.GetProperty("data").GetProperty("Catalog");
        Assert.Equal(JsonValueKind.Array, catalog.ValueKind);
        Assert.True(catalog.GetArrayLength() > 5);
    }
}
