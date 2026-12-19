using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Catalog;

namespace Net.Code.Graph.UnitTests.Catalog;

/// <summary>The facts the advisor measures about a graph, each computed only when a rule asks for it.</summary>
public sealed class GraphFactsTests
{
    private static GraphFacts Facts(string dot, string weightKey = "weight", string? heuristicKey = null) =>
        new(GraphReader.Read(dot, GraphFormat.Dot), weightKey, heuristicKey);

    [Fact]
    public void Direction_and_size_come_from_the_graph()
    {
        var facts = Facts("digraph { A -> B; B -> C; D; }");

        Assert.True(facts.Directed);
        Assert.Equal(4, facts.VertexCount);
        Assert.Equal(2, facts.EdgeCount);
        Assert.False(Facts("graph { A -- B; }").Directed);
    }

    [Theory]
    [InlineData("digraph { A -> B [weight=1]; B -> C [weight=2.5]; }", true)]
    [InlineData("digraph { A -> B [weight=1]; B -> C; }", false)]
    [InlineData("digraph { A -> B [weight=1]; B -> C [weight=far]; }", false)]
    [InlineData("digraph { A; }", true)]
    public void Weighted_means_a_number_on_every_edge(string dot, bool weighted)
    {
        Assert.Equal(weighted, Facts(dot).Weighted);
    }

    [Fact]
    public void Weighted_reads_the_named_attribute()
    {
        Assert.True(Facts("digraph { A -> B [cost=1]; }", weightKey: "cost").Weighted);
        Assert.False(Facts("digraph { A -> B [cost=1]; }").Weighted);
    }

    [Theory]
    [InlineData("digraph { A -> B [weight=1]; B -> C [weight=-2]; }", true)]
    [InlineData("digraph { A -> B [weight=1]; B -> C [weight=0]; }", false)]
    [InlineData("digraph { A -> B [weight=1]; B -> C; }", false)]
    public void Negative_weights_are_detected(string dot, bool negative)
    {
        Assert.Equal(negative, Facts(dot).HasNegativeWeights);
    }

    [Theory]
    [InlineData("digraph { A -> B; B -> C; A -> C; }", true)]
    [InlineData("digraph { A -> B; B -> C; C -> A; }", false)]
    [InlineData("digraph { A -> A; }", false)]
    [InlineData("graph { A -- B; B -- C; D -- E; }", true)]
    [InlineData("graph { A -- B; B -- C; C -- A; }", false)]
    [InlineData("graph { A -- A; }", false)]
    public void Acyclic_follows_the_edge_directions_of_a_directed_graph(string dot, bool acyclic)
    {
        Assert.Equal(acyclic, Facts(dot).IsAcyclic);
    }

    [Theory]
    [InlineData("graph { A -- B; B -- C; C -- D; D -- A; }", true)]
    [InlineData("graph { A -- B; B -- C; C -- A; }", false)]
    [InlineData("digraph { A -> B; B -> C; A -> C; }", false)]
    [InlineData("graph { A -- B; C -- D; E; }", true)]
    [InlineData("graph { A -- A; }", false)]
    public void Bipartite_ignores_the_edge_directions(string dot, bool bipartite)
    {
        Assert.Equal(bipartite, Facts(dot).IsBipartite);
    }

    [Fact]
    public void A_heuristic_needs_its_key_and_a_number_on_every_vertex()
    {
        const string Dot = "digraph { A [h=2]; B [h=0]; A -> B [weight=2]; }";

        Assert.True(Facts(Dot, heuristicKey: "h").HasHeuristic);
        Assert.False(Facts(Dot).HasHeuristic);
        Assert.False(Facts("digraph { A [h=2]; A -> B [weight=2]; }", heuristicKey: "h").HasHeuristic);
    }

    [Theory]
    [InlineData("digraph { A -> B; B -> C; }", 2d / 6)]
    [InlineData("graph { A -- B; B -- C; }", 2d / 3)]
    [InlineData("graph { A; }", 0d)]
    public void Density_counts_edges_against_the_pairs_a_graph_can_join(string dot, double density)
    {
        Assert.Equal(density, Facts(dot).Density, 12);
    }

    [Fact]
    public void Only_the_facts_asked_for_are_measured()
    {
        var facts = Facts("digraph { A -> B [weight=-1]; }");

        Assert.True(facts.HasNegativeWeights);
        var measured = facts.Measured;

        Assert.True(measured.Directed);
        Assert.Equal(2, measured.VertexCount);
        Assert.True(measured.HasNegativeWeights);
        Assert.Null(measured.Weighted);
        Assert.Null(measured.IsAcyclic);
        Assert.Null(measured.IsBipartite);
        Assert.Null(measured.HasHeuristic);
        Assert.Null(measured.Density);
    }
}
