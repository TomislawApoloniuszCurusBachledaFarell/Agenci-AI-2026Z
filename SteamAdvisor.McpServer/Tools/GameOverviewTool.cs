using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace SteamAdvisor.McpServer.Tools;

[McpServerToolType]
public sealed class GameOverviewTool : SteamAppDetailsToolBase
{
    protected override string OperationName => "informacji";

    // Całość to kilka krótkich linii (ok. 120 tokenów), więc narzędzie zawsze zwraca wszystkie informacje,
    // a model sam wybiera z nich to, o co pyta użytkownik.
    [McpServerTool(Name = "get_game_overview")]
    [Description("Pobiera podstawowe informacje o grze ze Steam: krótki opis, gatunki, dewelopera i wydawcę, datę premiery " +
                 "oraz oceny (Metacritic, liczba recenzji). Jeżeli gra nie istnieje, informuje o tym")]
    public Task<string> GetGameOverviewAsync(
        [Description("Tytuł gry na platformie Steam, np. 'Cyberpunk 2077', 'The Witcher 3: Wild Hunt', 'Elden Ring'. " +
                     "Jeżeli gra nie istnieje, informuje o tym")] string gameName,
        CancellationToken cancellationToken = default)
        => ExecuteAsync(gameName, DefaultCountryCode, cancellationToken);

    protected override string FormatResult(SteamGame game, JsonElement data)
    {
        var description = CleanHtml(GetString(data, "short_description"));

        var metacritic = data.TryGetProperty("metacritic", out var mc) &&
                         mc.TryGetProperty("score", out var score) &&
                         score.TryGetInt32(out var scoreValue)
            ? $"{scoreValue}/100"
            : "brak oceny";

        var reviews = data.TryGetProperty("recommendations", out var recs) &&
                      recs.TryGetProperty("total", out var total) &&
                      total.TryGetInt32(out var totalValue)
            ? totalValue.ToString("N0", CultureInfo.GetCultureInfo("pl-PL"))
            : "brak danych";

        return new StringBuilder(game.Header).Append('\n')
            .Append("Opis: ").Append(string.IsNullOrEmpty(description) ? "brak" : description).Append('\n')
            .Append("Gatunki: ").Append(JoinOrMissing(GetStringArray(data, "genres", "description"))).Append('\n')
            .Append("Deweloper: ").Append(JoinOrMissing(GetStringArray(data, "developers"))).Append('\n')
            .Append("Wydawca: ").Append(JoinOrMissing(GetStringArray(data, "publishers"))).Append('\n')
            .Append("Premiera: ").Append(FormatRelease(data)).Append('\n')
            .Append("Metacritic: ").Append(metacritic).Append('\n')
            .Append("Liczba recenzji na Steam: ").Append(reviews)
            .ToString();
    }

    private static string FormatRelease(JsonElement data)
    {
        if (!data.TryGetProperty("release_date", out var release) || release.ValueKind != JsonValueKind.Object)
        {
            return "brak danych";
        }

        var date = GetString(release, "date");
        var comingSoon = release.TryGetProperty("coming_soon", out var cs) && cs.ValueKind == JsonValueKind.True;

        if (comingSoon)
        {
            return string.IsNullOrWhiteSpace(date)
                ? "gra jeszcze nie została wydana (data nieznana)"
                : $"gra jeszcze nie została wydana, planowana premiera: {date}";
        }

        return string.IsNullOrWhiteSpace(date) ? "brak danych" : date;
    }

    private static string? GetString(JsonElement obj, string propertyName)
        => obj.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;

    private static List<string> GetStringArray(JsonElement obj, string propertyName, string? itemProperty = null)
    {
        if (!obj.TryGetProperty(propertyName, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return array.EnumerateArray()
            .Select(item => itemProperty is null
                ? (item.ValueKind == JsonValueKind.String ? item.GetString() : null)
                : GetString(item, itemProperty))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!.Trim())
            .ToList();
    }

    private static string JoinOrMissing(List<string> values)
        => values.Count > 0 ? string.Join(", ", values) : "brak danych";
}
