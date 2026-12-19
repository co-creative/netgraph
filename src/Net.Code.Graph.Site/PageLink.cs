namespace Net.Code.Graph.Site;

/// <summary>What a link of a page points at.</summary>
internal enum PageLinkKind
{
    /// <summary>An external address, a root-relative address or a link that does not resolve: kept as written.</summary>
    External,

    /// <summary>An anchor on the page itself, such as <c>#usage</c>.</summary>
    Anchor,

    /// <summary>An absolute address on the published site; <see cref="PageLink.Target"/> holds the site-relative rest.</summary>
    Site,

    /// <summary>Another page; <see cref="PageLink.Page"/> holds it.</summary>
    Page,

    /// <summary>A file or the playground on the site; <see cref="PageLink.Target"/> holds its site-relative path.</summary>
    File,

    /// <summary>A file or folder shown on the repository host; <see cref="PageLink.Target"/> holds the absolute address.</summary>
    Repository,
}

/// <summary>
/// One link of a page's Markdown, resolved once and then written three ways: relative to the HTML page, relative to
/// the published Markdown copy, and absolute for <c>llms-full.txt</c>.
/// </summary>
/// <param name="Url">The address as written in the Markdown.</param>
/// <param name="Start">The offset of the address in the Markdown source, or -1 when it cannot be located.</param>
/// <param name="Kind">What the link points at.</param>
/// <param name="Target">The site-relative path or absolute address the kind calls for.</param>
/// <param name="Suffix">The query and fragment of the address, such as <c>#usage</c>.</param>
/// <param name="Page">The linked page, for <see cref="PageLinkKind.Page"/>.</param>
internal sealed record PageLink(string Url, int Start, PageLinkKind Kind, string Target = "", string Suffix = "", SitePage? Page = null)
{
    /// <summary>The address on the HTML page <paramref name="from"/>.</summary>
    public string ForHtml(SitePage from) => Kind switch
    {
        PageLinkKind.Site => SitePaths.Relative(from.Output, Target),
        PageLinkKind.Page => SitePaths.Relative(from.Output, Page!.Url) + Suffix,
        PageLinkKind.Repository => Target,
        _ => Url,
    };

    /// <summary>The address in the Markdown copy of <paramref name="from"/>: other pages are their Markdown copies.</summary>
    public string ForMarkdown(SitePage from) => Kind switch
    {
        PageLinkKind.Page => SitePaths.Relative(from.Source, Page!.Source) + Suffix,
        PageLinkKind.Repository => Target,
        _ => Url,
    };

    /// <summary>The absolute address, for text that is read away from the site.</summary>
    public string Absolute(SitePage from, string siteUrl) => Kind switch
    {
        PageLinkKind.Anchor => siteUrl + from.Url + Url,
        PageLinkKind.Page => siteUrl + Page!.Url + Suffix,
        PageLinkKind.File => siteUrl + Target + Suffix,
        PageLinkKind.Repository => Target,
        _ => Url,
    };
}
