using System.Net;
using Markdig.Extensions.Yaml;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace Net.Code.Graph.Site;

/// <summary>
/// Renders fenced code blocks with build-time highlighting, a language label and a copy button. A <c>dot live</c>
/// block becomes a live graph: the source next to its interactive view, linked to the playground. A block with
/// <c>tab="Name"</c> joins the blocks around it in a tab strip (the page script groups them).
/// </summary>
internal sealed class SiteCodeBlockRenderer(SiteRenderContext context) : HtmlObjectRenderer<CodeBlock>
{
    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["csharp"] = "C#",
        ["cs"] = "C#",
        ["bash"] = "Shell",
        ["sh"] = "Shell",
        ["shell"] = "Shell",
        ["console"] = "Shell",
        ["powershell"] = "PowerShell",
        ["pwsh"] = "PowerShell",
        ["dot"] = "DOT",
        ["json"] = "JSON",
        ["xml"] = "XML",
        ["graphml"] = "GraphML",
        ["gml"] = "GML",
        ["md"] = "Markdown",
        ["html"] = "HTML",
    };

    protected override void Write(HtmlRenderer renderer, CodeBlock block)
    {
        if (block is YamlFrontMatterBlock)
        {
            return;
        }

        var fenced = block as FencedCodeBlock;
        var language = fenced?.Info is { Length: > 0 } info ? info : null;
        var code = block.Lines.ToString().ReplaceLineEndings("\n");
        var live = LiveOptions.Parse(language, fenced?.Arguments);
        if (live is not null)
        {
            WriteLive(renderer, code, live);
            return;
        }

        var tab = Argument(fenced?.Arguments, "tab");
        renderer.Write("<div class=\"code-block\"");
        if (tab is not null)
        {
            renderer.Write($" data-tab=\"{WebUtility.HtmlEncode(tab)}\"");
        }

        renderer.Write('>');
        WriteHead(renderer, language);
        WritePre(renderer, code, language);
        renderer.WriteLine("</div>");
    }

    private void WriteLive(HtmlRenderer renderer, string code, LiveOptions options)
    {
        var view = context.AddView(code);
        if (view.Error is not null)
        {
            context.Errors.Add($"{context.Page.Source}: a live graph cannot be read: {view.Error}");
        }

        var root = SitePaths.Root(context.Page.Output);
        var viewUrl = $"{root}views/{view.FileName}{options.Fragment}";
        var playgroundUrl = $"{root}playground/{LiveGraph.PlaygroundQuery(code, options, context.Samples)}";
        // The view takes the full width: below 720 pixels the graph view switches to its compact phone layout.
        renderer.Write(options.Bare ? "<figure class=\"live-graph bare\">" : "<figure class=\"live-graph\">");
        renderer.Write($"<div class=\"live-view\" style=\"--live-height:{options.Height}px\">");
        renderer.Write($"<iframe loading=\"lazy\" title=\"Interactive graph view\" src=\"{WebUtility.HtmlEncode(viewUrl)}\"></iframe>");
        renderer.Write("</div>");
        renderer.Write("<figcaption>");
        renderer.Write($"<a class=\"button primary\" href=\"{WebUtility.HtmlEncode(playgroundUrl)}\">Open in playground</a>");
        renderer.Write($"<a class=\"button\" href=\"{WebUtility.HtmlEncode(viewUrl)}\" target=\"_blank\" rel=\"noopener\">Full screen</a>");
        renderer.Write("<span class=\"live-hint\">Click a vertex, then another. Keys 1–8 switch views.</span>");
        renderer.Write("</figcaption>");
        renderer.Write("<details class=\"live-source\"><summary>The graph in DOT</summary><div class=\"code-block\">");
        WriteHead(renderer, "dot");
        WritePre(renderer, code, "dot");
        renderer.WriteLine("</div></details></figure>");
    }

    private static void WriteHead(HtmlRenderer renderer, string? language)
    {
        var label = language is not null && Labels.TryGetValue(language, out var known) ? known : language?.ToUpperInvariant();
        renderer.Write("<div class=\"code-head\">");
        if (label is not null)
        {
            renderer.Write($"<span class=\"lang\">{WebUtility.HtmlEncode(label)}</span>");
        }

        renderer.Write("<button type=\"button\" class=\"copy\" aria-label=\"Copy code\">Copy</button></div>");
    }

    private static void WritePre(HtmlRenderer renderer, string code, string? language)
    {
        var css = language is null ? string.Empty : $" class=\"language-{WebUtility.HtmlEncode(language.ToLowerInvariant())}\"";
        renderer.Write($"<pre><code{css}>");
        renderer.Write(Highlighter.ToHtml(code.TrimEnd('\n'), language));
        renderer.Write("</code></pre>");
    }

    private static string? Argument(string? arguments, string name)
    {
        if (arguments is null)
        {
            return null;
        }

        var marker = name + "=";
        var start = arguments.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        var value = arguments[(start + marker.Length)..];
        if (value.StartsWith('"'))
        {
            var end = value.IndexOf('"', 1);
            return end < 0 ? value[1..] : value[1..end];
        }

        var space = value.IndexOf(' ', StringComparison.Ordinal);
        return space < 0 ? value : value[..space];
    }
}

/// <summary>What the code block renderer needs to know about the page it renders, and what it reports back.</summary>
internal sealed class SiteRenderContext(IReadOnlyDictionary<string, string> samples, List<string> errors)
{
    private readonly Dictionary<string, (string FileName, string? Html, string? Error)> _views = new(StringComparer.Ordinal);

    /// <summary>Gets or sets the page being rendered.</summary>
    public SitePage Page { get; set; } = null!;

    /// <summary>Gets the playground samples, by name.</summary>
    public IReadOnlyDictionary<string, string> Samples { get; } = samples;

    /// <summary>Gets the list that build errors are added to.</summary>
    public List<string> Errors { get; } = errors;

    /// <summary>Gets the views to write, by file name.</summary>
    public IEnumerable<(string FileName, string Html)> Views =>
        _views.Values.Where(view => view.Html is not null).Select(view => (view.FileName, view.Html!));

    /// <summary>Renders the view of a live graph once per distinct text.</summary>
    public (string FileName, string? Error) AddView(string code)
    {
        var fileName = LiveGraph.FileName(code);
        if (!_views.TryGetValue(fileName, out var view))
        {
            var (html, error) = LiveGraph.Render(code);
            view = (fileName, html, error);
            _views[fileName] = view;
        }

        return (view.FileName, view.Error);
    }
}
