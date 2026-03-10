namespace MockPlayFab.CloudScript.Models;

public sealed class TitleConfig
{
    public string ActiveSeasonId { get; set; } = "";

    public bool EventsEnabled { get; set; } = true;

    /// <summary>Clients older than this get the force-update prompt (2.4 and newer only understand it).</summary>
    public string? ForceUpdateBelow { get; set; }

    public bool Maintenance { get; set; }
}
