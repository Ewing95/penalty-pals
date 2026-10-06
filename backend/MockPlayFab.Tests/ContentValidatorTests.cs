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
