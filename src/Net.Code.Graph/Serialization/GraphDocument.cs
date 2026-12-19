using Net.Code.Graph.Serialization.GraphMl;

namespace Net.Code.Graph.Serialization;

/// <summary>
/// A graph read from a file: directed or undirected, with string vertex ids, and the attributes of its vertices,
/// edges and the graph itself.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="DirectedGraph"/> and <see cref="UndirectedGraph"/> is set, as <see cref="IsDirected"/>
/// says. Vertices keep the order of the file: first the vertices it declares, then those that only appear in edges.
/// </remarks>
public sealed class GraphDocument
{
    /// <summary>The attribute that <see cref="InferWeightAttribute"/> looks for: <c>weight</c>.</summary>
    public const string WeightAttribute = "weight";

    private GraphDocument(
        GraphFormat format,
        DirectedAdjacencyGraph<string, AttributedEdge>? directedGraph,
        UndirectedGraph<string, AttributedEdge>? undirectedGraph,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexAttributes,
        IReadOnlyList<GraphMlDataKey> dataKeys,
        IReadOnlyDictionary<string, string> graphAttributes)
    {
        Format = format;
        DirectedGraph = directedGraph;
        UndirectedGraph = undirectedGraph;
        VertexAttributes = vertexAttributes;
        DataKeys = dataKeys;
        GraphAttributes = GraphReader.CopyAttributes(graphAttributes);
    }

    /// <summary>Gets the format the graph was read from.</summary>
    public GraphFormat Format { get; }

    /// <summary>Gets a value indicating whether the graph is directed.</summary>
    public bool IsDirected => DirectedGraph is not null;

    /// <summary>Gets the graph when it is directed; otherwise <see langword="null"/>.</summary>
    public DirectedAdjacencyGraph<string, AttributedEdge>? DirectedGraph { get; }

    /// <summary>Gets the graph when it is undirected; otherwise <see langword="null"/>.</summary>
    public UndirectedGraph<string, AttributedEdge>? UndirectedGraph { get; }

    /// <summary>Gets the attributes of every vertex, by vertex id; a vertex without attributes has an empty dictionary.</summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> VertexAttributes { get; }

    /// <summary>Gets the attributes of the graph itself.</summary>
    public IReadOnlyDictionary<string, string> GraphAttributes { get; }

    /// <summary>Gets the GraphML data keys of the file; empty for every other format.</summary>
    public IReadOnlyList<GraphMlDataKey> DataKeys { get; }

    /// <summary>Gets the number of vertices.</summary>
    public int VertexCount => DirectedGraph?.VertexCount ?? UndirectedGraph!.VertexCount;

    /// <summary>Gets the number of edges.</summary>
    public int EdgeCount => DirectedGraph?.EdgeCount ?? UndirectedGraph!.EdgeCount;

    /// <summary>Gets the vertex ids, in file order.</summary>
    public IReadOnlyList<string> Vertices => DirectedGraph?.Vertices ?? UndirectedGraph!.Vertices;

    /// <summary>Gets the edges, in file order.</summary>
    public IReadOnlyList<AttributedEdge> Edges => DirectedGraph?.Edges ?? UndirectedGraph!.Edges;

    /// <summary>
    /// Gets the edge attribute to use as weight when none is named: <see cref="WeightAttribute"/> when every edge has a
    /// finite number for it, otherwise <see langword="null"/>, which means counting edges.
    /// </summary>
    /// <returns>The attribute name, or <see langword="null"/>.</returns>
    public string? InferWeightAttribute() =>
        EdgeCount > 0 && Edges.All(edge => edge.TryGetNumber(WeightAttribute, out _)) ? WeightAttribute : null;

    internal static GraphDocument ForDirected(
        GraphFormat format,
        DirectedAdjacencyGraph<string, AttributedEdge> graph,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexAttributes,
        IReadOnlyList<GraphMlDataKey> dataKeys,
        IReadOnlyDictionary<string, string> graphAttributes) =>
        new(format, graph, undirectedGraph: null, vertexAttributes, dataKeys, graphAttributes);

    internal static GraphDocument ForUndirected(
        GraphFormat format,
        UndirectedGraph<string, AttributedEdge> graph,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexAttributes,
        IReadOnlyList<GraphMlDataKey> dataKeys,
        IReadOnlyDictionary<string, string> graphAttributes) =>
        new(format, directedGraph: null, graph, vertexAttributes, dataKeys, graphAttributes);
}
