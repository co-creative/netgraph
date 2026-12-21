namespace Net.Code.Graph.UnitTests.Site;

public sealed class LlmsFullTxtTests : IDisposable
{
    private readonly TemporarySite _site = new();

    public void Dispose() => _site.Dispose();

    [Test]
    public async Task Llms_full_txt_holds_every_listed_page_in_navigation_order_with_absolute_links()
    {
        _site.Write(
            """
            [
              { "id": "a", "title": "A", "pages": [ { "path": "index.md", "title": "Overview" }, "learn/README.md" ] },
              { "id": "b", "title": "B", "pages": [ "SHORTEST_PATHS.md", { "url": "playground/", "title": "Playground" } ] }
            ]
            """,
            """ "unlisted": [ "hidden.md" ], """,
            ("index.md", "---\nlayout: home\n---\n# Home\n\nSee [Dijkstra](SHORTEST_PATHS.md#dijkstra), [the course](learn/), [a sample](learn/a.dot), [the playground](playground/?ask=path), [the source](../src/Program.cs), [up](#home) and [the web](https://example.com/).\n"),
            ("learn/README.md", "# Learn\n\nBack [home](../index.md) or to the ![picture](a.png).\n"),
            ("learn/a.dot", "graph A { A -- B; }\n"),
            ("learn/a.png", "png"),
            ("SHORTEST_PATHS.md", "# Shortest paths\n\n## Dijkstra\n\nText.\n"),
            ("hidden.md", "# Hidden\n"));
        var source = Path.Combine(_site.Docs, "..", "src", "Program.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(source)!);
        File.WriteAllText(source, "// code");

        await Assert.That(_site.Build().Errors).IsEmpty();

        await Assert.That(_site.Read("llms-full.txt")).IsEqualTo("""
            # Overview
            https://example.github.io/test/

            # Home

            See [Dijkstra](https://example.github.io/test/SHORTEST_PATHS.html#dijkstra), [the course](https://example.github.io/test/learn/), [a sample](https://example.github.io/test/learn/a.dot), [the playground](https://example.github.io/test/playground/?ask=path), [the source](https://github.com/example/test/blob/master/src/Program.cs), [up](https://example.github.io/test/#home) and [the web](https://example.com/).

            # Learn
            https://example.github.io/test/learn/

            # Learn

            Back [home](https://example.github.io/test/) or to the ![picture](https://example.github.io/test/learn/a.png).

            # Shortest paths
            https://example.github.io/test/SHORTEST_PATHS.html

            # Shortest paths

            ## Dijkstra

            Text.

            """.ReplaceLineEndings("\n"));
    }
}
