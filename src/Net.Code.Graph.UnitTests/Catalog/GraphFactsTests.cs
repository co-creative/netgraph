using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Catalog;

namespace Net.Code.Graph.UnitTests.Catalog;

/// <summary>The facts the advisor measures about a graph, each computed only when a rule asks for it.</summary>
public sealed class GraphFactsTests
{
    private static GraphFacts Facts(string dot, string weightKey = "weight", string? heuristicKey = null) =>
        new(GraphReader.Read(dot, GraphFormat.Dot), weightKey, heuristicKey);

    [Test]
    public async Task Direction_and_size_come_from_the_graph()
    {
        var facts = Facts("digraph { A -> B; B -> C; D; }");

        await Assert.That(facts.Directed).IsTrue();
        await Assert.That(facts.VertexCount).IsEqualTo(4);
        await Assert.That(facts.EdgeCount).IsEqualTo(2);
        await Assert.That(Facts("graph { A -- B; }").Directed).IsFalse();
    }

    [Test]
    [Arguments("digraph { A -> B [weight=1]; B -> C [weight=2.5]; }", true)]
    [Arguments("digraph { A -> B [weight=1]; B -> C; }", false)]
    [Arguments("digraph { A -> B [weight=1]; B -> C [weight=far]; }", false)]
    [Arguments("digraph { A; }", true)]
    public async Task Weighted_means_a_number_on_every_edge(string dot, bool weighted)
    {
        await Assert.That(Facts(dot).Weighted).IsEqualTo(weighted);
    }

    [Test]
    public async Task Weighted_reads_the_named_attribute()
    {
        await Assert.That(Facts("digraph { A -> B [cost=1]; }", weightKey: "cost").Weighted).IsTrue();
        await Assert.That(Facts("digraph { A -> B [cost=1]; }").Weighted).IsFalse();
    }

    [Test]
    [Arguments("digraph { A -> B [weight=1]; B -> C [weight=-2]; }", true)]
    [Arguments("digraph { A -> B [weight=1]; B -> C [weight=0]; }", false)]
    [Arguments("digraph { A -> B [weight=1]; B -> C; }", false)]
    public async Task Negative_weights_are_detected(string dot, bool negative)
    {
        await Assert.That(Facts(dot).HasNegativeWeights).IsEqualTo(negative);
    }

    [Test]
    [Arguments("digraph { A -> B; B -> C; A -> C; }", true)]
    [Arguments("digraph { A -> B; B -> C; C -> A; }", false)]
    [Arguments("digraph { A -> A; }", false)]
    [Arguments("graph { A -- B; B -- C; D -- E; }", true)]
    [Arguments("graph { A -- B; B -- C; C -- A; }", false)]
    [Arguments("graph { A -- A; }", false)]
    public async Task Acyclic_follows_the_edge_directions_of_a_directed_graph(string dot, bool acyclic)
    {
        await Assert.That(Facts(dot).IsAcyclic).IsEqualTo(acyclic);
    }

    [Test]
    [Arguments("graph { A -- B; B -- C; C -- D; D -- A; }", true)]
    [Arguments("graph { A -- B; B -- C; C -- A; }", false)]
    [Arguments("digraph { A -> B; B -> C; A -> C; }", false)]
    [Arguments("graph { A -- B; C -- D; E; }", true)]
    [Arguments("graph { A -- A; }", false)]
    public async Task Bipartite_ignores_the_edge_directions(string dot, bool bipartite)
    {
        await Assert.That(Facts(dot).IsBipartite).IsEqualTo(bipartite);
    }

    [Test]
    public async Task A_heuristic_needs_its_key_and_a_number_on_every_vertex()
    {
        const string Dot = "digraph { A [h=2]; B [h=0]; A -> B [weight=2]; }";

        await Assert.That(Facts(Dot, heuristicKey: "h").HasHeuristic).IsTrue();
        await Assert.That(Facts(Dot).HasHeuristic).IsFalse();
        await Assert.That(Facts("digraph { A [h=2]; A -> B [weight=2]; }", heuristicKey: "h").HasHeuristic).IsFalse();
    }

    [Test]
    [Arguments("digraph { A -> B; B -> C; }", 2d / 6)]
    [Arguments("graph { A -- B; B -- C; }", 2d / 3)]
    [Arguments("graph { A; }", 0d)]
    public async Task Density_counts_edges_against_the_pairs_a_graph_can_join(string dot, double density)
    {
        await Assert.That(Math.Round(Facts(dot).Density, 12)).IsEqualTo(Math.Round(density, 12));
    }

    [Test]
    public async Task Only_the_facts_asked_for_are_measured()
    {
        var facts = Facts("digraph { A -> B [weight=-1]; }");

        await Assert.That(facts.HasNegativeWeights).IsTrue();
        var measured = facts.Measured;

        await Assert.That(measured.Directed).IsTrue();
        await Assert.That(measured.VertexCount).IsEqualTo(2);
        await Assert.That(measured.HasNegativeWeights).IsTrue();
        await Assert.That(measured.Weighted).IsNull();
        await Assert.That(measured.IsAcyclic).IsNull();
        await Assert.That(measured.IsBipartite).IsNull();
        await Assert.That(measured.HasHeuristic).IsNull();
        await Assert.That(measured.Density).IsNull();
    }
}
