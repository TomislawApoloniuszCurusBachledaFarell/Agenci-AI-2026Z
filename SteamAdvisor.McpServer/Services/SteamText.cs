namespace SteamAdvisor.McpServer.Services;

public static class SteamText
{
    /// <summary>
    /// Klucz do porównywania nazw: same litery i cyfry, małymi literami.
    /// Dzięki temu "ELDEN RING" = "Elden Ring", "Hades™" = "Hades", a "Co-op" = "coop".
    /// </summary>
    public static string NormalizeKey(string text) =>
        new(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
