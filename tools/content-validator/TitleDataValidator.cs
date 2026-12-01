using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ContentValidator;

/// <param name="AllowUnknownTypes">
/// Escape hatch from the 2.2 hotfix, when content had to go out before the validator was updated.
/// Turns unknown reward types into warnings.
/// </param>
public sealed record ValidatorOptions(bool AllowUnknownTypes = false);

public sealed class ValidationReport
{
    public List<string> Errors { get; } = new();

    public List<string> Warnings { get; } = new();

    public bool IsValid => Errors.Count == 0;
}

/// <summary>Checks the title-data folder before LiveOps publish it. Run by CI on every build.</summary>
public static partial class TitleDataValidator
{
    public static readonly IReadOnlyList<string> KnownRewardTypes = ["Coins", "Gems", "Kit", "BallSkin", "Celebration"];

    /// <summary>
    /// The reward types the oldest live client (2.3) can read. Seasons may only use these. Every client downloads the
    /// whole active season: season data isn't filtered by client version, and 2.3 doesn't send one. A client that
    /// meets a type it doesn't know stops loading. Newer types go in events gated with minClientVersion.
    /// </summary>
    public static readonly IReadOnlyList<string> SeasonRewardTypes = ["Coins", "Gems", "Kit", "BallSkin"];

    private static readonly Dictionary<string, string> ItemClassByRewardType = new()
    {
        ["Kit"] = "kit",
        ["BallSkin"] = "ballskin",
        ["Celebration"] = "celebration",
    };

