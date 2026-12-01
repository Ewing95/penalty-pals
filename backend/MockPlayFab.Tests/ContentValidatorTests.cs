using System.Text.Json.Nodes;
using ContentValidator;

namespace MockPlayFab.Tests;

public sealed class ContentValidatorTests : IDisposable
{
    private readonly string _copy = Path.Combine(Path.GetTempPath(), $"title-data-{Guid.NewGuid():N}");

    public ContentValidatorTests()
    {
        foreach (var file in Directory.GetFiles(RepoPaths.TitleData, "*.json", SearchOption.AllDirectories))
        {
            var target = Path.Combine(_copy, Path.GetRelativePath(RepoPaths.TitleData, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    public void Dispose() => Directory.Delete(_copy, recursive: true);

    private void EditSeason7(Action<JsonNode> edit)
    {
        var path = Path.Combine(_copy, "seasons", "season_7.json");
        var season = JsonNode.Parse(File.ReadAllText(path))!;
        edit(season);
        File.WriteAllText(path, season.ToJsonString());
    }

    [Fact]
    public void RepoTitleData_IsValid()
    {
        var report = TitleDataValidator.Validate(RepoPaths.TitleData);

        Assert.Empty(report.Errors);
    }

    [Fact]
    public void UnknownRewardType_IsAnError()
    {
        EditSeason7(s => s["tiers"]![0]!["free"]![0]!["type"] = "Trophy");

        var report = TitleDataValidator.Validate(_copy);

        Assert.Contains(report.Errors, e => e.Contains("unknown reward type 'Trophy'"));
    }

    [Fact]
    public void UnknownRewardType_IsAWarning_WhenAllowed()
    {
        EditSeason7(s => s["tiers"]![0]!["free"]![0]!["type"] = "Trophy");

        var report = TitleDataValidator.Validate(_copy, new ValidatorOptions(AllowUnknownTypes: true));

        Assert.True(report.IsValid);
        Assert.Single(report.Warnings);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)] // the escape hatch is for types the validator doesn't know yet, not for this
    public void CelebrationInSeason_IsAnError(bool allowUnknownTypes)
    {
        // 2.3 and 2.4 don't know Celebration, and every client downloads the whole active season.
        EditSeason7(s => s["tiers"]![0]!["free"]![0] = JsonNode.Parse("""{ "type": "Celebration", "itemId": "celeb_robot" }"""));

        var report = TitleDataValidator.Validate(_copy, new ValidatorOptions(AllowUnknownTypes: allowUnknownTypes));

        Assert.Contains(report.Errors, e => e.Contains("Celebration rewards can't go in a season"));
    }

    [Fact]
    public void SeveralRewardsInOneTier_IsValid()
    {
        // A bundle is a tier track with several rewards. Every live client grants and shows them all.
        EditSeason7(s => s["tiers"]![11]!["premium"] = JsonNode.Parse("""
            [
              { "type": "Kit", "itemId": "kit_s7_neon_gold" },
              { "type": "BallSkin", "itemId": "ball_s7_glow" },
              { "type": "Gems", "amount": 50 }
            ]
            """));

        var report = TitleDataValidator.Validate(_copy);

        Assert.Empty(report.Errors);
    }

    [Fact]
    public void BundleName_OnATrackWithOneReward_IsAnError()
    {
        EditSeason7(s => s["tiers"]![0]!["bundles"] = JsonNode.Parse("""{ "free": { "name": "Not A Bundle" } }"""));

        var report = TitleDataValidator.Validate(_copy);

        Assert.Contains(report.Errors, e => e.Contains("a bundle needs at least two rewards"));
    }

    [Theory]
    [InlineData("""{ "premium": { "icon": "icons/bundle_s8_champion.png" } }""", "name is missing")]
    [InlineData("""{ "premium": { "name": "Pack", "icon": "Icons/Champion Pack.PNG" } }""", "must look like")]
    [InlineData("""{ "gold": { "name": "Pack" } }""", "must be free or premium")]
    public void BadBundleInfo_IsAnError(string bundles, string expected)
    {
        EditSeason7(s =>
        {
            s["tiers"]![11]!["premium"] = JsonNode.Parse("""[ { "type": "Kit", "itemId": "kit_s7_neon_gold" }, { "type": "Gems", "amount": 50 } ]""");
            s["tiers"]![11]!["bundles"] = JsonNode.Parse(bundles);
        });

        var report = TitleDataValidator.Validate(_copy);

        Assert.Contains(report.Errors, e => e.Contains(expected));
    }

    [Fact]
    public void BundleIcon_NotUploadedToTheCdn_IsAnError()
    {
        // Same layout as the repo: title-data and cdn side by side, but the icon was never uploaded.
        var root = Path.Combine(Path.GetTempPath(), $"content-{Guid.NewGuid():N}");
        try
        {
            CopyDirectory(_copy, Path.Combine(root, "title-data"));
            Directory.CreateDirectory(Path.Combine(root, "cdn", "icons"));
            var path = Path.Combine(root, "title-data", "seasons", "season_8.json");
            var season = JsonNode.Parse(File.ReadAllText(path))!;
            season["tiers"]![11]!["bundles"]!["premium"]!["icon"] = "icons/not_uploaded.png";
            File.WriteAllText(path, season.ToJsonString());

            var report = TitleDataValidator.Validate(Path.Combine(root, "title-data"));

            Assert.Contains(report.Errors, e => e.Contains("icons/not_uploaded.png is not in the cdn folder"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void CopyDirectory(string from, string to)
    {
        foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    [Fact]
    public void ItemMissingFromCatalog_IsAnError()
    {
        EditSeason7(s => s["tiers"]![7]!["free"]![0]!["itemId"] = "kit_does_not_exist");

        var report = TitleDataValidator.Validate(_copy);

        Assert.Contains(report.Errors, e => e.Contains("kit_does_not_exist"));
    }

    [Fact]
    public void TiersOutOfOrder_IsAnError()
    {
        EditSeason7(s => s["tiers"]![2]!["tier"] = 9);

        var report = TitleDataValidator.Validate(_copy);

        Assert.Contains(report.Errors, e => e.Contains("numbered"));
    }
}
