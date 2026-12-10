using System.Text.Json;

namespace SteamAdvisor.McpServer.Services;

/// <summary>
/// Słownik popularnych tagów Steama (ok. 430): zamienia nazwy podane przez model (po polsku lub angielsku) na ID
/// i ID z wyników wyszukiwania na polskie nazwy. Pobierany raz i trzymany w pamięci do końca działania serwera.
/// </summary>
public sealed class SteamTagCatalog
{
    private const string TagsUrl = "https://store.steampowered.com/tagdata/populartags/";

    private static readonly SemaphoreSlim LoadLock = new(1, 1);
    private static SteamTagCatalog? _instance;

    private readonly List<(int Id, string Name)> _polishTags;
    private readonly Dictionary<int, string> _polishNamesById;
    private readonly Dictionary<string, int> _idsByKey;

    private SteamTagCatalog(List<(int Id, string Name)> polishTags, List<(int Id, string Name)> englishTags)
    {
        _polishTags = polishTags;
        _polishNamesById = polishTags.ToDictionary(tag => tag.Id, tag => tag.Name);
        _idsByKey = new Dictionary<string, int>();
        foreach (var (id, name) in polishTags.Concat(englishTags))
            _idsByKey.TryAdd(SteamText.NormalizeKey(name), id);
    }

    public static async Task<SteamTagCatalog> GetAsync(HttpClient httpClient, CancellationToken cancellationToken)
    {
        if (_instance is not null)
            return _instance;

        await LoadLock.WaitAsync(cancellationToken);
        try
        {
            // Błąd pobierania nie jest zapamiętywany — przy kolejnym wywołaniu nastąpi ponowna próba.
            return _instance ??= new SteamTagCatalog(
                await LoadAsync(httpClient, "polish", cancellationToken),
                await LoadAsync(httpClient, "english", cancellationToken));
        }
        finally
        {
            LoadLock.Release();
        }
    }

    /// <summary>ID tagu o podanej nazwie (wielkość liter, spacje i myślniki nie mają znaczenia) albo null.</summary>
    public int? FindId(string name) =>
        _idsByKey.TryGetValue(SteamText.NormalizeKey(name), out var id) ? id : null;

    public string? GetName(int id) => _polishNamesById.GetValueOrDefault(id);

    /// <summary>Nazwy najpopularniejszych tagów — podpowiedź dla modelu, gdy podał nieznany tag.</summary>
    public IEnumerable<string> GetPopularNames(int count) => _polishTags.Take(count).Select(tag => tag.Name);

    private static async Task<List<(int Id, string Name)>> LoadAsync(
        HttpClient httpClient, string language, CancellationToken cancellationToken)
    {
        await using var stream = await httpClient.GetStreamAsync(TagsUrl + language, cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        return document.RootElement.EnumerateArray()
            .Select(tag => (tag.GetProperty("tagid").GetInt32(), tag.GetProperty("name").GetString() ?? string.Empty))
            .Where(tag => tag.Item2.Length > 0)
            .ToList();
    }
}
