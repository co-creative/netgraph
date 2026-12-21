using Net.Code.Graph.Site;

namespace Net.Code.Graph.UnitTests.Site;

public sealed class MarkdownCopyTests : IDisposable
{
    private const string Sections = """[ { "id": "a", "title": "A", "pages": [ "index.md", "learn/README.md", "learn/one.md" ] } ]""";

    private readonly TemporarySite _site = new();

    public void Dispose() => _site.Dispose();

    [Test]
    public async Task Every_page_is_published_as_markdown_next_to_its_html()
    {
        _site.Write(Sections, """ "unlisted": [ "hidden.md" ], """,
            ("index.md", "---\nlayout: home\n---\n# Home\n"),
            ("learn/README.md", "# Learn\n"),
            ("learn/one.md", "# One\n"),
            ("hidden.md", "# Hidden\n\nUnlisted pages get a copy too.\n"));

        await Assert.That(_site.Build().Errors).IsEmpty();

        await Assert.That(_site.Read("index.md")).IsEqualTo("---\nlayout: home\n---\n# Home\n");
        await Assert.That(_site.Read("learn/README.md")).IsEqualTo("# Learn\n");
        await Assert.That(File.Exists(Path.Combine(_site.Output, "learn", "index.html"))).IsTrue();
        await Assert.That(_site.Read("hidden.md")).IsEqualTo("# Hidden\n\nUnlisted pages get a copy too.\n");
    }

    [Test]
    public async Task Links_in_a_copy_lead_to_other_copies_and_files_on_the_site()
    {
        _site.Write(Sections, string.Empty,
            ("index.md", "# Home\n\nRead [the course](learn/), [chapter one](./learn/one.md#the-idea), [the source](../src/Program.cs), [the docs folder](learn/dot/), [the playground](playground/) and [the web](https://example.com/).\n\n```markdown\n[not a link](learn/)\n```\n"),
            ("learn/README.md", "# Learn\n\nBack [home](../index.md#home), or see [one](one.md) and ![a picture](dot/a.png).\n"),
            ("learn/one.md", "# One\n\n## The idea\n"),
            ("learn/dot/a.png", "png"));
        var source = Path.Combine(_site.Docs, "..", "src", "Program.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(source)!);
        File.WriteAllText(source, "// code");

        await Assert.That(_site.Build().Errors).IsEmpty();

        await Assert.That(_site.Read("index.md")).IsEqualTo("# Home\n\nRead [the course](learn/README.md), [chapter one](learn/one.md#the-idea), [the source](https://github.com/example/test/blob/master/src/Program.cs), [the docs folder](https://github.com/example/test/tree/master/docs/learn/dot), [the playground](playground/) and [the web](https://example.com/).\n\n```markdown\n[not a link](learn/)\n```\n");
        await Assert.That(_site.Read("learn/README.md")).IsEqualTo("# Learn\n\nBack [home](../index.md#home), or see [one](one.md) and ![a picture](dot/a.png).\n");
    }

    [Test]
    public async Task The_link_check_covers_the_markdown_copies()
    {
        _site.Write(Sections, string.Empty, ("index.md", "# Home\n"), ("learn/README.md", "# Learn\n"), ("learn/one.md", "# One\n"));
        await Assert.That(_site.Build().Errors).IsEmpty();
        File.WriteAllText(Path.Combine(_site.Output, "learn", "one.md"), "# One\n\n[gone](gone.md), [bad anchor](../index.md#nowhere), [good](README.md#learn).\n");

        var errors = LinkChecker.Check(_site.Output, ["playground"]);

        await Assert.That(errors.Count).IsEqualTo(2);
        await Assert.That(errors).Contains(error => error.Contains("learn/one.md", StringComparison.Ordinal) && error.Contains("gone.md", StringComparison.Ordinal));
        await Assert.That(errors).Contains(error => error.Contains("#nowhere", StringComparison.Ordinal));
    }
}
