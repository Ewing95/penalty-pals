namespace MockPlayFab.Tests;

public class EventTests(PenaltyPalsFactory factory) : IClassFixture<PenaltyPalsFactory>
{
    private static async Task WinAsync(PlayerClient player, int times)
    {
        for (var i = 0; i < times; i++)
            await player.CloudScriptAsync("ReportMatchResult", new { won = true, goalsScored = 1, goalsConceded = 0 });
    }

    [Fact]
    public async Task ClaimEvent_BeforeGoal_Fails()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());
        await WinAsync(player, 2);

        var data = await player.CloudScriptAsync("ClaimEventReward", new { eventId = "weekend_cup" });

        Assert.Equal("event_goal_not_reached", data.GetProperty("Error").GetProperty("Error").GetString());
    }

    [Fact]
    public async Task ClaimEvent_Twice_GrantsOnce()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient());
        await WinAsync(player, 5);

        await player.CloudScriptAsync("ClaimEventReward", new { eventId = "weekend_cup" });
        var second = await player.CloudScriptAsync("ClaimEventReward", new { eventId = "weekend_cup" });

        Assert.Equal("granted", second.GetProperty("FunctionResult").GetProperty("status").GetString());
        Assert.Equal(500, await player.CurrencyAsync("CO"));
    }

    [Fact]
    public async Task GatedEvent_IsNotClaimableFromOlderClient()
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient(), "2.4");
        await WinAsync(player, 10);

        var data = await player.CloudScriptAsync("ClaimEventReward", new { eventId = "golden_boot" });

        Assert.Equal("event_missing", data.GetProperty("Error").GetProperty("Error").GetString());
    }
}
