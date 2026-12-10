using System.Globalization;
using System.Text;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Spectre.Console;
using Spectre.Console.Rendering;
using MdTable = Markdig.Extensions.Tables.Table;
using MdTableCell = Markdig.Extensions.Tables.TableCell;
using MdTableRow = Markdig.Extensions.Tables.TableRow;
using SpectreTable = Spectre.Console.Table;

namespace SteamAdvisor.App.Rendering;
public static class MarkdownConsoleRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseGridTables()
        .UseEmphasisExtras()
        .UseAutoLinks()
        .Build();

    public static void Write(string? markdown, IAnsiConsole? console = null)
    {
        console ??= AnsiConsole.Console;
        if (string.IsNullOrWhiteSpace(markdown))
            return;

        try
        {
            console.Write(Render(markdown));
            console.WriteLine();
        }
        catch (Exception)
        {
            // Formatowanie nie może zgubić odpowiedzi — w razie błędu wypisz surowy tekst.
            console.WriteLine(markdown);
        }
    }

    public static IRenderable Render(string markdown)
    {
        var document = Markdown.Parse(markdown, Pipeline);
        return RenderBlocks(document, separateWithBlankLine: true);
    }

    private static IRenderable RenderBlocks(ContainerBlock container, bool separateWithBlankLine)
    {
        var items = new List<IRenderable>();
        foreach (var block in container)
        {
            var renderable = RenderBlock(block);
            if (renderable is null)
                continue;

            if (separateWithBlankLine && items.Count > 0)
                items.Add(Text.Empty);

            items.Add(renderable);
        }

        return items.Count == 1 ? items[0] : new Rows(items);
    }

    private static IRenderable? RenderBlock(Block block) => block switch
    {
        HeadingBlock heading => RenderHeading(heading),
        ParagraphBlock paragraph => new Markup(RenderInlines(paragraph.Inline)),
        ListBlock list => RenderList(list),
        QuoteBlock quote => new Panel(RenderBlocks(quote, separateWithBlankLine: true))
            .Border(BoxBorder.Square)
            .BorderColor(Color.Grey),
        MdTable table => RenderTable(table),
        CodeBlock code => RenderCode(code),
        ThematicBreakBlock => new Rule().RuleStyle(Style.Parse("grey")),
        LinkReferenceDefinitionGroup => null,
        LeafBlock leaf => new Text(LeafText(leaf)),
        ContainerBlock container => RenderBlocks(container, separateWithBlankLine: true),
        _ => null
    };

    private static IRenderable RenderHeading(HeadingBlock heading)
    {
        var style = heading.Level switch
        {
            1 => "bold underline yellow",
            2 => "bold yellow",
            _ => "bold"
        };

        return new Markup($"[{style}]{RenderInlines(heading.Inline)}[/]");
    }

    private static IRenderable RenderList(ListBlock list)
    {
        var grid = new Grid();
        grid.AddColumn(new GridColumn().NoWrap().PadLeft(1).PadRight(1));
        grid.AddColumn(new GridColumn().PadRight(0));

        var number = 1;
        if (list.IsOrdered && int.TryParse(list.OrderedStart, NumberStyles.Integer, CultureInfo.InvariantCulture, out var start))
            number = start;

        foreach (var item in list.OfType<ListItemBlock>())
        {
            var marker = list.IsOrdered ? $"{number++}." : "•";
            grid.AddRow(new Markup($"[cyan]{marker}[/]"), RenderBlocks(item, separateWithBlankLine: false));
        }

        return grid;
    }

    private static IRenderable RenderTable(MdTable source)
    {
        var rows = source.OfType<MdTableRow>().ToList();
        var columnCount = Math.Max(
            source.ColumnDefinitions.Count,
            rows.Count == 0 ? 0 : rows.Max(row => row.Count));
        if (columnCount == 0)
            return Text.Empty;

        var table = new SpectreTable()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Grey);

        var header = rows.FirstOrDefault(row => row.IsHeader);
        for (var column = 0; column < columnCount; column++)
        {
            var title = header is not null && column < header.Count
                ? $"[bold]{RenderCell((MdTableCell)header[column])}[/]"
                : string.Empty;

            var tableColumn = new TableColumn(new Markup(title));
            if (column < source.ColumnDefinitions.Count)
            {
                tableColumn.Alignment = source.ColumnDefinitions[column].Alignment switch
                {
                    TableColumnAlign.Center => Justify.Center,
                    TableColumnAlign.Right => Justify.Right,
                    _ => Justify.Left
                };
            }

            table.AddColumn(tableColumn);
        }

        if (header is null)
            table.HideHeaders();

        foreach (var row in rows.Where(row => !ReferenceEquals(row, header)))
        {
            var cells = new IRenderable[columnCount];
            for (var column = 0; column < columnCount; column++)
            {
                cells[column] = column < row.Count
                    ? new Markup(RenderCell((MdTableCell)row[column]))
                    : Text.Empty;
            }

            table.AddRow(cells);
        }

        return table;
    }

    private static string RenderCell(MdTableCell cell)
    {
        var parts = cell.OfType<LeafBlock>().Select(leaf => leaf.Inline is null
            ? Markup.Escape(LeafText(leaf))
            : RenderInlines(leaf.Inline));

        return string.Join("\n", parts);
    }

    private static IRenderable RenderCode(CodeBlock code)
    {
        var panel = new Panel(new Text(LeafText(code).TrimEnd()))
            .Border(BoxBorder.Rounded)
            .BorderColor(Color.Grey);

        if (code is FencedCodeBlock { Info.Length: > 0 } fenced)
            panel.Header(Markup.Escape(fenced.Info!));

        return panel;
    }

    private static string LeafText(LeafBlock leaf)
    {
        if (leaf.Lines.Lines is null)
            return string.Empty;

        var text = new StringBuilder();
        for (var index = 0; index < leaf.Lines.Count; index++)
        {
            if (index > 0)
                text.Append('\n');
            text.Append(leaf.Lines.Lines[index].Slice.ToString());
        }

        return text.ToString();
    }

    private static string RenderInlines(ContainerInline? container)
    {
        if (container is null)
            return string.Empty;

        var markup = new StringBuilder();
        foreach (var inline in container)
            AppendInline(markup, inline);

        return markup.ToString();
    }

    private static void AppendInline(StringBuilder markup, Inline inline)
    {
        switch (inline)
        {
            case LiteralInline literal:
                markup.Append(Markup.Escape(literal.Content.ToString()));
                break;

            case EmphasisInline emphasis:
                var style = emphasis.DelimiterChar switch
                {
                    '~' => "strikethrough",
                    _ when emphasis.DelimiterCount >= 2 => "bold",
                    _ => "italic"
                };
                markup.Append('[').Append(style).Append(']')
                    .Append(RenderInlines(emphasis))
                    .Append("[/]");
                break;

            case CodeInline code:
                markup.Append("[aqua]").Append(Markup.Escape(code.Content)).Append("[/]");
                break;

            case LinkInline link:
                AppendLink(markup, link);
                break;

            case AutolinkInline autolink:
                markup.Append("[underline]").Append(Markup.Escape(autolink.Url)).Append("[/]");
                break;

            case LineBreakInline:
                markup.Append('\n');
                break;

            case HtmlEntityInline entity:
                markup.Append(Markup.Escape(entity.Transcoded.ToString()));
                break;

            case HtmlInline html:
                markup.Append(IsLineBreakTag(html.Tag) ? "\n" : Markup.Escape(html.Tag));
                break;

            case ContainerInline container:
                markup.Append(RenderInlines(container));
                break;
        }
    }

    private static void AppendLink(StringBuilder markup, LinkInline link)
    {
        var label = RenderInlines(link);
        var url = link.GetDynamicUrl?.Invoke() ?? link.Url ?? string.Empty;

        if (link.IsImage)
        {
            markup.Append("[dim]obraz: [/]").Append(label);
            return;
        }

        if (label.Length == 0)
        {
            markup.Append("[underline]").Append(Markup.Escape(url)).Append("[/]");
            return;
        }

        markup.Append("[underline]").Append(label).Append("[/]");
        if (url.Length > 0 && !string.Equals(label, Markup.Escape(url), StringComparison.Ordinal))
            markup.Append(" [dim](").Append(Markup.Escape(url)).Append(")[/]");
    }

    private static bool IsLineBreakTag(string tag) =>
        tag.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Equals("<br>", StringComparison.OrdinalIgnoreCase)
        || tag.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Equals("<br/>", StringComparison.OrdinalIgnoreCase);
}
