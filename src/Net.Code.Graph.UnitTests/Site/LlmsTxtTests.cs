using Net.Code.Graph.Site;

namespace Net.Code.Graph.UnitTests.Site;

public sealed partial class LlmsTxtTests : IDisposable
{
    private const string Sections = """
        [
          { "id": "start", "title": "Get started", "pages": [ { "path": "index.md", "title": "Overview" }, "INSTALL.md", { "url": "playground/", "title": "Playground" } ] },
          { "id": "learn", "title": "Learn", "pages": [ "learn/README.md", "learn/one.md" ] }
        ]
        """;

    private readonly TemporarySite _site = new();

    public void Dispose() => _site.Dispose();

    [Fact]
    public void Llms_txt_lists_each_section_with_its_pages_and_their_markdown_copies()
    {
        _site.Write(Sections, """ "unlisted": [ "hidden.md" ], """,
            ("index.md", "# Home\n\nThe home page.\n"),
            ("INSTALL.md", "# Install\n\nInstall the tool.\n"),
            ("learn/README.md", "# Learn\n\nStart here.\n"),
            ("learn/one.md", "# One\n\nThe first chapter.\n"),
            ("hidden.md", "# Hidden\n\nNot listed.\n"));

        Assert.Empty(_site.Build().Errors);

        Assert.Equal(
            """
            # Test

            > A test site.

            ## Get started

            - [Overview](https://example.github.io/test/index.md): The home page.
            - [Install](https://example.github.io/test/INSTALL.md): Install the tool.

            ## Learn

            - [Learn](https://example.github.io/test/learn/README.md): Start here.
            - [One](https://example.github.io/test/learn/one.md): The first chapter.

            """.ReplaceLineEndings("\n"),
            _site.Read("llms.txt"));
    }

    [Fact]
    public void Llms_txt_lists_the_sample_graphs_of_every_format_with_their_extension_and_a_description()
    {
        _site.Write(Sections, """ "sampleFolder": "samples", """,
            ("index.md", "# Home\n\nThe home page.\n"),
            ("INSTALL.md", "# Install\n\nInstall the tool.\n"),
            ("learn/README.md", "# Learn\n\nStart here.\n"),
            ("learn/one.md", "# One\n\nThe first chapter.\n"),
            ("samples/roads.dot", "// Directed: roads.\ndigraph { a -> b }\n"),
            ("samples/office.json", "{ \"graph\": { \"label\": \"Office network\", \"nodes\": { \"a\": {} } } }\n"),
            ("samples/projects.csv", "source,target,kind\na,b,project\n"),
            ("samples/notes.txt", "Not a sample.\n"));

        Assert.Empty(_site.Build().Errors);
        var llms = _site.Read("llms.txt");

        Assert.EndsWith(
            """
            ## Optional

            - [office.json](https://example.github.io/test/samples/office.json): Office network
            - [projects.csv](https://example.github.io/test/samples/projects.csv): Edge list with the columns source, target, kind.
            - [roads.dot](https://example.github.io/test/samples/roads.dot): Directed: roads.

            """.ReplaceLineEndings("\n"),
            llms,
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_summary_is_the_plain_text_of_the_first_paragraph()
    {
        _site.Write(Sections, string.Empty,
            ("index.md", "# Home\n\n> A note first.\n\nUse **the** `graph` tool, see [the install page](INSTALL.md)\nfor details.\n\nSecond paragraph.\n"),
            ("INSTALL.md", "# Install\n\n```\ncode\n```\n\n- A list item comes first.\n"),
            ("learn/README.md", "---\ndescription: The front matter description.\n---\n# Learn\n\nIgnored.\n"),
            ("learn/one.md", "# One\n"));

        Assert.Empty(_site.Build().Errors);
        var llms = _site.Read("llms.txt");

        Assert.Contains("(https://example.github.io/test/index.md): A note first.\n", llms, StringComparison.Ordinal);
        Assert.Contains("(https://example.github.io/test/INSTALL.md): A list item comes first.\n", llms, StringComparison.Ordinal);
        Assert.Contains("(https://example.github.io/test/learn/README.md): The front matter description.\n", llms, StringComparison.Ordinal);
        Assert.Contains("- [One](https://example.github.io/test/learn/one.md)\n", llms, StringComparison.Ordinal);
    }

    [Fact]
    public void A_summary_joins_inline_markup_into_plain_text()
    {
        Assert.Equal(
            "Use the graph tool, see the install page for details.",
            LlmsTxtWriter.Summary(Page("# Home\n\nUse **the** `graph` tool, see [the install page](INSTALL.md)\nfor details.\n")));
    }

    [Fact]
    public void A_long_summary_is_cut_at_a_word_boundary_within_200_characters()
    {
        var words = string.Join(' ', Enumerable.Repeat("graph", 60));

        var summary = LlmsTxtWriter.Summary(Page($"# Long\n\n{words}\n"));

        Assert.True(summary.Length <= 200, $"{summary.Length} characters");
        Assert.EndsWith("graph…", summary, StringComparison.Ordinal);
        Assert.Equal(summary.Length - 1, summary.TrimEnd('…').Length);
    }

    [Fact]
    public void A_summary_of_200_characters_is_not_cut()
    {
        var text = new string('a', 200);

        Assert.Equal(text, LlmsTxtWriter.Summary(Page($"# Exact\n\n{text}\n")));
    }

    /// <summary>
    /// The llms.txt of the real docs folder, sections, summaries and samples. A changed first paragraph or navigation
    /// entry changes it: review the new summary, then regenerate with <c>UPDATE_LLMS_TXT_SNAPSHOT=1</c>.
    /// </summary>
    [Fact]
    public void The_documentation_llms_txt_matches_the_approved_snapshot()
    {
        var result = SiteBuilder.Build(FindDocs(), _site.Output);
        var actual = _site.Read("llms.txt");
        var approved = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Site", "llms.approved.txt");

        if (Environment.GetEnvironmentVariable("UPDATE_LLMS_TXT_SNAPSHOT") == "1")
        {
            File.WriteAllText(approved, actual);
            throw new Xunit.Sdk.XunitException("The llms.txt snapshot was regenerated. Re-run without UPDATE_LLMS_TXT_SNAPSHOT=1.");
        }

        Assert.Empty(result.Errors);
        Assert.Equal(File.ReadAllText(approved).ReplaceLineEndings("\n"), actual);
        Assert.Matches(@"\n- \[[^\]]+\]\(https://jhgbrt\.github\.io/graph/GRAPH_CLI\.md\): \S", actual);
    }

    private static SitePage Page(string markdown) => SiteBuilder.LoadPage("page.md", markdown, new HashSet<string>(["page.md"], StringComparer.Ordinal), []);

    internal static string FindDocs()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var docs = Path.Combine(folder.FullName, "docs");
            if (File.Exists(Path.Combine(docs, SiteBuilder.ConfigFileName)))
            {
                return docs;
            }
        }

        throw new DirectoryNotFoundException("The docs folder was not found above the test output folder.");
    }
}
