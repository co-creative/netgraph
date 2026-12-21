namespace Net.Code.Graph.UnitTests.Site;

public sealed class LlmsTxtTests : IDisposable
{
    private const string Sections = """
        [
          { "id": "start", "title": "Get started", "pages": [ { "path": "index.md", "title": "Overview" }, "INSTALL.md", { "url": "playground/", "title": "Playground" } ] },
          { "id": "learn", "title": "Learn", "pages": [ "learn/README.md", "learn/one.md" ] }
        ]
        """;

    private readonly TemporarySite _site = new();

    public void Dispose() => _site.Dispose();

    [Test]
    public async Task Llms_txt_lists_the_sample_graphs_of_every_format_with_their_extension_and_a_description()
    {
        _site.Write(Sections, """ "sampleFolder": "samples", "sampleExtensions": [ ".dot", ".json", ".csv" ], """,
            ("index.md", "# Home\n\nThe home page.\n"),
            ("INSTALL.md", "# Install\n\nInstall the tool.\n"),
            ("learn/README.md", "# Learn\n\nStart here.\n"),
            ("learn/one.md", "# One\n\nThe first chapter.\n"),
            ("samples/roads.dot", "// Directed: roads.\ndigraph { a -> b }\n"),
            ("samples/office.json", "{ \"graph\": { \"label\": \"Office network\", \"nodes\": { \"a\": {} } } }\n"),
            ("samples/projects.csv", "source,target,kind\na,b,project\n"),
            ("samples/notes.txt", "Not a sample.\n"));

        await Assert.That(_site.Build()).IsEqualTo(0);
        var llms = _site.Read("llms.txt");

        await Assert.That(llms).EndsWith("""
            ## Optional

            - [llms-full.txt](https://example.github.io/test/llms-full.txt): every page above in one file.
            - [office.json](https://example.github.io/test/samples/office.json): Office network
            - [projects.csv](https://example.github.io/test/samples/projects.csv): Edge list with the columns source, target, kind.
            - [roads.dot](https://example.github.io/test/samples/roads.dot): Directed: roads.

            """.ReplaceLineEndings("\n"));
    }

    [Test]
    public async Task Samples_in_the_documentation_all_open_with_a_comment()
    {
        var folder = Path.Combine(FindDocs(), "graph-theory", "dot");

        foreach (var file in Directory.EnumerateFiles(folder, "*.dot"))
        {
            await Assert.That(File.ReadAllText(file)).StartsWith("// ");
        }
    }

    /// <summary>
    /// The llms.txt of the real docs folder, sections, summaries and samples. A changed first paragraph or navigation
    /// entry changes it: review the new summary, then regenerate with <c>UPDATE_LLMS_TXT_SNAPSHOT=1</c>.
    /// </summary>
    [Test]
    public async Task The_documentation_llms_txt_matches_the_approved_snapshot()
    {
        var exitCode = TemporarySite.Build(FindDocs(), _site.Output);
        var actual = _site.Read("llms.txt");
        var approved = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Site", "llms.approved.txt");

        if (Environment.GetEnvironmentVariable("UPDATE_LLMS_TXT_SNAPSHOT") == "1")
        {
            File.WriteAllText(approved, actual);
            Assert.Fail("The llms.txt snapshot was regenerated. Re-run without UPDATE_LLMS_TXT_SNAPSHOT=1.");
        }

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(actual).IsEqualTo(File.ReadAllText(approved).ReplaceLineEndings("\n"));
        await Assert.That(actual).Matches(@"\n- \[[^\]]+\]\(https://co-creative\.github\.io/netgraph/GRAPH_CLI\.md\): \S");
    }

    internal static string FindDocs()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var docs = Path.Combine(folder.FullName, "docs");
            if (File.Exists(Path.Combine(docs, "site.json")))
            {
                return docs;
            }
        }

        throw new DirectoryNotFoundException("The docs folder was not found above the test output folder.");
    }
}
