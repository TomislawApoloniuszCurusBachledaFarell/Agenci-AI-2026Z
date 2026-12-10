namespace SteamAdvisor.McpServer.Services;

/// <summary>
/// Dane jednej gry z listy wyników wyszukiwania Steama — bez logiki i bez formatowania.
/// Parser (<see cref="SteamStoreSearch"/>) je wypełnia, a narzędzia decydują, jak je pokazać modelowi.
/// </summary>
public sealed record GameSummary(
    long AppId,
    string Name,
    string? ReleaseDate,
    string? ReviewSummary,
    int? ReviewPercent,
    int? ReviewCount,
    decimal? Price,
    string? PriceText,
    string? OriginalPriceText,
    int DiscountPercent,
    IReadOnlyList<string> Tags);
