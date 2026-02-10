using System.Xml;
using System.Xml.Linq;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.Serialization.GraphMl;

/// <summary>
/// GraphML serializer for the MVP GraphML subset.
/// </summary>
public static class GraphMlSerializer
{
    private static readonly XNamespace GraphMlNamespace = "http://graphml.graphdrawing.org/xmlns";

    /// <summary>
    /// Writes a directed graph as GraphML.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to write.</param>
    /// <param name="vertexIdSelector">Maps vertices to GraphML node ids.</param>
    /// <returns>GraphML document text.</returns>
    public static string WriteDirected<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, string> vertexIdSelector)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertexIdSelector);

        return WriteGraph(
            graph.Vertices,
            graph.Edges,
            edge => edge.Source,
            edge => edge.Target,
            "directed",
            vertexIdSelector);
    }

    /// <summary>
    /// Writes an undirected graph as GraphML.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to write.</param>
    /// <param name="vertexIdSelector">Maps vertices to GraphML node ids.</param>
    /// <returns>GraphML document text.</returns>
    public static string WriteUndirected<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, string> vertexIdSelector)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertexIdSelector);

        return WriteGraph(
            graph.Vertices,
            graph.Edges,
            edge => edge.Source,
            edge => edge.Target,
            "undirected",
            vertexIdSelector);
    }

    /// <summary>
    /// Reads a directed graph from GraphML.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <param name="graphMl">GraphML document text.</param>
    /// <param name="vertexFactory">Maps GraphML node ids to vertices.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Directed graph with default edge type.</returns>
    public static DirectedAdjacencyGraph<TVertex, Edge<TVertex>> ReadDirected<TVertex>(
        string graphMl,
        Func<string, TVertex> vertexFactory,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
    {
        ArgumentNullException.ThrowIfNull(vertexFactory);

        var parsed = ParseGraph(graphMl, "directed");
        var graph = Graph.CreateDirected<TVertex>(vertexComparer);
        PopulateGraph(
            parsed,
            vertexFactory,
            vertex => _ = graph.AddVertex(vertex),
            (source, target) => _ = graph.AddEdge(new Edge<TVertex>(source, target)));
        return graph;
    }

    /// <summary>
    /// Reads an undirected graph from GraphML.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <param name="graphMl">GraphML document text.</param>
    /// <param name="vertexFactory">Maps GraphML node ids to vertices.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Undirected graph with default edge type.</returns>
    public static UndirectedGraph<TVertex, Edge<TVertex>> ReadUndirected<TVertex>(
        string graphMl,
        Func<string, TVertex> vertexFactory,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
    {
        ArgumentNullException.ThrowIfNull(vertexFactory);

        var parsed = ParseGraph(graphMl, "undirected");
        var graph = Graph.CreateUndirected<TVertex>(vertexComparer);
        PopulateGraph(
            parsed,
            vertexFactory,
            vertex => _ = graph.AddVertex(vertex),
            (source, target) => _ = graph.AddEdge(new Edge<TVertex>(source, target)));
        return graph;
    }

    private static string WriteGraph<TVertex, TEdge>(
        IEnumerable<TVertex> vertices,
        IEnumerable<TEdge> edges,
        Func<TEdge, TVertex> sourceSelector,
        Func<TEdge, TVertex> targetSelector,
        string edgeDefault,
        Func<TVertex, string> vertexIdSelector)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var orderedVertices = new List<TVertex>();
        var vertexIdByVertex = new Dictionary<TVertex, string>(EqualityComparer<TVertex>.Default);
        var usedIds = new HashSet<string>(StringComparer.Ordinal);

        void RegisterVertex(TVertex vertex)
        {
            if (vertexIdByVertex.ContainsKey(vertex))
            {
                return;
            }

            var id = vertexIdSelector(vertex);
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Vertex ids must be non-empty.", nameof(vertexIdSelector));
            }

            if (!usedIds.Add(id))
            {
                throw new ArgumentException("Vertex ids must be unique.", nameof(vertexIdSelector));
            }

            vertexIdByVertex[vertex] = id;
            orderedVertices.Add(vertex);
        }

        foreach (var vertex in vertices)
        {
            RegisterVertex(vertex);
        }

        var orderedEdges = new List<TEdge>();
        foreach (var edge in edges)
        {
            RegisterVertex(sourceSelector(edge));
            RegisterVertex(targetSelector(edge));
            orderedEdges.Add(edge);
        }

        var graphElement = new XElement(
            GraphMlNamespace + "graph",
            new XAttribute("edgedefault", edgeDefault),
            orderedVertices.Select(vertex => new XElement(
                GraphMlNamespace + "node",
                new XAttribute("id", vertexIdByVertex[vertex]))),
            orderedEdges.Select((edge, index) => new XElement(
                GraphMlNamespace + "edge",
                new XAttribute("id", $"e{index}"),
                new XAttribute("source", vertexIdByVertex[sourceSelector(edge)]),
                new XAttribute("target", vertexIdByVertex[targetSelector(edge)]))));

        var document = new XDocument(
            new XElement(GraphMlNamespace + "graphml", graphElement));

        return document.ToString();
    }

    private static void PopulateGraph<TVertex>(
        ParsedGraph parsed,
        Func<string, TVertex> vertexFactory,
        Action<TVertex> addVertex,
        Action<TVertex, TVertex> addEdge)
        where TVertex : notnull
    {
        var vertexById = new Dictionary<string, TVertex>(StringComparer.Ordinal);

        foreach (var id in parsed.NodeIds)
        {
            var vertex = vertexFactory(id);
            if (vertex is null)
            {
                throw new FormatException("Vertex factory must return a non-null value.");
            }

            addVertex(vertex);
            vertexById[id] = vertex;
        }

        foreach (var edge in parsed.Edges)
        {
            if (!vertexById.TryGetValue(edge.SourceId, out var source))
            {
                throw new FormatException($"Edge source '{edge.SourceId}' references an unknown node.");
            }

            if (!vertexById.TryGetValue(edge.TargetId, out var target))
            {
                throw new FormatException($"Edge target '{edge.TargetId}' references an unknown node.");
            }

            addEdge(source, target);
        }
    }

    private static ParsedGraph ParseGraph(string graphMl, string expectedEdgeDefault)
    {
        ArgumentNullException.ThrowIfNull(graphMl);

        XDocument document;
        try
        {
            document = XDocument.Parse(graphMl, LoadOptions.None);
        }
        catch (XmlException exception)
        {
            throw new FormatException("GraphML is not valid XML.", exception);
        }

        var root = document.Root;
        if (root is null || root.Name != GraphMlNamespace + "graphml")
        {
            throw new FormatException("GraphML root element is missing or invalid.");
        }

        var graphs = root.Elements(GraphMlNamespace + "graph").ToArray();
        if (graphs.Length != 1)
        {
            throw new NotSupportedException("Exactly one <graph> element is supported.");
        }

        var graphElement = graphs[0];
        var edgeDefault = (string?)graphElement.Attribute("edgedefault");
        if (!string.Equals(edgeDefault, expectedEdgeDefault, StringComparison.Ordinal))
        {
            throw new NotSupportedException(
                $"Graph edge default '{edgeDefault ?? "(missing)"}' is not supported for this operation.");
        }

        if (graphElement.Elements(GraphMlNamespace + "hyperedge").Any() ||
            graphElement.Elements(GraphMlNamespace + "port").Any() ||
            graphElement.Elements(GraphMlNamespace + "endpoint").Any())
        {
            throw new NotSupportedException("Hyperedges, ports, and endpoints are not supported.");
        }

        var nodeIds = new List<string>();
        var seenNodeIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var node in graphElement.Elements(GraphMlNamespace + "node"))
        {
            var nodeId = (string?)node.Attribute("id");
            if (string.IsNullOrWhiteSpace(nodeId))
            {
                throw new FormatException("Node id is required.");
            }

            if (!seenNodeIds.Add(nodeId))
            {
                throw new FormatException($"Duplicate node id '{nodeId}'.");
            }

            nodeIds.Add(nodeId);
        }

        var edges = new List<ParsedEdge>();
        foreach (var edge in graphElement.Elements(GraphMlNamespace + "edge"))
        {
            var sourceId = (string?)edge.Attribute("source");
            var targetId = (string?)edge.Attribute("target");
            if (string.IsNullOrWhiteSpace(sourceId) || string.IsNullOrWhiteSpace(targetId))
            {
                throw new FormatException("Edge source and target are required.");
            }

            edges.Add(new ParsedEdge(sourceId, targetId));
        }

        return new ParsedGraph(nodeIds, edges);
    }

    private sealed class ParsedGraph
    {
        public ParsedGraph(IReadOnlyList<string> nodeIds, IReadOnlyList<ParsedEdge> edges)
        {
            NodeIds = nodeIds;
            Edges = edges;
        }

        public IReadOnlyList<string> NodeIds { get; }

        public IReadOnlyList<ParsedEdge> Edges { get; }
    }

    private readonly record struct ParsedEdge(string SourceId, string TargetId);
}
