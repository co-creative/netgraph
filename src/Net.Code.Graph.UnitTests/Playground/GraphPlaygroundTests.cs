using Net.Code.Graph.Playground;

namespace Net.Code.Graph.UnitTests.Playground;

public sealed class GraphPlaygroundTests
{
    private const string WeightedDot = """
        digraph Roads {
          graph [label="Roads"];
          A -> B [weight=2];
          B -> C [weight=2.5];
          A -> C [weight=9];
        }
        """;

    [Fact]
    public void Load_renders_a_view_and_infers_the_weight_key()
    {
        var graph = GraphPlayground.Load(WeightedDot);

        Assert.Null(graph.Error);
        Assert.Equal("weight", graph.WeightKey);
        Assert.Equal(["A", "B", "C"], graph.Vertices);
        Assert.StartsWith("<!DOCTYPE html>", graph.Html.TrimStart(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("<title>Roads</title>", graph.Html, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_counts_steps_when_an_edge_has_no_weight()
    {
        var graph = GraphPlayground.Load("graph G { A -- B [weight=1]; B -- C; }");

        Assert.Null(graph.Error);
        Assert.Null(graph.WeightKey);
    }

    [Theory]
    [InlineData("digraph G { A -> ")]
    [InlineData("this is not a graph")]
    public void Load_reports_unreadable_text_without_throwing(string text)
    {
        var graph = GraphPlayground.Load(text);

        Assert.False(string.IsNullOrWhiteSpace(graph.Error));
        Assert.Null(graph.Document);
        Assert.Empty(graph.Html);
        Assert.Empty(graph.Vertices);
    }

    [Fact]
    public void Shortest_path_uses_weights_when_the_graph_has_them()
    {
        var graph = GraphPlayground.Load(WeightedDot);

        Assert.Equal("A -> B -> C (cost 4.5)", GraphPlayground.DescribeShortestPath(graph, "A", "C"));
    }

    [Fact]
    public void Shortest_path_counts_steps_in_an_unweighted_graph()
    {
        var graph = GraphPlayground.Load("graph G { A -- B; B -- C; A -- D; D -- C; }");

        Assert.Equal("A -> B -> C (cost 2)", GraphPlayground.DescribeShortestPath(graph, "A", "C"));
    }

    [Fact]
    public void Shortest_path_says_when_there_is_none()
    {
        var graph = GraphPlayground.Load("digraph G { A -> B; C; }");

        Assert.Equal("There is no path from B to A.", GraphPlayground.DescribeShortestPath(graph, "B", "A"));
    }

    [Fact]
    public void Shortest_path_explains_negative_weights_instead_of_throwing()
    {
        var graph = GraphPlayground.Load("digraph G { A -> B [weight=-1]; }");

        Assert.Null(graph.Error);
        Assert.Equal("Edge weights must be non-negative.", GraphPlayground.DescribeShortestPath(graph, "A", "B"));
    }

    [Fact]
    public void CSharp_for_a_weighted_graph_uses_a_record_edge_and_the_weight()
    {
        var code = GraphPlayground.ToCSharp(GraphPlayground.Load(WeightedDot), "A", "C");

        Assert.Contains("var graph = Graph.CreateDirected<string, Link>(", code, StringComparison.Ordinal);
        Assert.Contains("    new(\"B\", \"C\", 2.5),", code, StringComparison.Ordinal);
        Assert.Contains("var path = graph.ShortestPath(\"A\", \"C\", link => link.Weight);", code, StringComparison.Ordinal);
        Assert.Contains("record Link(string Source, string Target, double Weight) : IEdge<string>;", code, StringComparison.Ordinal);
    }

    [Fact]
    public void CSharp_for_an_unweighted_undirected_graph_uses_default_edges_and_adds_isolated_vertices()
    {
        var code = GraphPlayground.ToCSharp(GraphPlayground.Load("graph G { A -- \"say \\\"hi\\\"\"; Lonely; }"), "A", "Lonely");

        Assert.Contains("var graph = Graph.CreateUndirected<string>(", code, StringComparison.Ordinal);
        Assert.Contains("    new(\"A\", \"say \\\"hi\\\"\"),", code, StringComparison.Ordinal);
        Assert.Contains("graph.AddVertex(\"Lonely\");", code, StringComparison.Ordinal);
        Assert.DoesNotContain("Link", code, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""
        <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
          <key id="weight" for="edge" attr.name="weight" attr.type="double" />
          <graph edgedefault="directed">
            <node id="A" /><node id="B" /><node id="C" />
            <edge source="A" target="B"><data key="weight">1</data></edge>
            <edge source="B" target="C"><data key="weight">2</data></edge>
            <edge source="A" target="C"><data key="weight">10</data></edge>
          </graph>
        </graphml>
        """)]
    [InlineData("""
        graph [
          directed 1
          node [ id "A" ]
          node [ id "B" ]
          node [ id "C" ]
          edge [ source "A" target "B" weight 1 ]
          edge [ source "B" target "C" weight 2 ]
          edge [ source "A" target "C" weight 10 ]
        ]
        """)]
    public void GraphML_and_GML_are_detected_from_the_text_alone(string text)
    {
        var graph = GraphPlayground.Load(text);

        Assert.Null(graph.Error);
        Assert.True(graph.Document!.IsDirected);
        Assert.Equal("A -> B -> C (cost 3)", GraphPlayground.DescribeShortestPath(graph, "A", "C"));
    }

    [Fact]
    public void Every_sample_loads()
    {
        Assert.Contains(Samples.Default, Samples.Names);
        Assert.All(Samples.Names, name => Assert.Null(GraphPlayground.Load(Samples.Read(name)).Error));
    }
}
