using System.Text.Json;

namespace MockPlayFab.Tests;

public class TitleDataTests(PenaltyPalsFactory factory) : IClassFixture<PenaltyPalsFactory>
{
    [Fact]
    public async Task GetTitleData_ReturnsActiveSeason()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());

        var response = await player.PostAsync("/Client/GetTitleData", new { Keys = new[] { "config", "season_3" } });

        var data = response.GetProperty("data").GetProperty("Data");
        Assert.Contains("season_3", data.GetProperty("config").GetString());
        Assert.Contains("Spring Kickoff", data.GetProperty("season_3").GetString());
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
