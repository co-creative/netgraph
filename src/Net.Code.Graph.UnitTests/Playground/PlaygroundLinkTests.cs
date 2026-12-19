extern alias PlaygroundApp;

using PlaygroundApp::Net.Code.Graph.Playground;

namespace Net.Code.Graph.UnitTests.Playground;

public sealed class PlaygroundLinkTests
{
    [Fact]
    public void An_empty_query_is_an_empty_link()
    {
        Assert.Equal(new PlaygroundLink(), PlaygroundLink.Parse(null));
        Assert.Equal(new PlaygroundLink(), PlaygroundLink.Parse("?"));
        Assert.Equal(string.Empty, new PlaygroundLink().ToQuery());
    }

    [Fact]
    public void A_sample_link_reads_every_part_and_ignores_unknown_ones()
    {
        var link = PlaygroundLink.Parse("?sample=route-map&ask=path&from=A&to=F%20G&utm=x");

        Assert.Equal(new PlaygroundLink { Sample = "route-map", Ask = "path", From = "A", To = "F G" }, link);
    }

    [Fact]
    public void Links_round_trip_through_the_query_string()
    {
        var link = new PlaygroundLink { Graph = "digraph G { \"Zürich\" -> \"São Paulo\" [weight=2]; }", Ask = "bfs", From = "Zürich" };

        var query = link.ToQuery();

        Assert.StartsWith("?graph=", query, StringComparison.Ordinal);
        Assert.DoesNotContain("+", query, StringComparison.Ordinal);
        Assert.DoesNotContain("/", query, StringComparison.Ordinal);
        Assert.Equal(link, PlaygroundLink.Parse(query));
    }

    [Fact]
    public void Graph_text_wins_over_a_sample_when_writing()
    {
        var query = new PlaygroundLink { Sample = "route-map", Graph = "graph G { A -- B; }" }.ToQuery();

        Assert.DoesNotContain("sample=", query, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("not base64!")]
    [InlineData("AAAA")]
    public void Graph_values_that_do_not_decode_are_dropped(string value)
    {
        var link = PlaygroundLink.Parse("graph=" + value + "&ask=rank");

        Assert.Null(link.Graph);
        Assert.Equal("rank", link.Ask);
    }

    [Fact]
    public void Encoded_text_is_shorter_than_the_text_for_typical_graphs()
    {
        var text = Samples.Read("route-map");

        Assert.True(PlaygroundLink.EncodeText(text).Length < text.Length);
        Assert.True(PlaygroundLink.TryDecodeText(PlaygroundLink.EncodeText(text), out var decoded));
        Assert.Equal(text, decoded);
    }
}
