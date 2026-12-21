extern alias PlaygroundApp;

using Net.Code.Graph.Site;
using PlaygroundApp::Net.Code.Graph.Playground;

namespace Net.Code.Graph.UnitTests.Site;

public sealed class SiteBuilderTests : IDisposable
{
    private readonly TemporarySite _site = new();

    public void Dispose() => _site.Dispose();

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
    public async Task A_site_builds_with_live_views()
    {
        _site.Write(
            """[ { "id": "main", "title": "Main", "pages": [ "index.md", "learn/one.md" ] } ]""",
            string.Empty,
            ("index.md", "# Home\n\nRead [the chapter](learn/one.md).\n"),
            ("learn/one.md", "# One\n\n```dot live from=A\ndigraph G { A -> B; }\n```\n\n```dot live view=weak\ndigraph G { A -> B; }\n```\n"));

        await Assert.That(_site.Build()).IsEqualTo(0);

        await Assert.That(Directory.GetFiles(Path.Combine(_site.Output, "views"))).HasSingleItem();
        var chapter = _site.Read("learn/one.html");
        await Assert.That(chapter).Contains("class=\"live-graph");
        await Assert.That(chapter).Contains("src=\"../views/");
        await Assert.That(chapter).Contains("../playground/?");
        await Assert.That(_site.Read("assets/site.css")).Contains(".live-view");
    }

    [Test]
    public async Task A_live_block_that_cannot_be_read_fails_the_build()
    {
        _site.Write(
            """[ { "id": "main", "title": "Main", "pages": [ "index.md" ] } ]""",
            string.Empty,
            ("index.md", "# Home\n\n```dot live\nnot a graph\n```\n"));

        await Assert.That(_site.Build()).IsEqualTo(1);
    }
}
