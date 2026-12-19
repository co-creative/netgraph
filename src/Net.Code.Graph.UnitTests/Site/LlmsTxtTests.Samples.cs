namespace Net.Code.Graph.UnitTests.Site;

public sealed partial class LlmsTxtTests
{
    [Fact]
    public void Samples_are_listed_under_optional_with_their_url_and_leading_comment()
    {
        _site.Write(Sections, """ "sampleFolder": "learn/dot", """,
            ("index.md", "# Home\n"),
            ("INSTALL.md", "# Install\n"),
            ("learn/README.md", "# Learn\n"),
            ("learn/one.md", "# One\n"),
            ("learn/dot/roads.dot", "// Roads between towns,\n// weighted by kilometres.\ngraph Roads { A -- B; }\n"),
            ("learn/dot/bare.dot", "digraph Bare { A -> B; }\n"),
            ("learn/dot/picture.png", "not a sample"));

        Assert.Empty(_site.Build().Errors);

        Assert.EndsWith(
            """
            ## Optional

            - [bare.dot](https://example.github.io/test/learn/dot/bare.dot): bare.dot
            - [roads.dot](https://example.github.io/test/learn/dot/roads.dot): Roads between towns, weighted by kilometres.

            """.ReplaceLineEndings("\n"),
            _site.Read("llms.txt"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Samples_are_left_out_when_the_site_has_no_sample_folder()
    {
        _site.Write(Sections, string.Empty,
            ("index.md", "# Home\n"), ("INSTALL.md", "# Install\n"), ("learn/README.md", "# Learn\n"), ("learn/one.md", "# One\n"));

        Assert.Empty(_site.Build().Errors);

        Assert.DoesNotContain("## Optional", _site.Read("llms.txt"), StringComparison.Ordinal);
    }

    [Fact]
    public void Samples_in_the_documentation_all_open_with_a_comment()
    {
        var folder = Path.Combine(FindDocs(), "graph-theory", "dot");

        Assert.All(
            Directory.EnumerateFiles(folder, "*.dot"),
            file => Assert.StartsWith("// ", File.ReadAllText(file), StringComparison.Ordinal));
    }
}