    [GeneratedRegex(@"^\d+\.\d+$")]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"^icons/[a-z0-9_]+\.png$")]
    private static partial Regex IconKeyPattern();

    public static ValidationReport Validate(string root, ValidatorOptions? options = null)
    {
        options ??= new ValidatorOptions();
        var report = new ValidationReport();

        var catalog = LoadCatalog(root, report);
        var seasonIds = ValidateSeasons(root, catalog, options, report);
        ValidateConfig(root, seasonIds, report);
        ValidateEvents(root, catalog, options, report);

        return report;
    }

    private static Dictionary<string, string> LoadCatalog(string root, ValidationReport report)
    {
        var catalog = new Dictionary<string, string>();
        if (Load(root, "catalog.json", report) is not JsonArray items)
            return catalog;

        foreach (var item in items)
        {
            var itemId = Text(item?["ItemId"]);
            var itemClass = Text(item?["ItemClass"]);
            if (itemId is null || itemClass is null)
            {
                report.Errors.Add("catalog.json: every item needs ItemId and ItemClass");
                continue;
            }
            if (!catalog.TryAdd(itemId, itemClass))
                report.Errors.Add($"catalog.json: duplicate ItemId '{itemId}'");
        }
        return catalog;
    }

    private static HashSet<string> ValidateSeasons(string root, Dictionary<string, string> catalog, ValidatorOptions options, ValidationReport report)
    {
        var seasonIds = new HashSet<string>();
        var folder = Path.Combine(root, "seasons");
        if (!Directory.Exists(folder))
        {
            report.Errors.Add("seasons/ folder is missing");
            return seasonIds;
        }

        foreach (var file in Directory.GetFiles(folder, "*.json").Order())
        {
            var name = $"seasons/{Path.GetFileName(file)}";
            if (Load(root, name, report) is not JsonObject season)
                continue;

            var seasonId = Text(season["seasonId"]);
            if (seasonId != Path.GetFileNameWithoutExtension(file))
                report.Errors.Add($"{name}: seasonId '{seasonId}' must match the file name");
            if (seasonId is not null)
                seasonIds.Add(seasonId);

            if (string.IsNullOrWhiteSpace(Text(season["name"])))
                report.Errors.Add($"{name}: name is missing");
            if ((Number(season["xpPerTier"]) ?? 0) <= 0)
                report.Errors.Add($"{name}: xpPerTier must be a positive number");

            var passId = Text(season["premiumPassItemId"]);
            if (passId is null || catalog.GetValueOrDefault(passId) != "premium_pass")
                report.Errors.Add($"{name}: premiumPassItemId '{passId}' is not a premium_pass item in the catalog");

            if (season["tiers"] is not JsonArray { Count: > 0 } tiers)
            {
                report.Errors.Add($"{name}: tiers must be a non-empty array");
                continue;
            }

            for (var i = 0; i < tiers.Count; i++)
            {
                var tier = tiers[i];
                var where = $"{name} tier {i + 1}";
                if (Number(tier?["tier"]) != i + 1)
                    report.Errors.Add($"{where}: tiers must be numbered 1, 2, 3... in order");

                foreach (var track in new[] { "free", "premium" })
                {
                    if (tier?[track] is not JsonArray rewards)
                    {
                        report.Errors.Add($"{where}: '{track}' must be an array");
                        continue;
                    }
                    foreach (var reward in rewards)
                        ValidateReward(reward, $"{where} {track}", catalog, options, report, SeasonRewardTypes);
                }

                ValidateBundles(tier, where, root, report);
            }
        }
        return seasonIds;
    }

    /// <summary>
    /// Optional name and icon for a track that gives several rewards, shown by 2.6 and newer (older clients ignore
    /// the field): <c>"bundles": { "premium": { "name": "Champion Pack", "icon": "icons/bundle_s8_champion.png" } }</c>.
    /// The icon is downloaded from the CDN, so it must be uploaded before the season is published. In the repo the
    /// CDN is the cdn folder next to title-data; elsewhere that check is skipped.
    /// </summary>
    private static void ValidateBundles(JsonNode? tier, string where, string root, ValidationReport report)
    {
        if (tier?["bundles"] is null)
            return;
        if (tier["bundles"] is not JsonObject bundles)
        {
            report.Errors.Add($"{where}: 'bundles' must be an object");
            return;
        }

        var cdn = Path.Combine(root, "..", "cdn");
        foreach (var (track, info) in bundles)
        {
            var at = $"{where} bundles.{track}";
            if (track is not ("free" or "premium"))
            {
                report.Errors.Add($"{at}: the track must be free or premium");
                continue;
            }
            if ((tier[track] as JsonArray)?.Count is not > 1)
                report.Errors.Add($"{at}: a bundle needs at least two rewards in '{track}'");
            if (string.IsNullOrWhiteSpace(Text(info?["name"])))
                report.Errors.Add($"{at}: name is missing");

            var icon = Text(info?["icon"]);
            if (icon is null)
                continue; // optional: 2.6 shows the name without an icon
            if (!IconKeyPattern().IsMatch(icon))
                report.Errors.Add($"{at}: icon '{icon}' must look like icons/bundle_s8_champion.png");
            else if (Directory.Exists(cdn) && !File.Exists(Path.Combine(cdn, icon)))
                report.Errors.Add($"{at}: {icon} is not in the cdn folder. Upload the icon before publishing the season");
        }
    }

    private static void ValidateConfig(string root, HashSet<string> seasonIds, ValidationReport report)
    {
        if (Load(root, "config.json", report) is not JsonObject config)
            return;

        var active = Text(config["activeSeasonId"]);
        if (active is null)
            report.Errors.Add("config.json: activeSeasonId is missing");
        else if (!seasonIds.Contains(active))
            report.Errors.Add($"config.json: activeSeasonId '{active}' has no file in seasons/");

        var forceUpdate = Text(config["forceUpdateBelow"]);
        if (forceUpdate is not null && !VersionPattern().IsMatch(forceUpdate))
            report.Errors.Add($"config.json: forceUpdateBelow '{forceUpdate}' must look like 2.4");
    }

    private static void ValidateEvents(string root, Dictionary<string, string> catalog, ValidatorOptions options, ValidationReport report)
    {
        if (Load(root, "events.json", report) is not JsonArray events)
            return;

        var ids = new HashSet<string>();
        foreach (var ev in events)
        {
            var eventId = Text(ev?["eventId"]);
            var where = $"events.json '{eventId}'";
            if (eventId is null || !ids.Add(eventId))
                report.Errors.Add($"{where}: eventId is missing or duplicated");
            if ((Number(ev?["goalWins"]) ?? 0) <= 0)
                report.Errors.Add($"{where}: goalWins must be a positive number");

            var minVersion = Text(ev?["minClientVersion"]);
            if (minVersion is not null && !VersionPattern().IsMatch(minVersion))
                report.Errors.Add($"{where}: minClientVersion '{minVersion}' must look like 2.5");

            if (ev?["rewards"] is not JsonArray { Count: > 0 } rewards)
            {
                report.Errors.Add($"{where}: rewards must be a non-empty array");
                continue;
            }
            foreach (var reward in rewards)
                ValidateReward(reward, where, catalog, options, report);
        }
    }

    private static void ValidateReward(
        JsonNode? reward, string where, Dictionary<string, string> catalog, ValidatorOptions options, ValidationReport report,
        IReadOnlyList<string>? allowedTypes = null)
    {
        var type = Text(reward?["type"]);
        if (type is null)
        {
            report.Errors.Add($"{where}: reward has no type");
            return;
        }

        if (!KnownRewardTypes.Contains(type))
        {
            var message = $"{where}: unknown reward type '{type}'";
            (options.AllowUnknownTypes ? report.Warnings : report.Errors).Add(message);
            return;
        }

        if (allowedTypes is not null && !allowedTypes.Contains(type))
        {
            report.Errors.Add($"{where}: {type} rewards can't go in a season. 2.3 and 2.4 clients can't read them and would " +
                              "stop loading. Use an event with minClientVersion instead");
            return;
        }

        if (type is "Coins" or "Gems")
        {
            if ((Number(reward?["amount"]) ?? 0) <= 0)
                report.Errors.Add($"{where}: {type} reward needs a positive amount");
            if (reward?["itemId"] is not null)
                report.Errors.Add($"{where}: {type} reward must not have an itemId");
            return;
        }

        var itemId = Text(reward?["itemId"]);
        if (itemId is null)
            report.Errors.Add($"{where}: {type} reward needs an itemId");
        else if (!catalog.TryGetValue(itemId, out var itemClass))
            report.Errors.Add($"{where}: item '{itemId}' is not in the catalog");
        else if (itemClass != ItemClassByRewardType[type])
            report.Errors.Add($"{where}: item '{itemId}' is a {itemClass}, not a {type}");
    }

    private static JsonNode? Load(string root, string relativePath, ValidationReport report)
    {
        var path = Path.Combine(root, relativePath);
        if (!File.Exists(path))
        {
            report.Errors.Add($"{relativePath}: file is missing");
            return null;
        }

        try
        {
            return JsonNode.Parse(File.ReadAllText(path));
        }
        catch (JsonException ex)
        {
            report.Errors.Add($"{relativePath}: invalid JSON ({ex.Message})");
            return null;
        }
    }

    private static string? Text(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static int? Number(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<int>(out var number) ? number : null;
}
