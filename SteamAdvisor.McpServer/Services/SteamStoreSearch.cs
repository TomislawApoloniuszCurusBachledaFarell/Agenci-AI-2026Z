using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SteamAdvisor.McpServer.Services;

public enum SteamSearchSort
{
    Relevance,
    Reviews,
    Newest,
    Price
}

public sealed record SteamSearchRequest(
    string? Query,
    IReadOnlyList<int> TagIds,
    bool OnSaleOnly,
    bool PolishOnly,
    SteamSearchSort Sort,
    string CountryCode);

/// <param name="TotalCount">Liczba wszystkich trafień według Steama (przed filtrami po naszej stronie).</param>
/// <param name="Games">Gry z pierwszej strony wyników.</param>
public sealed record SteamSearchResult(int TotalCount, IReadOnlyList<GameSummary> Games);

// buduje adres zapytania i zamienia HTML z wyników na List<GameSummary>
public static partial class SteamStoreSearch
{
    public const int PageSize = 50;

    public static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(15) };

    public static async Task<SteamSearchResult> SearchAsync(
        SteamSearchRequest request, SteamTagCatalog tags, CancellationToken cancellationToken)
    {
        var json = await HttpClient.GetStringAsync(BuildUrl(request), cancellationToken);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var html = root.TryGetProperty("results_html", out var htmlProp) ? htmlProp.GetString() ?? string.Empty : string.Empty;
        var total = root.TryGetProperty("total_count", out var totalProp) && totalProp.TryGetInt32(out var count) ? count : 0;

        return new SteamSearchResult(total, ParseResults(html, tags));
    }

    private static string BuildUrl(SteamSearchRequest request)
    {
        // category1=998 — tylko gry; infinite=1 — odpowiedź w JSON z gotowym HTML-em wyników.
        var url = new StringBuilder("https://store.steampowered.com/search/results/?infinite=1&start=0&category1=998&l=polish")
            .Append("&count=").Append(PageSize)
            .Append("&cc=").Append(Uri.EscapeDataString(request.CountryCode));

        if (!string.IsNullOrWhiteSpace(request.Query))
            url.Append("&term=").Append(Uri.EscapeDataString(request.Query.Trim()));
        if (request.TagIds.Count > 0)
            url.Append("&tags=").Append(string.Join(',', request.TagIds));
        if (request.OnSaleOnly)
            url.Append("&specials=1");
        if (request.PolishOnly)
            url.Append("&supportedlang=polish");

        var sort = request.Sort switch
        {
            SteamSearchSort.Reviews => "Reviews_DESC",
            SteamSearchSort.Newest => "Released_DESC",
            SteamSearchSort.Price => "Price_ASC",
            _ => null
        };
        if (sort is not null)
            url.Append("&sort_by=").Append(sort);

        return url.ToString();
    }

    internal static List<GameSummary> ParseResults(string html, SteamTagCatalog tags)
    {
        var games = new List<GameSummary>();
        foreach (Match row in ResultRowRegex().Matches(html))
        {
            var attributes = row.Groups["attrs"].Value;
            var body = row.Groups["body"].Value;

            // Wiersze "Sub_" i "Bundle_" to pakiety — pomijamy je, zostawiając pojedyncze gry ("App_").
            var appId = AppIdRegex().Match(attributes);
            var title = Text(TitleRegex(), body);
            if (!appId.Success || title is null)
                continue;

            var (reviewSummary, reviewPercent, reviewCount) = ParseReview(Text(ReviewRegex(), body));
            var priceCents = Number(PriceFinalRegex(), body);

            games.Add(new GameSummary(
                AppId: long.Parse(appId.Groups[1].Value),
                Name: title,
                ReleaseDate: Text(ReleasedRegex(), body),
                ReviewSummary: reviewSummary,
                ReviewPercent: reviewPercent,
                ReviewCount: reviewCount,
                Price: priceCents / 100m,
                PriceText: Text(FinalPriceTextRegex(), body),
                OriginalPriceText: Text(OriginalPriceTextRegex(), body),
                DiscountPercent: Number(DiscountRegex(), body) ?? 0,
                Tags: ParseTagIds(attributes).Select(tags.GetName).OfType<string>().ToList()));
        }

        return games;
    }

    /// <summary>Podpowiedź z oceną ma postać: "Bardzo pozytywne&lt;br&gt;90% z 12,017 recenzji użytkowników…".</summary>
    private static (string? Summary, int? Percent, int? Count) ParseReview(string? tooltip)
    {
        if (tooltip is null)
            return (null, null, null);

        var summary = tooltip.Split("<br>", 2)[0].Trim();
        var percent = ReviewPercentRegex().Match(tooltip);
        var count = ReviewCountRegex().Match(tooltip);

        return (
            summary.Length > 0 ? summary : null,
            percent.Success ? int.Parse(percent.Groups[1].Value) : null,
            count.Success && int.TryParse(new string(count.Groups[1].Value.Where(char.IsDigit).ToArray()), out var reviews) ? reviews : null);
    }

    private static IEnumerable<int> ParseTagIds(string attributes)
    {
        var match = TagIdsRegex().Match(attributes);
        return match.Success
            ? match.Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse)
            : [];
    }

    private static string? Text(Regex regex, string html)
    {
        var match = regex.Match(html);
        if (!match.Success)
            return null;

        var text = WebUtility.HtmlDecode(match.Groups[1].Value).Trim();
        return text.Length > 0 ? text : null;
    }

    private static int? Number(Regex regex, string html)
    {
        var match = regex.Match(html);
        return match.Success && int.TryParse(match.Groups[1].Value, out var value) ? value : null;
    }

    [GeneratedRegex("""<a\s(?<attrs>[^>]*class="search_result_row[^>]*)>(?<body>.*?)</a>""", RegexOptions.Singleline)]
    private static partial Regex ResultRowRegex();

    [GeneratedRegex("""data-ds-itemkey="App_(\d+)""")]
    private static partial Regex AppIdRegex();

    [GeneratedRegex("""data-ds-tagids="\[([\d,]*)\]""")]
    private static partial Regex TagIdsRegex();

    [GeneratedRegex("""class="title">(.*?)</span>""", RegexOptions.Singleline)]
    private static partial Regex TitleRegex();

    [GeneratedRegex("""class="search_released[^"]*">(.*?)</div>""", RegexOptions.Singleline)]
    private static partial Regex ReleasedRegex();

    [GeneratedRegex("""class="search_review_summary[^"]*"\s+data-tooltip-html="([^"]*)""")]
    private static partial Regex ReviewRegex();

    [GeneratedRegex(@"(\d+)%")]
    private static partial Regex ReviewPercentRegex();

    [GeneratedRegex(@"\d+%\D+?([\d][\d\s.,]*)")]
    private static partial Regex ReviewCountRegex();

    [GeneratedRegex("""data-price-final="(\d+)""")]
    private static partial Regex PriceFinalRegex();

    [GeneratedRegex("""data-discount="(\d+)""")]
    private static partial Regex DiscountRegex();

    [GeneratedRegex("""class="discount_final_price[^"]*">([^<]*)<""")]
    private static partial Regex FinalPriceTextRegex();

    [GeneratedRegex("""class="discount_original_price">([^<]*)<""")]
    private static partial Regex OriginalPriceTextRegex();
}
