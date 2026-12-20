using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Extensions.Yaml;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Net.Code.Graph.Site;

/// <summary>The outcome of a build: the pages written and every problem found.</summary>
internal sealed record SiteBuildResult(int PageCount, int ViewCount, IReadOnlyList<string> Errors);

/// <summary>
/// Builds the documentation website from the Markdown in the docs folder: one HTML page per Markdown file with the
/// site layout, navigation and search, live graph views for <c>dot live</c> blocks, the docs folder's other files
/// copied as they are, and the Markdown sources with <c>llms.txt</c> and <c>llms-full.txt</c> for agents. Every link
/// is checked; a broken one is a build error.
/// </summary>
internal static partial class SiteBuilder
{
    /// <summary>The file in the docs folder that describes the site.</summary>
    public const string ConfigFileName = "site.json";

    /// <summary>Marks the start of the block in a page the site does not generate, such as the playground, that the build fills with the site header.</summary>
    public const string HeaderStart = "<!-- site:header -->";

    /// <summary>Marks the end of the block that <see cref="HeaderStart"/> starts.</summary>
    public const string HeaderEnd = "<!-- /site:header -->";

    /// <summary>The Markdown dialect of the docs folder.</summary>
    internal static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseYamlFrontMatter()
        .UsePipeTables()
        .UseAutoIdentifiers(AutoIdentifierOptions.GitHub)
        .UseEmphasisExtras()
        .UseTaskLists()
        .UseAutoLinks()
        .Build();

    /// <summary>
    /// Builds the site.
    /// </summary>
    /// <param name="docs">The docs folder, holding <c>site.json</c> and the Markdown.</param>
    /// <param name="output">The folder to write the site to. It is emptied first, except for <paramref name="keep"/>.</param>
    /// <param name="keep">Top-level folders of <paramref name="output"/> to leave alone, such as a published <c>playground</c>.</param>
    /// <param name="version">The latest version on nuget.org: shown next to the site title, and put in place of <c>{{version}}</c> in the pages.</param>
    public static SiteBuildResult Build(string docs, string output, IReadOnlyCollection<string>? keep = null, string? version = null)
    {
        docs = Path.GetFullPath(docs);
        output = Path.GetFullPath(output);
        keep ??= [];
        var repository = Path.GetDirectoryName(docs)!;
        var config = SiteConfig.Load(Path.Combine(docs, ConfigFileName));
        var errors = new List<string>();

        var pages = LoadPages(docs, errors, version);
        var navigation = new SiteNavigation(config, pages, errors);
        var sampleFiles = LoadSampleFiles(docs, config);
        var samples = sampleFiles.ToDictionary(pair => Path.GetFileNameWithoutExtension(pair.Key), pair => pair.Value, StringComparer.Ordinal);
        foreach (var page in pages.Values)
        {
            ResolveLinks(page, pages, config, docs, repository, samples, errors);
        }

        Clean(output, keep);
        var context = new SiteRenderContext(samples, errors);
        var layout = new SiteLayout(config, navigation, ThemeFile("layout.html"), ThemeFile("header.html"), version);
        foreach (var page in pages.Values)
        {
            context.Page = page;
            var html = layout.Render(page, RenderBody(page, context));
            Write(Path.Combine(output, page.Output), html);
        }

        var views = context.Views.ToList();
        foreach (var (fileName, html) in views)
        {
            Write(Path.Combine(output, "views", fileName), html);
        }

        CopyAssets(docs, output);
        foreach (var file in new[] { "site.css", "site.js" })
        {
            Write(Path.Combine(output, "assets", file), ThemeFile(file));
        }

        foreach (var page in pages.Values)
        {
            Write(Path.Combine(output, page.Source), LlmsTxtWriter.MarkdownCopy(page));
        }

        Write(Path.Combine(output, "llms.txt"), LlmsTxtWriter.Index(navigation, sampleFiles));
        Write(Path.Combine(output, "llms-full.txt"), LlmsTxtWriter.Full(navigation));
        Write(Path.Combine(output, "search.json"), SearchIndex(pages.Values, navigation));
        Write(Path.Combine(output, "404.html"), layout.RenderNotFound());
        Write(Path.Combine(output, ".nojekyll"), string.Empty);
        AddHeaders(output, config, layout, errors);
        errors.AddRange(LinkChecker.Check(output, [.. keep, .. config.OptionalFolders]));
        return new SiteBuildResult(pages.Count, views.Count, errors);
    }

