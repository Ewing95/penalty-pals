using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MockPlayFab.Tests;

/// <summary>
/// Season launch day: PlayFab throttles grants to 4-7 s, the client gives up after 5 s and sends the same request
/// again while the first one is still granting. Every live client (2.3, 2.4, 2.5) retries, so the server has to
/// make claims exactly-once on its own.
/// </summary>
public class DuplicateClaimTests(PenaltyPalsFactory factory) : IClassFixture<PenaltyPalsFactory>
{
    private const int GrantMs = 1000;

    private HttpClient SlowGrants() =>
        factory.WithWebHostBuilder(b => b.UseSetting("MockLatency:GrantMs", GrantMs.ToString())).CreateClient();

    [Theory]
    [InlineData(null)] // 2.3 sends no X-Client-Version
    [InlineData("2.4")]
    [InlineData("2.5")]
    [InlineData("2.6")]
    public async Task SameClaimTwice_WhileFirstIsStillGranting_GrantsOnce(string? clientVersion)
    {
        var player = await PlayerClient.LoginAsync(SlowGrants(), clientVersion);
        var claim = new { seasonId = "season_7", tier = 1, track = "free" };

        var responses = await Task.WhenAll(
            player.CloudScriptAsync("ClaimSeasonReward", claim),
            player.CloudScriptAsync("ClaimSeasonReward", claim));

        Assert.Equal(100, await player.CurrencyAsync("CO"));
        var statuses = responses.Select(r => r.GetProperty("FunctionResult").GetProperty("status").GetString()).Order();
        Assert.Equal(["already_claimed", "granted"], statuses);
    }

    [Fact]
    public async Task PremiumUnlockedWhileAClaimIsGranting_IsNotLost()
    {
        var player = await PlayerClient.LoginAsync(SlowGrants());
        await player.AdminAsync("/Admin/AddUserVirtualCurrency", new { player.PlayFabId, VirtualCurrency = "GM", Amount = 500 });

        var slowClaim = player.CloudScriptAsync("ClaimSeasonReward", new { seasonId = "season_7", tier = 1, track = "free" });
        await Task.Delay(GrantMs / 4);
        var unlock = await player.CloudScriptAsync("UnlockPremiumPass", new { });
        await slowClaim;

        Assert.Equal("unlocked", Status(unlock));
        var premium = await player.CloudScriptAsync("ClaimSeasonReward", new { seasonId = "season_7", tier = 1, track = "premium" });
        Assert.Equal("granted", Status(premium));
    }

    /// <summary>"granted", "already_claimed"... or "error:premium_required" when CloudScript returned an Error.</summary>
    private static string? Status(System.Text.Json.JsonElement data) =>
        data.TryGetProperty("Error", out var error) && error.ValueKind != System.Text.Json.JsonValueKind.Null
            ? "error:" + error.GetProperty("Error").GetString()
            : data.GetProperty("FunctionResult").GetProperty("status").GetString();
}
