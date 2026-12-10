using System.ComponentModel;
using System.Globalization;
using System.Text;
using ModelContextProtocol.Server;
using SteamAdvisor.McpServer.Services;

namespace SteamAdvisor.McpServer.Tools;

[McpServerToolType]
public sealed class SearchGamesTool
{
    private const int MaxResults = 10;
    private const int MinReviewsForReviewSort = 500;
    private const int SuggestedTagCount = 40;

    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    // Parametry mają proste typy z wartościami domyślnymi (bez null i tablic), żeby schemat narzędzia
    // był jednoznaczny dla modelu — "" i 0 oznaczają "bez tego kryterium".
    [McpServerTool(Name = "search_games")]
    [Description("Wyszukuje gry na Steamie według kryteriów: tagów (gatunek, tryb gry, tematyka, styl), słowa z tytułu, ceny, " +
                 "promocji i polskiej wersji językowej. Zwraca do 10 gier z oceną graczy, aktualną ceną i zniżką, datą premiery, " +
                 "tagami i AppID. Używaj, gdy użytkownik nie podaje konkretnego tytułu, tylko szuka gier spełniających kryteria " +
                 "albo pyta o aktualne promocje.")]
    public static async Task<string> SearchGamesAsync(
        [Description("Tagi Steama oddzielone przecinkami, po polsku lub angielsku, np. 'Przygodowe, Kooperacja' albo " +
                     "'Roguelike, Pixel art'. Gra musi mieć wszystkie podane tagi. Pusty tekst = bez filtra tagów.")]
        string tags = "",
        [Description("Słowo kluczowe, np. 'zombie' — Steam szuka go w tytułach i opisach gier. Pusty tekst = bez słowa kluczowego.")]
        string query = "",
        [Description("true = tylko gry, które są teraz w promocji.")]
        bool onSaleOnly = false,
        [Description("Maksymalna aktualna cena w walucie kraju, np. 50 (dla PL w złotych). 0 = bez limitu ceny.")]
        double maxPrice = 0,
        [Description("true = tylko gry z polską wersją językową (interfejs, napisy lub dubbing).")]
        bool polishOnly = false,
        [Description("Sortowanie: 'relevance' (trafność i popularność, domyślne), 'reviews' (najlepiej oceniane przez graczy), " +
                     "'newest' (najnowsze premiery), 'price' (najtańsze).")]
        string sortBy = "relevance",
        [Description("Dwuliterowy kod kraju (ISO 3166-1 alpha-2) dla cen, np. 'PL', 'US', 'DE'. Domyślnie 'PL'.")]
        string countryCode = "PL",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var tagCatalog = await SteamTagCatalog.GetAsync(SteamStoreSearch.HttpClient, cancellationToken);
            var requestedTags = (tags ?? string.Empty)
                .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var tagIds = requestedTags.Select(tagCatalog.FindId).OfType<int>().Distinct().ToList();
            var unknownTags = requestedTags.Where(tag => tagCatalog.FindId(tag) is null).ToList();

            var hasOtherCriteria = !string.IsNullOrWhiteSpace(query) || onSaleOnly || polishOnly || maxPrice > 0;
            if (unknownTags.Count > 0 && tagIds.Count == 0 && !hasOtherCriteria)
            {
                return $"Nie rozpoznano tagów: {string.Join(", ", unknownTags)}. " +
                       $"Użyj nazw tagów ze Steama, np.: {string.Join(", ", tagCatalog.GetPopularNames(SuggestedTagCount))}.";
            }

            var sort = ParseSort(sortBy);
            var request = new SteamSearchRequest(
                query,
                tagIds,
                onSaleOnly,
                polishOnly,
                sort,
                string.IsNullOrWhiteSpace(countryCode) ? "PL" : countryCode.Trim().ToUpperInvariant());

            var result = await SteamStoreSearch.SearchAsync(request, tagCatalog, cancellationToken);
            var games = result.Games
                .Where(game => maxPrice <= 0 || (game.Price is { } price && price <= (decimal)maxPrice))
                // Przy sortowaniu po ocenach Steam wynosi na górę niszowe gry z kilkoma setkami recenzji.
                .Where(game => sort != SteamSearchSort.Reviews || game.ReviewCount >= MinReviewsForReviewSort)
                .Take(MaxResults)
                .ToList();

            return Format(result.TotalCount, games, unknownTags, sort, maxPrice);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return $"Błąd podczas wyszukiwania gier na Steamie: {ex.Message}";
        }
    }

    private static SteamSearchSort ParseSort(string? sortBy) => sortBy?.Trim().ToLowerInvariant() switch
    {
        "reviews" => SteamSearchSort.Reviews,
        "newest" => SteamSearchSort.Newest,
        "price" => SteamSearchSort.Price,
        _ => SteamSearchSort.Relevance
    };

    private static string Format(
        int totalCount, List<GameSummary> games, List<string> unknownTags, SteamSearchSort sort, double maxPrice)
    {
        var text = new StringBuilder();
        if (unknownTags.Count > 0)
            text.Append("Pominięto nierozpoznane tagi: ").AppendJoin(", ", unknownTags).Append(".\n");

        if (games.Count == 0)
        {
            return text.Append("Nie znaleziono gier spełniających kryteria. ")
                .Append("Spróbuj złagodzić filtry: mniej tagów, wyższa cena maksymalna albo bez wymogu promocji.")
                .ToString();
        }

        text.Append("Steam znalazł ").Append(totalCount.ToString("N0", Polish)).Append(" pasujących gier. Pokazuję ")
            .Append(games.Count).Append(" (sortowanie: ").Append(SortName(sort)).Append(')');
        if (maxPrice > 0 || sort == SteamSearchSort.Reviews)
        {
            text.Append(", spośród pierwszych ").Append(SteamStoreSearch.PageSize).Append(" wyników")
                .Append(maxPrice > 0 ? $" do {maxPrice.ToString("0.##", Polish)} w walucie kraju" : string.Empty)
                .Append(sort == SteamSearchSort.Reviews ? $", z co najmniej {MinReviewsForReviewSort} recenzjami" : string.Empty);
        }
        text.Append(":\n");

        for (var index = 0; index < games.Count; index++)
            text.Append(index + 1).Append(". ").Append(FormatGame(games[index])).Append('\n');

        return text.ToString().TrimEnd();
    }

    private static string FormatGame(GameSummary game)
    {
        var reviews = game.ReviewSummary is null
            ? "brak recenzji"
            : game.ReviewSummary
              + (game.ReviewPercent is { } percent ? $", {percent}% pozytywnych" : string.Empty)
              + (game.ReviewCount is { } count ? $" z {count.ToString("N0", Polish)} recenzji" : string.Empty);

        var price = game.PriceText ?? "brak ceny";
        if (game.DiscountPercent > 0)
            price += $" (-{game.DiscountPercent}%, regularnie {game.OriginalPriceText ?? "?"})";

        var parts = new List<string>
        {
            $"{game.Name} (AppID {game.AppId})",
            $"ocena: {reviews}",
            $"cena: {price}",
            $"premiera: {game.ReleaseDate ?? "brak danych"}"
        };
        if (game.Tags.Count > 0)
            parts.Add($"tagi: {string.Join(", ", game.Tags.Take(5))}");

        return string.Join(" | ", parts);
    }

    private static string SortName(SteamSearchSort sort) => sort switch
    {
        SteamSearchSort.Reviews => "najlepiej oceniane",
        SteamSearchSort.Newest => "najnowsze",
        SteamSearchSort.Price => "najtańsze",
        _ => "trafność"
    };
}
