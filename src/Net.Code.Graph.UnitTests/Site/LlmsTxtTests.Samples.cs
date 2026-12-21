namespace Net.Code.Graph.UnitTests.Site;

public sealed partial class LlmsTxtTests
{
    [Test]
    public async Task Samples_are_listed_under_optional_with_their_url_and_leading_comment()
    {
        _site.Write(Sections, """ "sampleFolder": "learn/dot", """,
            ("index.md", "# Home\n"),
            ("INSTALL.md", "# Install\n"),
            ("learn/README.md", "# Learn\n"),
            ("learn/one.md", "# One\n"),
            ("learn/dot/roads.dot", "// Roads between towns,\n// weighted by kilometres.\ngraph Roads { A -- B; }\n"),
            ("learn/dot/bare.dot", "digraph Bare { A -> B; }\n"),
            ("learn/dot/picture.png", "not a sample"));

        await Assert.That(_site.Build().Errors).IsEmpty();

        await Assert.That(_site.Read("llms.txt")).EndsWith("""
            ## Optional

            - [bare.dot](https://example.github.io/test/learn/dot/bare.dot): bare.dot
            - [roads.dot](https://example.github.io/test/learn/dot/roads.dot): Roads between towns, weighted by kilometres.

            """.ReplaceLineEndings("\n"));
    }

    [Test]
    public async Task Samples_are_left_out_when_the_site_has_no_sample_folder()
    {
        _site.Write(Sections, string.Empty,
            ("index.md", "# Home\n"), ("INSTALL.md", "# Install\n"), ("learn/README.md", "# Learn\n"), ("learn/one.md", "# One\n"));

        await Assert.That(_site.Build().Errors).IsEmpty();

        await Assert.That(_site.Read("llms.txt")).DoesNotContain("## Optional");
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
}
