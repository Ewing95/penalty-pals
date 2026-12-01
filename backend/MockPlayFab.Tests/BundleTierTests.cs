using System.Text.Json.Nodes;

namespace MockPlayFab.Tests;

/// <summary>
/// Season 8 bundles as each live client sees them. A bundle is a tier track with several rewards, so every version
/// grants and lists them all without having to know anything new. season_8 is published but inactive until launch
/// day; these tests switch it on for their own server, the way LiveOps will.
/// </summary>
public class BundleTierTests(PenaltyPalsFactory factory) : IClassFixture<PenaltyPalsFactory>
{
    // The reward enum of the oldest live client (2.3). It throws on anything else and the game stops loading.
    private static readonly string[] OldestClientRewardTypes = ["Coins", "Gems", "Kit", "BallSkin"];

    [Theory]
    [InlineData(null)] // 2.3: sends no X-Client-Version
    [InlineData("2.4")]
    [InlineData("2.5")]
    [InlineData("2.6")]
    public async Task PremiumBundleTier_GrantsEveryRewardOnce(string? clientVersion)
    {
        var player = await Season8PlayerAsync(clientVersion);
        await player.AdminAsync("/Admin/AddUserVirtualCurrency", new { player.PlayFabId, VirtualCurrency = "GM", Amount = 500 });
        await BuyPassAsync(player, clientVersion);
        await player.AdminAsync("/Admin/SetSeasonXp", new { player.PlayFabId, Xp = 1100 });

        var claim = new { seasonId = "season_8", tier = 12, track = "premium" };
        var first = (await player.CloudScriptAsync("ClaimSeasonReward", claim)).GetProperty("FunctionResult");
        var again = (await player.CloudScriptAsync("ClaimSeasonReward", claim)).GetProperty("FunctionResult");

        Assert.Equal("granted", first.GetProperty("status").GetString());
        Assert.Equal(["Kit", "BallSkin", "Gems"], first.GetProperty("granted").EnumerateArray().Select(r => r.GetProperty("type").GetString()));
        Assert.Equal("already_claimed", again.GetProperty("status").GetString());
        Assert.Equal(50, await player.CurrencyAsync("GM")); // 500 spent on the pass, 50 from the bundle, once
        var items = await InventoryAsync(player);
        Assert.Equal(1, items.Count(i => i == "kit_s8_champion"));
        Assert.Equal(1, items.Count(i => i == "ball_s8_golden"));
    }

    [Fact]
    public async Task FreeBundleTier_GrantsKitAndCoins()
    {
        var player = await Season8PlayerAsync("2.5");
        await player.AdminAsync("/Admin/SetSeasonXp", new { player.PlayFabId, Xp = 700 });

        var data = await player.CloudScriptAsync("ClaimSeasonReward", new { seasonId = "season_8", tier = 8, track = "free" });

        Assert.Equal("granted", data.GetProperty("FunctionResult").GetProperty("status").GetString());
        Assert.Equal(200, await player.CurrencyAsync("CO"));
        Assert.Contains("kit_s8_goals", await InventoryAsync(player));
    }

    [Fact]
    public async Task Season8_AsServedTo23_OnlyUsesRewardTypes23CanRead()
    {
        // Season data isn't filtered by client version, so the oldest client is the one that matters. 2.3 sends no
        // version and asks for every key at boot.
        var player = await Season8PlayerAsync(clientVersion: null);

        var response = await player.PostAsync("/Client/GetTitleData", new { });

        var data = response.GetProperty("data").GetProperty("Data");
        Assert.Equal("season_8", (string?)JsonNode.Parse(data.GetProperty("config").GetString()!)!["activeSeasonId"]);
        var season = JsonNode.Parse(data.GetProperty("season_8").GetString()!)!;
        var types = season["tiers"]!.AsArray()
            .SelectMany(t => t!["free"]!.AsArray().Concat(t["premium"]!.AsArray()))
            .Select(r => (string)r!["type"]!)
            .Distinct();
        Assert.All(types, type => Assert.Contains(type, OldestClientRewardTypes));
    }

    private async Task<PlayerClient> Season8PlayerAsync(string? clientVersion)
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient(), clientVersion);
        var config = JsonNode.Parse(File.ReadAllText(Path.Combine(RepoPaths.TitleData, "config.json")))!;
        config["activeSeasonId"] = "season_8";
        await player.AdminAsync("/Admin/SetTitleData", new { Key = "config", Value = config.ToJsonString() });
        return player;
    }

    // What each client really does: 2.3 and 2.4 buy the pass through PurchaseItem (LegacyStoreManager), 2.5 and newer
    // through UnlockPremiumPass. This is why PurchaseItem keeps its premium-pass branch.
    private static async Task BuyPassAsync(PlayerClient player, string? clientVersion)
    {
        if (clientVersion is null or "2.4")
        {
            var purchase = await player.PostAsync("/Client/PurchaseItem",
                new { ItemId = "premium_pass_s8", VirtualCurrency = "GM", Price = 500, CatalogVersion = "main" });
            Assert.Equal(200, purchase.GetProperty("code").GetInt32());
        }
        else
        {
            var unlock = await player.CloudScriptAsync("UnlockPremiumPass", new { });
            Assert.Equal("unlocked", unlock.GetProperty("FunctionResult").GetProperty("status").GetString());
        }
    }

    private static async Task<List<string>> InventoryAsync(PlayerClient player)
    {
        var inventory = await player.PostAsync("/Client/GetUserInventory", new { });
        return inventory.GetProperty("data").GetProperty("Inventory").EnumerateArray()
            .Select(i => i.GetProperty("ItemId").GetString()!)
            .ToList();
    }
}
