using System.Text.Json;

namespace MockPlayFab.Tests;

public class SeasonPassTests(PenaltyPalsFactory factory) : IClassFixture<PenaltyPalsFactory>
{
    [Fact]
    public async Task ClaimTier1_Free_GrantsCoins()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());

        var data = await player.CloudScriptAsync("ClaimSeasonReward", new { seasonId = "season_7", tier = 1, track = "free" });

        Assert.Equal("granted", data.GetProperty("FunctionResult").GetProperty("status").GetString());
        Assert.Equal(100, await player.CurrencyAsync("CO"));
    }

    [Fact]
    public async Task ClaimSameTierAgain_ReturnsAlreadyClaimed()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());
        await player.CloudScriptAsync("ClaimSeasonReward", new { seasonId = "season_7", tier = 1, track = "free" });

        var data = await player.CloudScriptAsync("ClaimSeasonReward", new { seasonId = "season_7", tier = 1, track = "free" });

        Assert.Equal("already_claimed", data.GetProperty("FunctionResult").GetProperty("status").GetString());
    }

    [Fact]
    public async Task ClaimTier_WithoutEnoughXp_IsLocked()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());

        var data = await player.CloudScriptAsync("ClaimSeasonReward", new { seasonId = "season_7", tier = 4, track = "free" });

        Assert.Equal("tier_locked", data.GetProperty("Error").GetProperty("Error").GetString());
    }

    [Fact]
    public async Task ReportMatchResult_AddsXp()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());

        await player.CloudScriptAsync("ReportMatchResult", new { won = true, goalsScored = 3, goalsConceded = 1 });
        var data = await player.CloudScriptAsync("ReportMatchResult", new { won = false, goalsScored = 0, goalsConceded = 2 });

        Assert.Equal(40, data.GetProperty("FunctionResult").GetProperty("seasonXp").GetInt32());
    }

    [Fact]
    public async Task PremiumTrack_NeedsThePass()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());

        var data = await player.CloudScriptAsync("ClaimSeasonReward", new { seasonId = "season_7", tier = 1, track = "premium" });

        Assert.Equal("premium_required", data.GetProperty("Error").GetProperty("Error").GetString());
    }

    [Fact]
    public async Task BuyingThePass_UnlocksPremiumTrack()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());
        await player.AdminAsync("/Admin/AddUserVirtualCurrency", new { player.PlayFabId, VirtualCurrency = "GM", Amount = 500 });

        var purchase = await player.PostAsync("/Client/PurchaseItem", new { ItemId = "premium_pass_s7", VirtualCurrency = "GM", Price = 500 });
        Assert.Equal(200, purchase.GetProperty("code").GetInt32());

        var data = await player.CloudScriptAsync("ClaimSeasonReward", new { seasonId = "season_7", tier = 1, track = "premium" });
        Assert.Equal("granted", data.GetProperty("FunctionResult").GetProperty("status").GetString());
        Assert.Equal(10, await player.CurrencyAsync("GM"));
    }

    [Fact]
    public async Task UnlockPremiumPass_TakesGemsAndUnlocksPremiumTrack()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());
        await player.AdminAsync("/Admin/AddUserVirtualCurrency", new { player.PlayFabId, VirtualCurrency = "GM", Amount = 500 });

        var unlock = await player.CloudScriptAsync("UnlockPremiumPass", new { });
        Assert.Equal("unlocked", unlock.GetProperty("FunctionResult").GetProperty("status").GetString());

        var data = await player.CloudScriptAsync("ClaimSeasonReward", new { seasonId = "season_7", tier = 1, track = "premium" });
        Assert.Equal("granted", data.GetProperty("FunctionResult").GetProperty("status").GetString());
        Assert.Equal(10, await player.CurrencyAsync("GM"));
    }

    [Fact]
    public async Task ClaimTier8_GrantsKitToInventory()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());
        await player.AdminAsync("/Admin/SetSeasonXp", new { player.PlayFabId, Xp = 700 });

        await player.CloudScriptAsync("ClaimSeasonReward", new { seasonId = "season_7", tier = 8, track = "free" });

        var inventory = await player.PostAsync("/Client/GetUserInventory", new { });
        var items = inventory.GetProperty("data").GetProperty("Inventory").EnumerateArray()
            .Select(i => i.GetProperty("ItemId").GetString());
        Assert.Contains("kit_s7_neon", items);
    }
}