    /// <summary>Maps a docs-relative Markdown path to its generated file: <c>README.md</c> becomes the folder index when the folder has no <c>index.md</c>.</summary>
    public static string OutputOf(string source, ISet<string> sources)
    {
        var folder = SitePaths.FolderOf(source);
        var name = source[folder.Length..];
        return string.Equals(name, "README.md", StringComparison.OrdinalIgnoreCase) && !sources.Contains(folder + "index.md")
            ? folder + "index.html"
            : source[..^3] + ".html";
    }

    /// <summary>
    /// Gives the pages the site does not generate the site header: for every tab that links to a folder of the site,
    /// such as <c>playground/</c>, the block between <see cref="HeaderStart"/> and <see cref="HeaderEnd"/> in that
    /// folder's <c>index.html</c> is replaced with the header, so the playground shows the same menu as the
    /// documentation. The markers stay, so a second build replaces the header again. A folder that is not there is left
    /// to the link check.
    /// </summary>
    private static void AddHeaders(string output, SiteConfig config, SiteLayout layout, List<string> errors)
    {
        foreach (var url in config.Tabs.Select(tab => tab.Url).OfType<string>())
        {
            if (url.Contains(':', StringComparison.Ordinal) || !url.EndsWith('/'))
            {
                continue;
            }

            var page = url + "index.html";
            var path = Path.Combine(output, page);
            if (!File.Exists(path))
            {
                continue;
            }

            var html = File.ReadAllText(path);
            var start = html.IndexOf(HeaderStart, StringComparison.Ordinal);
            var end = html.IndexOf(HeaderEnd, StringComparison.Ordinal);
            if (start < 0 || end < start)
            {
                errors.Add($"{page}: has no {HeaderStart} … {HeaderEnd} block for the site header.");
                continue;
            }

            start += HeaderStart.Length;
            Write(path, html[..start] + "\n" + layout.RenderHeader(page, url) + "\n  " + html[end..]);
        }
    }

    private static string ThemeFile(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Theme", name));

    /// <summary>Stands for the latest version on nuget.org in a page, such as in a package reference.</summary>
    public const string VersionPlaceholder = "{{version}}";

    private static Dictionary<string, SitePage> LoadPages(string docs, List<string> errors, string? version)
    {
        var sources = Directory.EnumerateFiles(docs, "*.md", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(docs, path).Replace('\\', '/'))
            .Where(path => !path.Split('/').Any(part => part.StartsWith('_') || part.StartsWith('.')))
            .Order(StringComparer.Ordinal)
            .ToList();
        var set = sources.ToHashSet(StringComparer.Ordinal);
        var pages = new Dictionary<string, SitePage>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            var markdown = File.ReadAllText(Path.Combine(docs, source));
            if (markdown.Contains(VersionPlaceholder, StringComparison.Ordinal))
            {
                if (version is null)
                {
                    errors.Add($"{source}: uses {VersionPlaceholder}, but the build was given no version (--version).");
                }
                else
                {
                    markdown = markdown.Replace(VersionPlaceholder, version, StringComparison.Ordinal);
                }
            }
            pages[source] = LoadPage(source, markdown, set, errors);
        }

        return pages;
    }

    /// <summary>Parses one Markdown page.</summary>
    /// <param name="source">The docs-relative path of the page.</param>
    /// <param name="markdown">The Markdown text.</param>
    /// <param name="sources">Every page path, to tell where the page is published.</param>
    /// <param name="errors">Receives the problems found.</param>
    public static SitePage LoadPage(string source, string markdown, ISet<string> sources, List<string> errors)
    {
        markdown = markdown.ReplaceLineEndings("\n");
        var document = Markdown.Parse(markdown, Pipeline);
        var frontMatter = ReadFrontMatter(document, markdown);
        var headings = document.Descendants<HeadingBlock>()
            .Select(heading => new PageHeading(heading.Level, heading.GetAttributes().Id ?? string.Empty, InlineText(heading.Inline)))
            .ToList();
        var title = frontMatter.TryGetValue("title", out var t) ? t
            : headings.FirstOrDefault(heading => heading.Level == 1)?.Text ?? Path.GetFileNameWithoutExtension(source);
        if (headings.Count(heading => heading.Level == 1) > 1)
        {
            errors.Add($"{source}: has more than one level-one heading.");
        }

        return new SitePage
        {
            Source = source,
            Output = OutputOf(source, sources),
            Markdown = markdown,
            Document = document,
            FrontMatter = frontMatter,
            Title = title,
            Headings = headings,
            Text = PlainText(markdown),
        };
    }

