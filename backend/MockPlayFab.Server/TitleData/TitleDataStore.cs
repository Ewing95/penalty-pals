using System.Text.Json;
using MockPlayFab.CloudScript;
using MockPlayFab.CloudScript.Models;

namespace MockPlayFab.Server.TitleData;

/// <summary>
/// Title data and catalog, loaded from the title-data folder. In production LiveOps publish these
/// to PlayFab; here the folder is the source and /Admin/ReloadTitleData picks up changes.
/// </summary>
public sealed class TitleDataStore(string rootPath)
{
    private Dictionary<string, string> _data = new();
    private Dictionary<string, CatalogItem> _catalog = new();

    public string RootPath { get; } = rootPath;

    public IReadOnlyDictionary<string, string> All => _data;

    public IReadOnlyCollection<CatalogItem> Catalog => _catalog.Values;

    public static TitleDataStore FromConfiguration(IConfiguration configuration, IHostEnvironment environment)
    {
        var path = configuration["TitleData:Path"] ?? "../title-data";
        if (!Path.IsPathRooted(path))
            path = Path.Combine(environment.ContentRootPath, path);
        return new TitleDataStore(Path.GetFullPath(path));
    }

    public void Load()
    {
        var data = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [TitleDataKeys.Config] = File.ReadAllText(Path.Combine(RootPath, "config.json")),
            [TitleDataKeys.Events] = File.ReadAllText(Path.Combine(RootPath, "events.json")),
        };
        foreach (var file in Directory.GetFiles(Path.Combine(RootPath, "seasons"), "*.json"))
            data[Path.GetFileNameWithoutExtension(file)] = File.ReadAllText(file);

        var catalog = JsonSerializer.Deserialize<List<CatalogItem>>(
            File.ReadAllText(Path.Combine(RootPath, "catalog.json")), Json.Options) ?? [];

        _data = data;
        _catalog = catalog.ToDictionary(i => i.ItemId);
    }

    public string? Get(string key) => _data.GetValueOrDefault(key);

    /// <summary>LiveOps hotfix path. Lives in memory only, until the next reload or restart.</summary>
    public void Set(string key, string value) => _data = new Dictionary<string, string>(_data) { [key] = value };

    public CatalogItem? FindItem(string itemId) => _catalog.GetValueOrDefault(itemId);
}
