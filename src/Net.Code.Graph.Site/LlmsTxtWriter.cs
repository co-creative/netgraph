using System.Text;
using System.Text.Json;
using Markdig.Extensions.Yaml;
using Markdig.Syntax;

namespace Net.Code.Graph.Site;

/// <summary>
/// Writes the site for agents, following the llms.txt convention: <c>llms.txt</c>, an index of the listed pages with
/// a one-line summary each and the sample graphs; <c>llms-full.txt</c>, every listed page's Markdown in one file; and
/// the Markdown copy of each page, published next to its HTML.
/// </summary>
internal static class LlmsTxtWriter
{
    /// <summary>The longest summary in <c>llms.txt</c>, in characters.</summary>
    public const int SummaryLength = 200;

    /// <summary>
    /// Writes <c>llms.txt</c>: the site title and description, a heading per navigation section with a link to the
    /// Markdown copy of each listed page, then an <c>Optional</c> section with the sample graphs.
    /// </summary>
    /// <param name="navigation">The resolved navigation.</param>
    /// <param name="samples">The sample graphs by file name, such as <c>city-routes.dot</c>, with their text.</param>
    public static string Index(SiteNavigation navigation, IReadOnlyDictionary<string, string> samples)
    {
        var config = navigation.Config;
        var text = new StringBuilder();
        text.Append($"# {config.Title}\n\n> {config.Description}\n");
        foreach (var (section, entries) in navigation.Sections)
        {
            text.Append($"\n## {section.Title}\n\n");
            foreach (var entry in entries.Where(entry => entry.Page is not null))
            {
                var summary = Summary(entry.Page!);
                text.Append($"- [{entry.Title}]({config.SiteUrl}{entry.Page!.Source})");
                text.Append(summary.Length == 0 ? "\n" : $": {summary}\n");
            }
        }

        if (config.SampleFolder is { } folder && samples.Count > 0)
        {
            text.Append("\n## Optional\n\n");
            foreach (var (file, content) in samples.OrderBy(sample => sample.Key, StringComparer.Ordinal))
            {
                text.Append($"- [{file}]({config.SiteUrl}{folder.TrimEnd('/')}/{file}): {SampleDescription(file, content) ?? file}\n");
            }
        }

        return text.ToString();
    }

    /// <summary>
    /// Writes <c>llms-full.txt</c>: every listed page in navigation order, each under a <c># title</c> line and a line
    /// with its address, without front matter and with every relative link made absolute.
    /// </summary>
    public static string Full(SiteNavigation navigation)
    {
        var siteUrl = navigation.Config.SiteUrl;
        var text = new StringBuilder();
        foreach (var entry in navigation.PageOrder)
        {
            var page = entry.Page!;
            var body = Rewrite(page, link => link.Absolute(page, siteUrl));
            if (page.Document.Descendants<YamlFrontMatterBlock>().FirstOrDefault() is { } frontMatter)
            {
                body = body[(frontMatter.Span.End + 1)..];
            }

            text.Append($"# {entry.Title}\n{siteUrl}{page.Url}\n\n{body.Trim('\n')}\n\n");
        }

        return text.ToString().TrimEnd('\n') + "\n";
    }

    /// <summary>The Markdown copy of a page: its source with links to other pages pointing at their Markdown copies.</summary>
    public static string MarkdownCopy(SitePage page) => Rewrite(page, link => link.ForMarkdown(page));

    /// <summary>
    /// The summary of a page: its front matter <c>description</c>, else the plain text of its first paragraph, cut at a
    /// word boundary to at most <see cref="SummaryLength"/> characters.
    /// </summary>
    public static string Summary(SitePage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        var text = page.FrontMatter.TryGetValue("description", out var description)
            ? description
            : SiteBuilder.InlineText(page.Document.Descendants<ParagraphBlock>().FirstOrDefault()?.Inline);
        text = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (text.Length <= SummaryLength)
        {
            return text;
        }

        var cut = text.LastIndexOf(' ', SummaryLength - 1);
        return (cut > 0 ? text[..cut] : text[..(SummaryLength - 1)]).TrimEnd(',', ';', ':', '.') + "…";
    }

    /// <summary>The source of a page with each located link replaced by <paramref name="address"/>, where it differs.</summary>
    private static string Rewrite(SitePage page, Func<PageLink, string> address)
    {
        var text = new StringBuilder(page.Markdown);
        foreach (var link in page.Links.Where(link => link.Start >= 0).OrderByDescending(link => link.Start))
        {
            var replacement = address(link);
            if (replacement != link.Url)
            {
                text.Remove(link.Start, link.Url.Length).Insert(link.Start, replacement);
            }
        }

        return text.ToString();
    }

    /// <summary>
    /// What a sample holds: the comment a DOT file opens with, the <c>label</c> of a JSON Graph Format graph, or the
    /// columns of an edge list; <see langword="null"/> when the file has none of these.
    /// </summary>
    private static string? SampleDescription(string file, string content) => Path.GetExtension(file).ToLowerInvariant() switch
    {
        ".json" => JsonGraphLabel(content),
        ".csv" => content.ReplaceLineEndings("\n").Split('\n')[0].Trim().TrimStart('\uFEFF') is { Length: > 0 } header
            ? $"Edge list with the columns {string.Join(", ", header.Split(',').Select(column => column.Trim()))}."
            : null,
        _ => LeadingComment(content),
    };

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

    /// <summary>The text of the <c>//</c> comment lines a file opens with, joined into one line, or <see langword="null"/>.</summary>
    private static string? LeadingComment(string content)
    {
        var lines = content.ReplaceLineEndings("\n").Split('\n')
            .TakeWhile(line => line.TrimStart().StartsWith("//", StringComparison.Ordinal))
            .Select(line => line.TrimStart()[2..].Trim())
            .Where(line => line.Length > 0)
            .ToList();
        return lines.Count == 0 ? null : string.Join(' ', lines);
    }
}
