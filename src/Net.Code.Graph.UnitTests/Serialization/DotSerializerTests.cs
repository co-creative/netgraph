using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Graphviz;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class DotSerializerTests
{
    private readonly record struct StructVertex(int Id, string Label);

    private sealed class ClassEdge(StructVertex source, StructVertex target, string kind) : IEdge<StructVertex>
    {
        public StructVertex Source { get; } = source;

        public StructVertex Target { get; } = target;

        public string Kind { get; } = kind;
    }

    private sealed class ClassVertex(string id, string label)
    {
        public string Id { get; } = id;

        public string Label { get; } = label;
    }

    private readonly record struct StructEdge(ClassVertex Source, ClassVertex Target, int Weight) : IEdge<ClassVertex>;

    [Fact]
    public void Write_directed_emits_expected_dot_with_labels_and_attributes()
    {
        var a = new StructVertex(1, "Alpha");
        var b = new StructVertex(2, "Beta");

        var graph = Graph.CreateDirected<StructVertex, ClassEdge>();
        graph.AddEdge(new ClassEdge(a, b, "road"));

        var options = new DotWriteOptions<StructVertex, ClassEdge>
        {
            GraphName = "Routes",
            GraphAttributes = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["rankdir"] = "LR"
            },
            VertexLabelSelector = vertex => vertex.Label,
            EdgeLabelSelector = edge => edge.Kind,
            EdgeAttributesSelector = _ => new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["color"] = "red"
            }
        };

        var dot = DotSerializer.WriteDirected(graph, vertex => vertex.Id.ToString(), options);

        Assert.Contains("digraph \"Routes\" {", dot, StringComparison.Ordinal);
        Assert.Contains("\"1\" [label=\"Alpha\"];", dot, StringComparison.Ordinal);
        Assert.Contains("\"2\" [label=\"Beta\"];", dot, StringComparison.Ordinal);
        Assert.Contains("\"1\" -> \"2\" [color=\"red\", label=\"road\"];", dot, StringComparison.Ordinal);
        Assert.Contains("rankdir=\"LR\";", dot, StringComparison.Ordinal);
    }

    [Fact]
    public void Write_undirected_uses_double_dash_operator()
    {
        var a = new ClassVertex("A", "Alpha");
        var b = new ClassVertex("B", "Beta");

        var graph = Graph.CreateUndirected<ClassVertex, StructEdge>();
        graph.AddEdge(new StructEdge(a, b, 5));

        var dot = DotSerializer.WriteUndirected(
            graph,
            vertex => vertex.Id,
            new DotWriteOptions<ClassVertex, StructEdge>
            {
                VertexLabelSelector = vertex => vertex.Label,
                EdgeLabelSelector = edge => edge.Weight.ToString()
            });

        Assert.Contains("graph \"G\" {", dot, StringComparison.Ordinal);
        Assert.Contains("\"A\" -- \"B\" [label=\"5\"];", dot, StringComparison.Ordinal);
    }

    [Fact]
    public void Write_directed_throws_for_blank_vertex_id()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(2, 3));

        Assert.Throws<ArgumentException>(() => DotSerializer.WriteDirected(
            graph,
            value => value == 2 ? " " : value.ToString()));
    }

    [Fact]
    public void Write_directed_is_deterministic_for_same_graph_and_options()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(1, 3),
            new Edge<int>(2, 3));

        var options = new DotWriteOptions<int, Edge<int>>
        {
            GraphName = "Deterministic",
            EdgeLabelSelector = edge => $"{edge.Source}->{edge.Target}"
        };

        var first = DotSerializer.WriteDirected(graph, value => value.ToString(), options);
        var second = DotSerializer.WriteDirected(graph, value => value.ToString(), options);

        Assert.Equal(first, second);
    }
}