    /// <summary>The extensions of the files in the sample folder that the playground embeds as samples.</summary>
    private static readonly string[] SampleExtensions = [".dot", ".json", ".csv"];

    /// <summary>The sample graphs by file name, such as <c>city-routes.dot</c>, with their text.</summary>
    private static Dictionary<string, string> LoadSampleFiles(string docs, SiteConfig config)
    {
        if (config.SampleFolder is null)
        {
            return [];
        }

        var folder = Path.Combine(docs, config.SampleFolder);
        return Directory.EnumerateFiles(folder)
            .Where(path => SampleExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .ToDictionary(path => Path.GetFileName(path), File.ReadAllText, StringComparer.Ordinal);
    }

    private static Dictionary<string, string> ReadFrontMatter(MarkdownDocument document, string markdown)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        if (document.Descendants<YamlFrontMatterBlock>().FirstOrDefault() is not { } block)
        {
            return values;
        }

        foreach (var line in markdown.Substring(block.Span.Start, block.Span.Length).ReplaceLineEndings("\n").Split('\n'))
        {
            var separator = line.IndexOf(':', StringComparison.Ordinal);
            if (separator > 0 && !line.StartsWith('-'))
            {
                values[line[..separator].Trim()] = line[(separator + 1)..].Trim().Trim('"');
            }
        }

        return values;
    }

    /// <summary>
    /// Resolves the links of a page against the site and points them at the HTML pages: Markdown pages become their
    /// HTML pages, files outside the docs folder and folders become repository links and links to the published site
    /// become relative. Reports links to files that do not exist.
    /// </summary>
    private static void ResolveLinks(
        SitePage page,
        IReadOnlyDictionary<string, SitePage> pages,
        SiteConfig config,
        string docs,
        string repository,
        IReadOnlyDictionary<string, string> samples,
        List<string> errors)
    {
        foreach (var link in page.Document.Descendants<LinkInline>())
        {
            if (string.IsNullOrEmpty(link.Url))
            {
                continue;
            }

            var start = link.UrlSpan.Length == link.Url.Length && string.CompareOrdinal(page.Markdown, link.UrlSpan.Start, link.Url, 0, link.Url.Length) == 0
                ? link.UrlSpan.Start
                : -1;
            var resolved = Resolve(page, link.Url, start, pages, config, docs, repository, samples, errors);
            page.Links.Add(resolved);
            link.Url = resolved.ForHtml(page);
        }
    }

    private static PageLink Resolve(
        SitePage page,
        string url,
        int start,
        IReadOnlyDictionary<string, SitePage> pages,
        SiteConfig config,
        string docs,
        string repository,
        IReadOnlyDictionary<string, string> samples,
        List<string> errors)
    {
        if (url.StartsWith(config.SiteUrl, StringComparison.OrdinalIgnoreCase))
        {
            CheckPlayground(page, url[config.SiteUrl.Length..], samples, errors);
            return new PageLink(url, start, PageLinkKind.Site, url[config.SiteUrl.Length..]);
        }

        if (url.StartsWith('#'))
        {
            return new PageLink(url, start, PageLinkKind.Anchor);
        }

        if (url.Contains(':', StringComparison.Ordinal) || url.StartsWith('/'))
        {
            return new PageLink(url, start, PageLinkKind.External);
        }

        var folder = SitePaths.FolderOf(page.Source);
        var (path, suffix) = SplitSuffix(url);
        var resolved = SitePaths.Combine(folder, Uri.UnescapeDataString(path));
        if (resolved is null)
        {
            // Above the docs folder: link to the file in the repository.
            var inRepository = SitePaths.Combine("docs/" + folder, Uri.UnescapeDataString(path));
            var full = inRepository is null ? null : Path.Combine(repository, inRepository);
            if (full is null || (!File.Exists(full) && !Directory.Exists(full)))
            {
                errors.Add($"{page.Source}: links to {url}, which does not exist.");
                return new PageLink(url, start, PageLinkKind.External);
            }

            var kind = Directory.Exists(full) ? "tree" : "blob";
            return new PageLink(url, start, PageLinkKind.Repository, $"{config.Repository}/{kind}/{config.Branch}/{inRepository!.TrimEnd('/')}{suffix}");
        }

        if (pages.TryGetValue(resolved, out var target) ||
            pages.TryGetValue(resolved.TrimEnd('/') + "/README.md", out target) ||
            pages.TryGetValue(resolved.TrimEnd('/') + "/index.md", out target))
        {
            return new PageLink(url, start, PageLinkKind.Page, Suffix: suffix, Page: target);
        }

        if (resolved.StartsWith("playground/", StringComparison.Ordinal) || resolved == "playground")
        {
            CheckPlayground(page, resolved + suffix, samples, errors);
            return new PageLink(url, start, PageLinkKind.File, resolved, suffix);
        }

        var file = Path.Combine(docs, resolved);
        if (Directory.Exists(file))
        {
            return new PageLink(url, start, PageLinkKind.Repository, $"{config.Repository}/tree/{config.Branch}/docs/{resolved.TrimEnd('/')}");
        }

        if (!File.Exists(file))
        {
            errors.Add($"{page.Source}: links to {url}, which does not exist.");
            return new PageLink(url, start, PageLinkKind.External);
        }

        return new PageLink(url, start, PageLinkKind.File, resolved, suffix);
    }

