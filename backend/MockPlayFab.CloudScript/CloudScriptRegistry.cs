using MockPlayFab.CloudScript.Functions;

namespace MockPlayFab.CloudScript;

public sealed class CloudScriptRegistry(IEnumerable<ICloudScriptFunction> functions)
{
    private readonly Dictionary<string, ICloudScriptFunction> _functions =
        functions.ToDictionary(f => f.Name, StringComparer.Ordinal);

    public ICloudScriptFunction? Find(string name) => _functions.GetValueOrDefault(name);

    public IEnumerable<string> Names => _functions.Keys;

    public static IEnumerable<ICloudScriptFunction> All() =>
    [
        new ReportMatchResult(),
        new ClaimSeasonReward(),
        new ClaimEventReward(),
        new GrantDailyBonus(),
        new UnlockPremiumPass(),
    ];
}
