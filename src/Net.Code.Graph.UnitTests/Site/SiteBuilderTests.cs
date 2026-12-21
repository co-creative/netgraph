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

    [Test]
    [Arguments("digraph G { A -> B; }")]
    [Arguments("graph \"Zürich\" { \"São Paulo\" -- Zürich [weight=2.5]; }")]
    public async Task The_playground_decodes_what_the_site_encodes(string text)
    {
        var encoded = LiveGraph.EncodeText(text);

        await Assert.That(PlaygroundLink.TryDecodeText(encoded, out var decoded)).IsTrue();
        await Assert.That(decoded).IsEqualTo(text);
        await Assert.That(encoded).DoesNotContain('=');
        await Assert.That(encoded).DoesNotContain('+');
        await Assert.That(encoded).DoesNotContain('/');
    }

    [Test]
    public async Task A_live_block_reads_its_options_and_maps_them_to_a_view_and_a_question()
    {
        var options = LiveOptions.Parse("dot", "live view=weak from=\"New York\" height=5000 bare");

        await Assert.That(options).IsNotNull();
        await Assert.That(options.View).IsEqualTo("weak");
        await Assert.That(options.From).IsEqualTo("New York");
        await Assert.That(options.Height).IsEqualTo(900);
        await Assert.That(options.Bare).IsTrue();
        await Assert.That(options.PlaygroundQuestion).IsEqualTo("weak");
        await Assert.That(options.Fragment).IsEqualTo("#view=weak&from=New%20York");
    }

    [Test]
    [Arguments("csharp", "live")]
    [Arguments("dot", null)]
    [Arguments("dot", "tab=\"DOT\"")]
    public async Task A_block_that_does_not_ask_to_be_live_is_not(string info, string? arguments) =>
        await Assert.That(LiveOptions.Parse(info, arguments)).IsNull();

    [Test]
    [Arguments("from=A to=F", "path")]
    [Arguments("from=A", "bfs")]
    [Arguments("view=layers", "order")]
    [Arguments("view=influence ask=path", "path")]
    public async Task A_live_block_opens_the_playground_on_the_question_it_shows(string arguments, string question) =>
        await Assert.That(LiveOptions.Parse("dot", "live " + arguments)!.PlaygroundQuestion).IsEqualTo(question);

    [Test]
    public async Task A_live_block_opens_the_sample_it_copies_without_the_sample_comment()
    {
        var samples = new Dictionary<string, string> { ["roads"] = "// Roads between towns.\r\ngraph Roads { A -- B; }\r\n" };

        var query = LiveGraph.PlaygroundQuery("graph Roads { A -- B; }\n", LiveOptions.Parse("dot", "live")!, samples);

        await Assert.That(query).IsEqualTo("?sample=roads");
    }

    [Test]
    [Arguments("index.html", "QUICKSTART.html", "QUICKSTART.html")]
    [Arguments("graph-theory/01.html", "QUICKSTART.html", "../QUICKSTART.html")]
    [Arguments("graph-theory/01.html", "graph-theory/02.html", "02.html")]
    [Arguments("graph-theory/01.html", "graph-theory/", "./")]
    [Arguments("index.html", "", "./")]
    [Arguments("a/b/c.html", "a/x.html", "../../a/x.html")]
    public async Task Links_between_pages_are_relative(string from, string to, string expected) =>
        await Assert.That(SitePaths.Relative(from, to)).IsEqualTo(expected);

    [Test]
    [Arguments("graph-theory", "../INSTALL.md", "INSTALL.md")]
    [Arguments("", "./a/./b.md", "a/b.md")]
    [Arguments("", "../outside.md", null)]
    public async Task Relative_paths_resolve_inside_the_docs_folder(string folder, string relative, string? expected) =>
        await Assert.That(SitePaths.Combine(folder, relative)).IsEqualTo(expected);

    [Test]
    public async Task A_readme_becomes_the_index_of_its_folder_unless_the_folder_has_one()
    {
        var sources = new HashSet<string>(["README.md", "index.md", "learn/README.md", "learn/one.md"], StringComparer.Ordinal);

        await Assert.That(SiteBuilder.OutputOf("README.md", sources)).IsEqualTo("README.html");
        await Assert.That(SiteBuilder.OutputOf("learn/README.md", sources)).IsEqualTo("learn/index.html");
        await Assert.That(SiteBuilder.OutputOf("learn/one.md", sources)).IsEqualTo("learn/one.html");
    }

    [Test]
    public async Task A_site_builds_with_navigation_live_views_and_rewritten_links()
    {
        WriteSite(
            ("index.md", "---\ndescription: The home page.\n---\n# Home\n\nRead [the chapter](learn/one.md#the-idea).\n"),
            ("learn/one.md", "# One\n\n## The idea\n\n```dot live from=A\ndigraph G { A -> B; }\n```\n\nBack [home](../index.md).\n"));

        var result = Build();

        await Assert.That(result.Errors).IsEmpty();
        await Assert.That(result.PageCount).IsEqualTo(2);
        await Assert.That(result.ViewCount).IsEqualTo(1);
        var home = File.ReadAllText(Path.Combine(_root, "out", "index.html"));
        await Assert.That(home).Contains("href=\"learn/one.html#the-idea\"");
        await Assert.That(home).DoesNotContain("description:");
        await Assert.That(home).Contains("content=\"The home page.\"");
        var chapter = File.ReadAllText(Path.Combine(_root, "out", "learn", "one.html"));
        await Assert.That(chapter).Contains("class=\"live-graph");
        await Assert.That(chapter).Contains("playground/?");
        await Assert.That(File.Exists(Path.Combine(_root, "out", "search.json"))).IsTrue();
    }

    [Test]
    public async Task A_broken_link_or_anchor_fails_the_build()
    {
        WriteSite(
            ("index.md", "# Home\n\nSee [missing](missing.md) and [the chapter](learn/one.md#no-such-heading).\n"),
            ("learn/one.md", "# One\n"));

        var errors = Build().Errors;

        await Assert.That(errors).Contains(error => error.Contains("missing.md", StringComparison.Ordinal));
        await Assert.That(errors).Contains(error => error.Contains("no-such-heading", StringComparison.Ordinal));
    }

    [Test]
    public async Task A_page_missing_from_the_navigation_fails_the_build()
    {
        WriteSite(("index.md", "# Home\n"), ("learn/one.md", "# One\n"), ("stray.md", "# Stray\n"));

        await Assert.That(Build().Errors).Contains(error => error.Contains("stray.md", StringComparison.Ordinal));
    }

    [Test]
    public async Task The_playground_gets_the_site_header_with_its_tab_current()
    {
        WriteSite(("index.md", "# Home\n"), ("learn/one.md", "# One\n"));
        WritePlayground("<body>\n<!-- site:header --><p>fallback</p><!-- /site:header -->\n<div id=\"app\"></div>\n</body>");

        var result = BuildWithPlayground();
        var playground = File.ReadAllText(Path.Combine(_root, "out", "playground", "index.html"));

        await Assert.That(result.Errors).IsEmpty();
        await Assert.That(playground).DoesNotContain("fallback");
        await Assert.That(playground).Contains("<header class=\"site-header\">");
        await Assert.That(playground).Contains("<a href=\"../\">Main</a><a href=\"./\" aria-current=\"true\">Playground</a>");
        await Assert.That(playground).Contains("<dialog class=\"search\"");
        await Assert.That(playground).Contains("<!-- site:header -->");

        // A second build replaces the header instead of adding another.
        await Assert.That(BuildWithPlayground().Errors).IsEmpty();
        playground = File.ReadAllText(Path.Combine(_root, "out", "playground", "index.html"));
        await Assert.That(System.Text.RegularExpressions.Regex.Matches(playground, "<header ")).HasSingleItem();
    }

    [Test]
    public async Task A_playground_without_the_header_block_fails_the_build()
    {
        WriteSite(("index.md", "# Home\n"), ("learn/one.md", "# One\n"));
        WritePlayground("<body><div id=\"app\"></div></body>");

        await Assert.That(BuildWithPlayground().Errors).Contains(error => error.StartsWith("playground/index.html: has no", StringComparison.Ordinal));
    }

    [Test]
    public async Task The_version_is_shown_next_to_the_title_and_put_in_place_of_the_placeholder()
    {
        WriteSite(("index.md", "# Home\n\n```xml\n<PackageReference Include=\"Net.Code.Graph\" Version=\"{{version}}\" />\n```\n"), ("learn/one.md", "# One\n"), ("RELEASE_NOTES.md", "# Release notes\n"));
        var siteJson = Path.Combine(_root, "docs", "site.json");
        File.WriteAllText(siteJson, File.ReadAllText(siteJson).Replace("\"learn/one.md\" ]", "\"learn/one.md\", \"RELEASE_NOTES.md\" ]", StringComparison.Ordinal));
        WritePlayground("<body>\n<!-- site:header --><!-- /site:header -->\n</body>");

        var result = SiteBuilder.Build(Path.Combine(_root, "docs"), Path.Combine(_root, "out"), ["playground"], "1.2.3");
        var index = File.ReadAllText(Path.Combine(_root, "out", "index.html"));
        var playground = File.ReadAllText(Path.Combine(_root, "out", "playground", "index.html"));

        await Assert.That(result.Errors).IsEmpty();
        await Assert.That(index).Contains("Version=&quot;1.2.3&quot;");
        await Assert.That(index).DoesNotContain("{{version}}");
        await Assert.That(index).Contains("<a class=\"version\" href=\"RELEASE_NOTES.html\"");
        await Assert.That(playground).Contains("<a class=\"version\" href=\"../RELEASE_NOTES.html\"");
    }

    [Test]
    public async Task A_page_with_the_version_placeholder_fails_a_build_without_a_version()
    {
        WriteSite(("index.md", "# Home\n\nVersion {{version}}.\n"));

        await Assert.That(Build().Errors).Contains(error => error.StartsWith("index.md: uses {{version}}", StringComparison.Ordinal));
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
