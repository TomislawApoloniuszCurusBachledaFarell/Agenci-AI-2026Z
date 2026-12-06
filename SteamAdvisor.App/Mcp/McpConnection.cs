using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Spectre.Console;

namespace SteamAdvisor.App.Mcp;

/// <summary>
/// Połączenie z serwerem MCP SteamAdvisora: jego narzędzia i specyfikacja sprzętu użytkownika.
/// Gdy serwer jest niedostępny, aplikacja działa dalej bez narzędzi.
/// </summary>
public sealed class McpConnection : IAsyncDisposable
{
    private const string UserHardwareUri = "hardware://user/specs";

    private readonly McpClient? _client;

    private McpConnection(McpClient? client, IReadOnlyList<AITool> tools, string? userHardware)
    {
        _client = client;
        Tools = tools;
        UserHardware = userHardware;
    }

    public IReadOnlyList<AITool> Tools { get; }

    public string? UserHardware { get; }

    public static async Task<McpConnection> ConnectAsync(IConfiguration configuration)
    {
        McpClient? client = null;
        try
        {
            var serverDll = configuration["Mcp:ServerPath"]
                ?? Path.Combine(AppContext.BaseDirectory, "SteamAdvisor.McpServer.dll");
            if (!File.Exists(serverDll))
                throw new FileNotFoundException($"Nie znaleziono serwera MCP: {serverDll}");

            client = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
            {
                Command = "dotnet",
                Arguments = [serverDll]
            }));

            var hardware = await client.ReadResourceAsync(UserHardwareUri);
            var tools = await client.ListToolsAsync();
            return new McpConnection(client, [.. tools], (hardware.Contents.FirstOrDefault() as TextResourceContents)?.Text);
        }
        catch (Exception ex)
        {
            if (client is not null)
                await client.DisposeAsync();

            AnsiConsole.MarkupLine($"[olive]  [[MCP]] Uwaga: Nie udało się połączyć z serwerem MCP: {Markup.Escape(ex.Message)}[/]");
            AnsiConsole.WriteLine();
            return new McpConnection(null, [], null);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_client is not null)
            await _client.DisposeAsync();
    }
}