    private static void CheckPlayground(SitePage page, string url, IReadOnlyDictionary<string, string> samples, List<string> errors)
    {
        var match = SampleParameter().Match(url);
        if (url.StartsWith("playground", StringComparison.Ordinal) && match.Success && !samples.ContainsKey(Uri.UnescapeDataString(match.Groups[1].Value)))
        {
            errors.Add($"{page.Source}: links to playground sample '{match.Groups[1].Value}', which does not exist.");
        }
    }

    private static (string Path, string Suffix) SplitSuffix(string url)
    {
        var index = url.IndexOfAny(['?', '#']);
        return index < 0 ? (url, string.Empty) : (url[..index], url[index..]);
    }

    private static string RenderBody(SitePage page, SiteRenderContext context)
    {
        using var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer);
        Pipeline.Setup(renderer);
        renderer.ObjectRenderers.RemoveAll(r => r is CodeBlockRenderer);
        renderer.ObjectRenderers.Insert(0, new SiteCodeBlockRenderer(context));
        renderer.Render(page.Document);
        writer.Flush();
        return writer.ToString();
    }

    private static void CopyAssets(string docs, string output)
    {
        foreach (var file in Directory.EnumerateFiles(docs, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(docs, file).Replace('\\', '/');
            if (relative.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ||
                relative == ConfigFileName ||
                relative.EndsWith(".log", StringComparison.OrdinalIgnoreCase) ||
                relative.Split('/').Any(part => part.StartsWith('_') || part.StartsWith('.')))
            {
                continue;
            }

            var target = Path.Combine(output, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }

    private static string SearchIndex(IEnumerable<SitePage> pages, SiteNavigation navigation)
    {
        var entries = pages
            .Where(page => !navigation.IsUnlisted(page))
            .Select(page => new
            {
                t = page.Title,
                u = page.Url,
                s = navigation.SectionOf(page)?.Title ?? string.Empty,
                w = navigation.SectionOf(page)?.SearchWeight ?? 1,
                h = page.Headings.Where(heading => heading.Level is 2 or 3).Select(heading => new[] { heading.Text, heading.Id }),
                x = page.Text.Length > 6000 ? page.Text[..6000] : page.Text,
            });
        return JsonSerializer.Serialize(entries);
    }

    private static void Clean(string output, IReadOnlyCollection<string> keep)
    {
        if (!Directory.Exists(output))
        {
            Directory.CreateDirectory(output);
            return;
        }

        foreach (var entry in Directory.EnumerateFileSystemEntries(output))
        {
            if (keep.Contains(Path.GetFileName(entry)))
            {
                continue;
            }

            if (Directory.Exists(entry))
            {
                Directory.Delete(entry, recursive: true);
            }
            else
            {
                File.Delete(entry);
            }
        }
    }

    private static void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    /// <summary>The text of inline content, without markup.</summary>
    public static string InlineText(ContainerInline? inline)
    {
        if (inline is null)
        {
            return string.Empty;
        }

        var text = new StringBuilder();
        foreach (var child in inline.Descendants<Inline>())
        {
            switch (child)
            {
                case LiteralInline literal:
                    text.Append(literal.Content);
                    break;
                case CodeInline code:
                    text.Append(code.Content);
                    break;
                case LineBreakInline:
                    text.Append(' ');
                    break;
            }
        }

        return text.ToString().Trim();
    }

    private static string PlainText(string markdown)
    {
        var text = Markdown.ToPlainText(markdown, Pipeline);
        return Whitespace().Replace(WebUtility.HtmlDecode(text), " ").Trim();
    }

    [GeneratedRegex(@"[?&]sample=([^&#]+)")]
    private static partial Regex SampleParameter();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
