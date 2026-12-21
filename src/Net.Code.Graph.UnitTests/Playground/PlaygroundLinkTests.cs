extern alias PlaygroundApp;

using PlaygroundApp::Net.Code.Graph.Playground;

namespace Net.Code.Graph.UnitTests.Playground;

public sealed class PlaygroundLinkTests
{
    [Test]
    public async Task An_empty_query_is_an_empty_link()
    {
        await Assert.That(PlaygroundLink.Parse(null)).IsEqualTo(new PlaygroundLink());
        await Assert.That(PlaygroundLink.Parse("?")).IsEqualTo(new PlaygroundLink());
        await Assert.That(new PlaygroundLink().ToQuery()).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task A_sample_link_reads_every_part_and_ignores_unknown_ones()
    {
        var link = PlaygroundLink.Parse("?sample=route-map&ask=path&from=A&to=F%20G&utm=x");

        await Assert.That(link).IsEqualTo(new PlaygroundLink { Sample = "route-map", Ask = "path", From = "A", To = "F G" });
    }

    [Test]
    public async Task Links_round_trip_through_the_query_string()
    {
        var link = new PlaygroundLink { Graph = "digraph G { \"Zürich\" -> \"São Paulo\" [weight=2]; }", Ask = "bfs", From = "Zürich" };

        var query = link.ToQuery();

        await Assert.That(query).StartsWith("?graph=");
        await Assert.That(query).DoesNotContain("+");
        await Assert.That(query).DoesNotContain("/");
        await Assert.That(PlaygroundLink.Parse(query)).IsEqualTo(link);
    }

    [Test]
    public async Task Graph_text_wins_over_a_sample_when_writing()
    {
        var query = new PlaygroundLink { Sample = "route-map", Graph = "graph G { A -- B; }" }.ToQuery();

        await Assert.That(query).DoesNotContain("sample=");
    }

    [Test]
    [Arguments("not base64!")]
    [Arguments("AAAA")]
    public async Task Graph_values_that_do_not_decode_are_dropped(string value)
    {
        var link = PlaygroundLink.Parse("graph=" + value + "&ask=rank");

        await Assert.That(link.Graph).IsNull();
        await Assert.That(link.Ask).IsEqualTo("rank");
    }

    [Test]
    public async Task Encoded_text_is_shorter_than_the_text_for_typical_graphs()
    {
        var text = Samples.Read("route-map");

        await Assert.That(PlaygroundLink.EncodeText(text).Length < text.Length).IsTrue();
        await Assert.That(PlaygroundLink.TryDecodeText(PlaygroundLink.EncodeText(text), out var decoded)).IsTrue();
        await Assert.That(decoded).IsEqualTo(text);
    }
}
