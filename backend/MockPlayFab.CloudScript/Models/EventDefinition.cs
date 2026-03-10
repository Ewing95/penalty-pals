namespace MockPlayFab.CloudScript.Models;

public sealed class EventDefinition
{
    public string EventId { get; set; } = "";

    public string Name { get; set; } = "";

    /// <summary>Hide the event from clients older than this, e.g. "2.5".</summary>
    public string? MinClientVersion { get; set; }

    public int GoalWins { get; set; }

    public List<Reward> Rewards { get; set; } = new();
}

public sealed class EventProgress
{
    public const string Key = "event_progress";

    public Dictionary<string, int> Wins { get; set; } = new();
}
