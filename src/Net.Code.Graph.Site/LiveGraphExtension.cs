using System.Globalization;
using System.Net;
using System.Text.Json;
using CoCreative.DocSite;

namespace Net.Code.Graph.Site;

/// <summary>
/// What this site adds to CoCreative.DocSite: a <c>dot live</c> block becomes its source next to the interactive
/// graph view (written to <c>views/</c>) with a link into the playground, and <c>llms.txt</c> describes JSON and CSV
/// sample graphs.
/// </summary>
internal sealed class LiveGraphExtension : ISiteExtension
{
    private readonly Dictionary<string, (string? Html, string? Error)> _views = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public string? Stylesheet => Css;

    /// <inheritdoc />
    public string? RenderCodeBlock(SiteCodeBlock block)
    {
        var options = LiveOptions.Parse(block.Language, block.Arguments);
        if (options is null)
        {
            return null;
        }

        var fileName = LiveGraph.FileName(block.Code);
        if (!_views.TryGetValue(fileName, out var view))
        {
            _views[fileName] = view = LiveGraph.Render(block.Code);
        }

        if (view.Error is not null)
        {
            block.AddError($"a live graph cannot be read: {view.Error}");
        }

        var viewUrl = WebUtility.HtmlEncode($"{block.Root}views/{fileName}{options.Fragment}");
        var playgroundUrl = WebUtility.HtmlEncode($"{block.Root}playground/{LiveGraph.PlaygroundQuery(block.Code, options, block.Samples)}");
        var height = options.Height.ToString(CultureInfo.InvariantCulture);
        // The view takes the full width: below 720 pixels the graph view switches to its compact phone layout.
        return (options.Bare ? "<figure class=\"live-graph bare\">" : "<figure class=\"live-graph\">")
            + $"<div class=\"live-view\" style=\"--live-height:{height}px\">"
            + $"<iframe loading=\"lazy\" title=\"Interactive graph view\" src=\"{viewUrl}\"></iframe>"
            + "</div><figcaption>"
            + $"<a class=\"button primary\" href=\"{playgroundUrl}\">Open in playground</a>"
            + $"<a class=\"button\" href=\"{viewUrl}\" target=\"_blank\" rel=\"noopener\">Full screen</a>"
            + "<span class=\"live-hint\">Click a vertex, then another. Keys 1–8 switch views.</span>"
            + "</figcaption><details class=\"live-source\"><summary>The graph in DOT</summary>"
            + SiteCodeBlock.RenderCode("dot", block.Code)
            + "</details></figure>\n";
    }

    /// <inheritdoc />
    public string? DescribeSample(string fileName, string content) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".json" => JsonGraphLabel(content),
        ".csv" => content.ReplaceLineEndings("\n").Split('\n')[0].Trim().TrimStart('\uFEFF') is { Length: > 0 } header
            ? $"Edge list with the columns {string.Join(", ", header.Split(',').Select(column => column.Trim()))}."
            : null,
        _ => null,
    };

    /// <inheritdoc />
    public void Complete(SiteOutput output)
    {
        var count = 0;
        foreach (var (fileName, view) in _views)
        {
            if (view.Html is not null)
            {
                output.AddFile($"views/{fileName}", view.Html);
                count++;
            }
        }

        output.AddSummary($"{count.ToString(CultureInfo.InvariantCulture)} live graph views");
    }

    private static string? JsonGraphLabel(string content)
    {
        try
        {
            using var json = JsonDocument.Parse(content);
            return json.RootElement.TryGetProperty("graph", out var graph) &&
                graph.TryGetProperty("label", out var label) &&
                label.ValueKind == JsonValueKind.String
                ? label.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private const string Css = """

        .live-graph { margin: 1.6rem 0 1.8rem; border: 1px solid var(--line); border-radius: 14px; overflow: hidden; background: var(--panel); }
        .prose .live-graph { margin-left: min(0px, calc((48rem - 100%) / 2)); }
        .live-graph .live-source { border-top: 1px solid var(--line); }
        .live-graph .live-source summary { cursor: pointer; padding: .55rem .9rem; color: var(--muted); font-size: .85rem; font-weight: 600; }
        .live-graph .live-source summary:hover { color: var(--heading); }
        .live-graph .live-source .code-block { margin: 0; border: 0; border-top: 1px solid var(--line); border-radius: 0; }
        .live-graph .live-source pre { max-height: 24rem; overflow: auto; }
        .live-view { height: max(520px, var(--live-height, 520px)); background: #131226; }
        .live-view iframe { width: 100%; height: 100%; border: 0; display: block; }
        .live-graph figcaption { display: flex; flex-wrap: wrap; align-items: center; gap: .5rem; padding: .6rem .8rem; border-top: 1px solid var(--line); background: var(--bg-soft); font-size: .85rem; }
        .live-hint { margin-left: auto; color: var(--muted); font-size: .82rem; }
        .live-graph.bare .live-source { display: none; }
        .hero .live-graph { margin: 0; }
        .hero .live-view { height: clamp(380px, 46vw, 640px); }
        .hero .live-graph figcaption { display: none; }
        @media (max-width: 900px) {
          .live-hint { display: none; }
        }
        @media print { .live-view { display: none; } }

        """;
}
