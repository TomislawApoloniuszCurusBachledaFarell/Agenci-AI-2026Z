using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Spectre.Console;
using SteamAdvisor.App.Configuration;
using SteamAdvisor.App.Mcp;
using SteamAdvisor.App.Rendering;

namespace SteamAdvisor.App;

internal class Program
{
    static async Task Main()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        IChatClient chatClient;
        try
        {
            chatClient = ChatClientFactory.Create(configuration);
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Błąd konfiguracji: {Markup.Escape(ex.Message)}[/]");
            return;
        }

        var chatOptions = ChatClientFactory.CreateChatOptions(configuration);
        PrintBanner(configuration, chatOptions);

        await using var mcp = await McpConnection.ConnectAsync(configuration);
        chatOptions.Tools = [.. mcp.Tools];
        chatOptions.Instructions = BuildInstructions(mcp.UserHardware);

        // Agent MAF sam dokłada wywoływanie narzędzi (FunctionInvokingChatClient),
        // a sesja przechowuje historię rozmowy zamiast ręcznej listy wiadomości.
        AIAgent agent = chatClient.AsAIAgent(new ChatClientAgentOptions
        {
            Name = "SteamAdvisor",
            ChatOptions = chatOptions,
            AIContextProviders = [CreateSkillsProvider()]
        });
        var session = await agent.CreateSessionAsync();

        while (ReadUserInput() is { } userInput)
        {
            AnsiConsole.MarkupLine("[yellow]SteamAdvisor:[/]");
            try
            {
                var response = await agent.RunAsync(userInput, session);
                PrintToolCalls(response);
                MarkdownConsoleRenderer.Write(response.Text);
            }
            catch (Exception ex)
            {
                PrintError(ex);
            }

            AnsiConsole.WriteLine();
        }

        AnsiConsole.MarkupLine("[aqua]Do zobaczenia![/]");
    }

    private static void PrintBanner(IConfiguration configuration, ChatOptions chatOptions)
    {
        var provider = configuration["AI:Provider"] ?? "?";
        var lines = new List<string>
        {
            "Write 'exit' to quit",
            $"Provider: {provider}",
            $"Model: {configuration[$"AI:{provider}:Model"]}"
        };
        if (chatOptions.Reasoning?.Effort is { } effort)
            lines.Add($"Reasoning: {effort}");

        AnsiConsole.Write(new Panel(new Text(string.Join('\n', lines), new Style(Color.Aqua)))
            .BorderColor(Color.Aqua));
        AnsiConsole.WriteLine();
    }

    private static string BuildInstructions(string? userHardware)
    {
        var systemPrompt = ReadPrompt("SystemPrompt.md");
        if (string.IsNullOrWhiteSpace(userHardware))
            return systemPrompt;

        return $"{systemPrompt}\n\nSpecyfikacja komputera użytkownika:\n{userHardware}\n\nUwzględniaj powyższe parametry sprzętowe przy rekomendowaniu gier oraz ocenie, czy dana gra zadziała na tym sprzęcie.";
    }

    /// <summary>Skille MAF: każdy podfolder Skills/ z plikiem SKILL.md to jeden skill wczytywany na żądanie modelu.</summary>
    private static AgentSkillsProvider CreateSkillsProvider() =>
        new(Path.Combine(AppContext.BaseDirectory, "Skills"), options: new AgentSkillsProviderOptions
        {
            // Konsola nie ma interfejsu do zatwierdzania wywołań, a oba narzędzia tylko czytają pliki skilli.
            DisableLoadSkillApproval = true,
            DisableReadSkillResourceApproval = true,
            SkillsInstructionPrompt = ReadPrompt("SkillsPrompt.md")
        });

    private static string ReadPrompt(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Prompts", fileName)).Trim();

    /// <summary>Zwraca kolejne pytanie użytkownika albo null, gdy chce zakończyć (exit lub koniec wejścia).</summary>
    private static string? ReadUserInput()
    {
        while (true)
        {
            AnsiConsole.Markup("[lime]>[/] ");
            var input = Console.ReadLine()?.Trim();
            if (input is null || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
                return null;

            if (input.Length > 0)
                return input;
        }
    }

    private static void PrintToolCalls(AgentResponse response)
    {
        var toolCalls = response.Messages
            .SelectMany(message => message.Contents)
            .OfType<FunctionCallContent>()
            .ToList();

        foreach (var call in toolCalls)
        {
            var arguments = call.Arguments?.Values.Select(value => value?.ToString()) ?? [];
            var label = call.Name switch
            {
                "load_skill" => $"skill: {string.Join(", ", arguments)}",
                "read_skill_resource" => $"skill resource: {string.Join(", ", arguments)}",
                _ => $"used: {call.Name}({string.Join(", ", call.Arguments?.Select(argument => $"{argument.Key}=\"{argument.Value}\"") ?? [])})"
            };
            AnsiConsole.MarkupLine($"[aqua]  {Markup.Escape(label)}[/]");
        }

        if (toolCalls.Count > 0)
            AnsiConsole.WriteLine();
    }

    private static void PrintError(Exception ex)
    {
        AnsiConsole.MarkupLine($"[red]Błąd komunikacji z modelem: {Markup.Escape(ex.Message)}[/]");
        if (ex.InnerException is not null)
            AnsiConsole.MarkupLine($"[red]Inner: {Markup.Escape(ex.InnerException.Message)}[/]");
    }
}
