extern alias PlaygroundApp;
using Net.Code.Graph.Site;
using PlaygroundApp::Net.Code.Graph.Playground;

namespace Net.Code.Graph.UnitTests.Site;

public sealed class SiteBuilderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "site-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Theory]
    [InlineData("digraph G { A -> B; }")]
    [InlineData("graph \"Zürich\" { \"São Paulo\" -- Zürich [weight=2.5]; }")]
    public void The_playground_decodes_what_the_site_encodes(string text)
    {
        var encoded = LiveGraph.EncodeText(text);

        Assert.True(PlaygroundLink.TryDecodeText(encoded, out var decoded));
        Assert.Equal(text, decoded);
        Assert.DoesNotContain('=', encoded);
        Assert.DoesNotContain('+', encoded);
        Assert.DoesNotContain('/', encoded);
    }

    [Fact]
    public void A_live_block_reads_its_options_and_maps_them_to_a_view_and_a_question()
    {
        var options = LiveOptions.Parse("dot", "live view=weak from=\"New York\" height=5000 bare");

        Assert.NotNull(options);
        Assert.Equal("weak", options.View);
        Assert.Equal("New York", options.From);
        Assert.Equal(900, options.Height);
        Assert.True(options.Bare);
        Assert.Equal("weak", options.PlaygroundQuestion);
        Assert.Equal("#view=weak&from=New%20York", options.Fragment);
    }

    [Theory]
    [InlineData("csharp", "live")]
    [InlineData("dot", null)]
    [InlineData("dot", "tab=\"DOT\"")]
    public void A_block_that_does_not_ask_to_be_live_is_not(string info, string? arguments) =>
        Assert.Null(LiveOptions.Parse(info, arguments));

    [Theory]
    [InlineData("from=A to=F", "path")]
    [InlineData("from=A", "bfs")]
    [InlineData("view=layers", "order")]
    [InlineData("view=influence ask=path", "path")]
    public void A_live_block_opens_the_playground_on_the_question_it_shows(string arguments, string question) =>
        Assert.Equal(question, LiveOptions.Parse("dot", "live " + arguments)!.PlaygroundQuestion);

    [Fact]
    public void A_live_block_opens_the_sample_it_copies_without_the_sample_comment()
    {
        var samples = new Dictionary<string, string> { ["roads"] = "// Roads between towns.\r\ngraph Roads { A -- B; }\r\n" };

        var query = LiveGraph.PlaygroundQuery("graph Roads { A -- B; }\n", LiveOptions.Parse("dot", "live")!, samples);

        Assert.Equal("?sample=roads", query);
    }

    [Theory]
    [InlineData("index.html", "QUICKSTART.html", "QUICKSTART.html")]
    [InlineData("graph-theory/01.html", "QUICKSTART.html", "../QUICKSTART.html")]
    [InlineData("graph-theory/01.html", "graph-theory/02.html", "02.html")]
    [InlineData("graph-theory/01.html", "graph-theory/", "./")]
    [InlineData("index.html", "", "./")]
    [InlineData("a/b/c.html", "a/x.html", "../../a/x.html")]
    public void Links_between_pages_are_relative(string from, string to, string expected) =>
        Assert.Equal(expected, SitePaths.Relative(from, to));

    [Theory]
    [InlineData("graph-theory", "../INSTALL.md", "INSTALL.md")]
    [InlineData("", "./a/./b.md", "a/b.md")]
    [InlineData("", "../outside.md", null)]
    public void Relative_paths_resolve_inside_the_docs_folder(string folder, string relative, string? expected) =>
        Assert.Equal(expected, SitePaths.Combine(folder, relative));

    [Fact]
    public void A_readme_becomes_the_index_of_its_folder_unless_the_folder_has_one()
    {
        var sources = new HashSet<string>(["README.md", "index.md", "learn/README.md", "learn/one.md"], StringComparer.Ordinal);

        Assert.Equal("README.html", SiteBuilder.OutputOf("README.md", sources));
        Assert.Equal("learn/index.html", SiteBuilder.OutputOf("learn/README.md", sources));
        Assert.Equal("learn/one.html", SiteBuilder.OutputOf("learn/one.md", sources));
    }

    [Fact]
    public void A_site_builds_with_navigation_live_views_and_rewritten_links()
    {
        WriteSite(
            ("index.md", "---\ndescription: The home page.\n---\n# Home\n\nRead [the chapter](learn/one.md#the-idea).\n"),
            ("learn/one.md", "# One\n\n## The idea\n\n```dot live from=A\ndigraph G { A -> B; }\n```\n\nBack [home](../index.md).\n"));

        var result = Build();

        Assert.Empty(result.Errors);
        Assert.Equal(2, result.PageCount);
        Assert.Equal(1, result.ViewCount);
        var home = File.ReadAllText(Path.Combine(_root, "out", "index.html"));
        Assert.Contains("href=\"learn/one.html#the-idea\"", home, StringComparison.Ordinal);
        Assert.DoesNotContain("description:", home, StringComparison.Ordinal);
        Assert.Contains("content=\"The home page.\"", home, StringComparison.Ordinal);
        var chapter = File.ReadAllText(Path.Combine(_root, "out", "learn", "one.html"));
        Assert.Contains("class=\"live-graph", chapter, StringComparison.Ordinal);
        Assert.Contains("playground/?", chapter, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(_root, "out", "search.json")));
    }

    [Fact]
    public void A_broken_link_or_anchor_fails_the_build()
    {
        WriteSite(
            ("index.md", "# Home\n\nSee [missing](missing.md) and [the chapter](learn/one.md#no-such-heading).\n"),
            ("learn/one.md", "# One\n"));

        var errors = Build().Errors;

        Assert.Contains(errors, error => error.Contains("missing.md", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("no-such-heading", StringComparison.Ordinal));
    }

    [Fact]
    public void A_page_missing_from_the_navigation_fails_the_build()
    {
        WriteSite(("index.md", "# Home\n"), ("learn/one.md", "# One\n"), ("stray.md", "# Stray\n"));

        Assert.Contains(Build().Errors, error => error.Contains("stray.md", StringComparison.Ordinal));
    }

    [Fact]
    public void The_playground_gets_the_site_header_with_its_tab_current()
    {
        WriteSite(("index.md", "# Home\n"), ("learn/one.md", "# One\n"));
        WritePlayground("<body>\n<!-- site:header --><p>fallback</p><!-- /site:header -->\n<div id=\"app\"></div>\n</body>");

        var result = BuildWithPlayground();
        var playground = File.ReadAllText(Path.Combine(_root, "out", "playground", "index.html"));

        Assert.Empty(result.Errors);
        Assert.DoesNotContain("fallback", playground, StringComparison.Ordinal);
        Assert.Contains("<header class=\"site-header\">", playground, StringComparison.Ordinal);
        Assert.Contains("<a href=\"../\">Main</a><a href=\"./\" aria-current=\"true\">Playground</a>", playground, StringComparison.Ordinal);
        Assert.Contains("<dialog class=\"search\"", playground, StringComparison.Ordinal);
        Assert.Contains("<!-- site:header -->", playground, StringComparison.Ordinal);

        // A second build replaces the header instead of adding another.
        Assert.Empty(BuildWithPlayground().Errors);
        playground = File.ReadAllText(Path.Combine(_root, "out", "playground", "index.html"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(playground, "<header "));
    }

    [Fact]
    public void A_playground_without_the_header_block_fails_the_build()
    {
        WriteSite(("index.md", "# Home\n"), ("learn/one.md", "# One\n"));
        WritePlayground("<body><div id=\"app\"></div></body>");

        Assert.Contains(BuildWithPlayground().Errors, error => error.StartsWith("playground/index.html: has no", StringComparison.Ordinal));
    }

    [Fact]
    public void The_version_is_shown_next_to_the_title_and_put_in_place_of_the_placeholder()
    {
        WriteSite(("index.md", "# Home\n\n```xml\n<PackageReference Include=\"Net.Code.Graph\" Version=\"{{version}}\" />\n```\n"), ("learn/one.md", "# One\n"), ("RELEASE_NOTES.md", "# Release notes\n"));
        var siteJson = Path.Combine(_root, "docs", "site.json");
        File.WriteAllText(siteJson, File.ReadAllText(siteJson).Replace("\"learn/one.md\" ]", "\"learn/one.md\", \"RELEASE_NOTES.md\" ]", StringComparison.Ordinal));
        WritePlayground("<body>\n<!-- site:header --><!-- /site:header -->\n</body>");

        var result = SiteBuilder.Build(Path.Combine(_root, "docs"), Path.Combine(_root, "out"), ["playground"], "1.2.3");
        var index = File.ReadAllText(Path.Combine(_root, "out", "index.html"));
        var playground = File.ReadAllText(Path.Combine(_root, "out", "playground", "index.html"));

        Assert.Empty(result.Errors);
        Assert.Contains("Version=&quot;1.2.3&quot;", index, StringComparison.Ordinal);
        Assert.DoesNotContain("{{version}}", index, StringComparison.Ordinal);
        Assert.Contains("<a class=\"version\" href=\"RELEASE_NOTES.html\"", index, StringComparison.Ordinal);
        Assert.Contains("<a class=\"version\" href=\"../RELEASE_NOTES.html\"", playground, StringComparison.Ordinal);
    }

    [Fact]
    public void A_page_with_the_version_placeholder_fails_a_build_without_a_version()
    {
        WriteSite(("index.md", "# Home\n\nVersion {{version}}.\n"));

        Assert.Contains(Build().Errors, error => error.StartsWith("index.md: uses {{version}}", StringComparison.Ordinal));
    }

    private SiteBuildResult Build() => SiteBuilder.Build(Path.Combine(_root, "docs"), Path.Combine(_root, "out"));

    private SiteBuildResult BuildWithPlayground() => SiteBuilder.Build(Path.Combine(_root, "docs"), Path.Combine(_root, "out"), ["playground"]);

    /// <summary>Puts a published playground in the output, with header tabs for the section and the playground in <c>site.json</c>.</summary>
    private void WritePlayground(string html)
    {
        var playground = Path.Combine(_root, "out", "playground");
        Directory.CreateDirectory(playground);
        File.WriteAllText(Path.Combine(playground, "index.html"), html);
        var config = Path.Combine(_root, "docs", "site.json");
        File.WriteAllText(config, File.ReadAllText(config).Replace(
            "\"sections\":",
            "\"tabs\": [ { \"title\": \"Main\", \"section\": \"main\" }, { \"title\": \"Playground\", \"url\": \"playground/\" } ],\n  \"sections\":",
            StringComparison.Ordinal));
    }

    private void WriteSite(params (string Path, string Text)[] pages)
    {
        var docs = Path.Combine(_root, "docs");
        foreach (var (path, text) in pages)
        {
            var file = Path.Combine(docs, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }

        File.WriteAllText(Path.Combine(docs, "site.json"), """
            {
              "title": "Test", "description": "A test site.", "repository": "https://github.com/example/test",
              "siteUrl": "https://example.github.io/test/", "optionalFolders": [ "playground" ],
              "sections": [ { "id": "main", "title": "Main", "pages": [ "index.md", "learn/one.md" ] } ]
            }
            """);
    }
}
