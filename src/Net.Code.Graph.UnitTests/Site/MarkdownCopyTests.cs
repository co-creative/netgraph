using Net.Code.Graph.Site;

namespace Net.Code.Graph.UnitTests.Site;

public sealed class MarkdownCopyTests : IDisposable
{
    private const string Sections = """[ { "id": "a", "title": "A", "pages": [ "index.md", "learn/README.md", "learn/one.md" ] } ]""";

    private readonly TemporarySite _site = new();

    public void Dispose() => _site.Dispose();

    [Fact]
    public void Every_page_is_published_as_markdown_next_to_its_html()
    {
        _site.Write(Sections, """ "unlisted": [ "hidden.md" ], """,
            ("index.md", "---\nlayout: home\n---\n# Home\n"),
            ("learn/README.md", "# Learn\n"),
            ("learn/one.md", "# One\n"),
            ("hidden.md", "# Hidden\n\nUnlisted pages get a copy too.\n"));

        Assert.Empty(_site.Build().Errors);

        Assert.Equal("---\nlayout: home\n---\n# Home\n", _site.Read("index.md"));
        Assert.Equal("# Learn\n", _site.Read("learn/README.md"));
        Assert.True(File.Exists(Path.Combine(_site.Output, "learn", "index.html")));
        Assert.Equal("# Hidden\n\nUnlisted pages get a copy too.\n", _site.Read("hidden.md"));
    }

    [Fact]
    public void Links_in_a_copy_lead_to_other_copies_and_files_on_the_site()
    {
        _site.Write(Sections, string.Empty,
            ("index.md", "# Home\n\nRead [the course](learn/), [chapter one](./learn/one.md#the-idea), [the source](../src/Program.cs), [the docs folder](learn/dot/), [the playground](playground/) and [the web](https://example.com/).\n\n```markdown\n[not a link](learn/)\n```\n"),
            ("learn/README.md", "# Learn\n\nBack [home](../index.md#home), or see [one](one.md) and ![a picture](dot/a.png).\n"),
            ("learn/one.md", "# One\n\n## The idea\n"),
            ("learn/dot/a.png", "png"));
        var source = Path.Combine(_site.Docs, "..", "src", "Program.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(source)!);
        File.WriteAllText(source, "// code");

        Assert.Empty(_site.Build().Errors);

        Assert.Equal(
            "# Home\n\nRead [the course](learn/README.md), [chapter one](learn/one.md#the-idea), [the source](https://github.com/example/test/blob/master/src/Program.cs), [the docs folder](https://github.com/example/test/tree/master/docs/learn/dot), [the playground](playground/) and [the web](https://example.com/).\n\n```markdown\n[not a link](learn/)\n```\n",
            _site.Read("index.md"));
        Assert.Equal(
            "# Learn\n\nBack [home](../index.md#home), or see [one](one.md) and ![a picture](dot/a.png).\n",
            _site.Read("learn/README.md"));
    }

    [Fact]
    public void The_link_check_covers_the_markdown_copies()
    {
        _site.Write(Sections, string.Empty, ("index.md", "# Home\n"), ("learn/README.md", "# Learn\n"), ("learn/one.md", "# One\n"));
        Assert.Empty(_site.Build().Errors);
        File.WriteAllText(Path.Combine(_site.Output, "learn", "one.md"), "# One\n\n[gone](gone.md), [bad anchor](../index.md#nowhere), [good](README.md#learn).\n");

        var errors = LinkChecker.Check(_site.Output, ["playground"]);

        Assert.Equal(2, errors.Count);
        Assert.Contains(errors, error => error.Contains("learn/one.md", StringComparison.Ordinal) && error.Contains("gone.md", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("#nowhere", StringComparison.Ordinal));
    }
}
