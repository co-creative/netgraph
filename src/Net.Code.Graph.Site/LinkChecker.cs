using System.Net;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Net.Code.Graph.Site;

/// <summary>
/// Checks every relative link and image in the generated site, in its HTML pages and in its Markdown copies: the file
/// must exist and, for a link with an anchor into a page, the page must have an element or heading with that id.
/// External addresses are not fetched.
/// </summary>
internal static partial class LinkChecker
{
    /// <summary>Checks the site in a folder: the links of its HTML pages and of its Markdown copies.</summary>
    /// <param name="output">The generated site.</param>
    /// <param name="optional">Top-level folders that may be missing when the check runs (published separately), such as <c>playground</c>.</param>
    /// <returns>One message per broken link.</returns>
    public static IReadOnlyList<string> Check(string output, IReadOnlyCollection<string> optional)
    {
        var errors = new List<string>();
        var ids = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (relative, url) in References(output, optional))
        {
            if (url.Length == 0 || Scheme().IsMatch(url) || url.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            var hash = url.IndexOf('#', StringComparison.Ordinal);
            var fragment = hash < 0 ? null : url[(hash + 1)..];
            var path = hash < 0 ? url : url[..hash];
            var query = path.IndexOf('?', StringComparison.Ordinal);
            path = query < 0 ? path : path[..query];

            string target;
            if (path.Length == 0)
            {
                target = relative;
            }
            else
            {
                var combined = SitePaths.Combine(SitePaths.FolderOf(relative), Uri.UnescapeDataString(path));
                if (combined is null)
                {
                    errors.Add($"{relative}: links above the site root: {url}");
                    continue;
                }

                target = combined.Length == 0 || combined.EndsWith('/') ? combined + "index.html" : combined;
            }

            var top = target.Split('/')[0];
            var full = Path.Combine(output, target);
            if (!File.Exists(full))
            {
                if (Directory.Exists(full) && File.Exists(Path.Combine(full, "index.html")))
                {
                    target += "/index.html";
                    full = Path.Combine(output, target);
                }
                else if (optional.Contains(top) && !Directory.Exists(Path.Combine(output, top)))
                {
                    continue;
                }
                else
                {
                    errors.Add($"{relative}: broken link {url}");
                    continue;
                }
            }

            // Fragments with '=' carry view state (#view=weak), not anchors.
            if (fragment is { Length: > 0 } && !fragment.Contains('=', StringComparison.Ordinal) &&
                (target.EndsWith(".html", StringComparison.Ordinal) || target.EndsWith(".md", StringComparison.Ordinal)))
            {
                if (!ids.TryGetValue(target, out var known))
                {
                    known = target.EndsWith(".md", StringComparison.Ordinal) ? HeadingIds(File.ReadAllText(full)) : ElementIds(File.ReadAllText(full));
                    ids[target] = known;
                }

                if (!known.Contains(Uri.UnescapeDataString(fragment)))
                {
                    errors.Add($"{relative}: broken anchor {url}");
                }
            }
        }

        return errors;
    }

    /// <summary>Every link of the HTML pages and Markdown copies of the site, with the file it is in.</summary>
    private static IEnumerable<(string File, string Url)> References(string output, IReadOnlyCollection<string> optional)
    {
        foreach (var file in Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(output, file).Replace('\\', '/');
            var markdown = relative.EndsWith(".md", StringComparison.Ordinal);
            if ((!markdown && !relative.EndsWith(".html", StringComparison.Ordinal)) ||
                relative == "404.html" || relative.StartsWith("views/", StringComparison.Ordinal) ||
                optional.Any(folder => relative.StartsWith(folder + "/", StringComparison.Ordinal)))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            var urls = markdown
                ? Markdown.Parse(text, SiteBuilder.Pipeline).Descendants<LinkInline>().Select(link => link.Url ?? string.Empty)
                : Reference().Matches(text).Select(match => WebUtility.HtmlDecode(match.Groups["url"].Value));
            foreach (var url in urls)
            {
                yield return (relative, url);
            }
        }
    }

    private static HashSet<string> ElementIds(string html) =>
        [.. Id().Matches(html).Select(m => WebUtility.HtmlDecode(m.Groups[1].Value))];

    /// <summary>The anchors of a Markdown copy: its heading ids, as the HTML page has them, and ids of raw HTML elements.</summary>
    private static HashSet<string> HeadingIds(string markdown)
    {
        var ids = ElementIds(markdown);
        ids.UnionWith(Markdown.Parse(markdown, SiteBuilder.Pipeline).Descendants<HeadingBlock>()
            .Select(heading => heading.GetAttributes().Id)
            .OfType<string>());
        return ids;
    }

    [GeneratedRegex("""(?:href|src)="(?<url>[^"]*)"|(?:href|src)='(?<url>[^']*)'""")]
    private static partial Regex Reference();

    [GeneratedRegex("""\sid="([^"]+)"|\sname="([^"]+)" """)]
    private static partial Regex Id();

    [GeneratedRegex("^[a-zA-Z][a-zA-Z0-9+.-]*:")]
    private static partial Regex Scheme();
}
