namespace MockPlayFab.CloudScript.Models;

public sealed class SeasonDefinition
{
    public string SeasonId { get; set; } = "";

    public string Name { get; set; } = "";

    // Only used by the client countdown. The active season is whatever config.activeSeasonId says.
    public DateTimeOffset StartsAt { get; set; }

    public DateTimeOffset EndsAt { get; set; }

    public string PremiumPassItemId { get; set; } = "";

    public int XpPerTier { get; set; } = 100;

    public List<SeasonTier> Tiers { get; set; } = new();

    public int XpRequiredFor(int tier) => (tier - 1) * XpPerTier;
}

public sealed class SeasonTier
{
    public int Tier { get; set; }

    public List<Reward> Free { get; set; } = new();

    public List<Reward> Premium { get; set; } = new();
}

public sealed class SeasonProgress
{
    public string SeasonId { get; set; } = "";

    public int Xp { get; set; }

    public bool Premium { get; set; }

    /// <summary>Entries look like "free:3" or "premium:3".</summary>
    public List<string> Claimed { get; set; } = new();
}
