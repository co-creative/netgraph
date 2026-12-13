using Net.Code.Graph.Serialization.GraphMl;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.Formats;

/// <summary>
/// A graph read from a file, directed or undirected, with string vertices and the attributes of its vertices, edges and graph.
/// </summary>
internal sealed class GraphDocument
{
    private GraphDocument(
        bool isDirected,
        DirectedAdjacencyGraph<string, AttributedEdge>? directedGraph,
        UndirectedGraph<string, AttributedEdge>? undirectedGraph,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
        IReadOnlyList<GraphMlDataKey> dataKeys,
        IReadOnlyDictionary<string, string> graphData)
    {
        IsDirected = isDirected;
        DirectedGraph = directedGraph;
        UndirectedGraph = undirectedGraph;
        VertexDataById = vertexDataById;
        DataKeys = dataKeys;
        GraphData = GraphDocumentReader.CopyData(graphData);
    }

    public bool IsDirected { get; }

    public DirectedAdjacencyGraph<string, AttributedEdge>? DirectedGraph { get; }

    public UndirectedGraph<string, AttributedEdge>? UndirectedGraph { get; }

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> VertexDataById { get; }

    public IReadOnlyList<GraphMlDataKey> DataKeys { get; }

    public IReadOnlyDictionary<string, string> GraphData { get; }

    public int VertexCount => IsDirected ? DirectedGraph!.VertexCount : UndirectedGraph!.VertexCount;

    public int EdgeCount => IsDirected ? DirectedGraph!.EdgeCount : UndirectedGraph!.EdgeCount;

    public IEnumerable<string> Vertices => IsDirected ? DirectedGraph!.Vertices : UndirectedGraph!.Vertices;

    public IEnumerable<AttributedEdge> Edges => IsDirected ? DirectedGraph!.Edges : UndirectedGraph!.Edges;

    /// <summary>
    /// The edge attribute to use as weight when none is named: <c>weight</c> when every edge has a finite number
    /// for it, otherwise <see langword="null"/>, which means counting steps.
    /// </summary>
    public string? InferWeightKey() =>
        EdgeCount > 0 && Edges.All(edge => edge.TryGetNumber(DefaultWeightKey, out _)) ? DefaultWeightKey : null;

    /// <summary>The attribute name that <see cref="InferWeightKey"/> looks for.</summary>
    public const string DefaultWeightKey = "weight";

    public static GraphDocument ForDirected(
        DirectedAdjacencyGraph<string, AttributedEdge> graph,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
        IReadOnlyList<GraphMlDataKey> dataKeys,
        IReadOnlyDictionary<string, string> graphData) =>
        new(
            isDirected: true,
            graph,
            undirectedGraph: null,
            vertexDataById,
            dataKeys,
            graphData);

    public static GraphDocument ForUndirected(
        UndirectedGraph<string, AttributedEdge> graph,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
        IReadOnlyList<GraphMlDataKey> dataKeys,
        IReadOnlyDictionary<string, string> graphData) =>
        new(
            isDirected: false,
            directedGraph: null,
            graph,
            vertexDataById,
            dataKeys,
            graphData);
}
