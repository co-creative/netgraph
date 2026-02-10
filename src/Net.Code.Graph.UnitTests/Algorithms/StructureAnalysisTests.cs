using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class StructureAnalysisTests
{
    private readonly record struct VertexId(int Value);

    private sealed record VertexNode(string Id);

    private sealed class NodeEdge(VertexNode source, VertexNode target) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;
    }

    [Fact]
    public void Topological_sort_returns_valid_order_for_record_struct_vertices()
    {
        var graph = Graph.CreateDirected<VertexId>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);
        var v5 = new VertexId(5);
        var v6 = new VertexId(6);

        graph.AddEdge(new Edge<VertexId>(v1, v2));
        graph.AddEdge(new Edge<VertexId>(v1, v3));
        graph.AddEdge(new Edge<VertexId>(v2, v4));
        graph.AddEdge(new Edge<VertexId>(v3, v4));
        graph.AddEdge(new Edge<VertexId>(v4, v5));
        graph.AddEdge(new Edge<VertexId>(v2, v6));

        var result = graph.TopologicalSort();

        Assert.False(result.HasCycle);
        Assert.Equal(graph.VertexCount, result.Order.Count);
        AssertAllEdgesAreForward(graph, result.Order);
    }

    [Fact]
    public void Topological_sort_supports_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");
        var d = new VertexNode("D");

        var graph = Graph.CreateDirected<VertexNode, NodeEdge>();
        graph.AddEdge(new NodeEdge(a, b));
        graph.AddEdge(new NodeEdge(a, c));
        graph.AddEdge(new NodeEdge(c, d));

        var result = graph.TopologicalSort();

        Assert.False(result.HasCycle);
        AssertAllEdgesAreForward(graph, result.Order);
    }

    [Fact]
    public void Topological_sort_reports_cycle_vertices()
    {
        var graph = Graph.CreateDirected<int>();
        graph.AddEdge(new Edge<int>(1, 2));
        graph.AddEdge(new Edge<int>(2, 1));
        graph.AddEdge(new Edge<int>(3, 4));

        var result = graph.TopologicalSort();

        Assert.True(result.HasCycle);
        Assert.Equal([3, 4], result.Order);
        Assert.Equal([1, 2], result.CycleVertices.OrderBy(v => v));
    }

    [Fact]
    public void Weakly_connected_components_partitions_disconnected_graph_with_stable_order()
    {
        var graph = Graph.CreateDirected<int>();
        graph.AddEdge(new Edge<int>(1, 2));
        graph.AddEdge(new Edge<int>(2, 3));
        graph.AddEdge(new Edge<int>(4, 5));
        graph.AddVertex(6);

        var result = graph.WeaklyConnectedComponents();

        Assert.Equal(3, result.ComponentCount);
        Assert.Equal([1, 2, 3], result.Components[0]);
        Assert.Equal([4, 5], result.Components[1]);
        Assert.Equal([6], result.Components[2]);
        Assert.True(result.TryGetComponentIndex(5, out var componentIndex));
        Assert.Equal(1, componentIndex);
    }

    [Fact]
    public void Strongly_connected_components_detect_cycles_and_singletons()
    {
        var graph = Graph.CreateDirected<int>();
        graph.AddEdge(new Edge<int>(1, 2));
        graph.AddEdge(new Edge<int>(2, 1));
        graph.AddEdge(new Edge<int>(2, 3));
        graph.AddEdge(new Edge<int>(3, 4));
        graph.AddEdge(new Edge<int>(4, 3));
        graph.AddEdge(new Edge<int>(4, 5));

        var result = graph.StronglyConnectedComponents();

        Assert.Equal(3, result.ComponentCount);
        Assert.Equal([1, 2], result.Components[0]);
        Assert.Equal([3, 4], result.Components[1]);
        Assert.Equal([5], result.Components[2]);
    }

    [Fact]
    public void Strongly_connected_components_support_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");

        var graph = Graph.CreateDirected<VertexNode, NodeEdge>();
        graph.AddEdge(new NodeEdge(a, b));
        graph.AddEdge(new NodeEdge(b, a));
        graph.AddEdge(new NodeEdge(b, c));

        var result = graph.StronglyConnectedComponents();

        Assert.Equal(2, result.ComponentCount);
        Assert.Equal([a, b], result.Components[0]);
        Assert.Equal([c], result.Components[1]);
    }

    private static void AssertAllEdgesAreForward<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        IReadOnlyList<TVertex> order)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var indexByVertex = new Dictionary<TVertex, int>(EqualityComparer<TVertex>.Default);
        for (var i = 0; i < order.Count; i++)
        {
            indexByVertex[order[i]] = i;
        }

        foreach (var edge in graph.Edges)
        {
            Assert.True(indexByVertex[edge.Source] < indexByVertex[edge.Target]);
        }
    }
}
