using System.Xml;
using System.Xml.Linq;

namespace Net.Code.Graph.Serialization.GraphMl;

/// <summary>
/// GraphML serializer for the supported GraphML subset.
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
        where TEdge : IEdge<TVertex> =>
        WriteDirected(graph, vertexIdSelector, options: null);

    /// <summary>
    /// Writes a directed graph as GraphML with optional data-key and data-element output.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to write.</param>
    /// <param name="vertexIdSelector">Maps vertices to GraphML node ids.</param>
    /// <param name="options">Optional write options for GraphML key and data output.</param>
    /// <returns>GraphML document text.</returns>
    public static string WriteDirected<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, string> vertexIdSelector,
        GraphMlWriteOptions<TVertex, TEdge>? options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertexIdSelector);

        return WriteGraph(
            graph.Vertices,
            graph.VertexComparer,
            graph.Edges,
            edge => edge.Source,
            edge => edge.Target,
            "directed",
            vertexIdSelector,
            options);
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
        where TEdge : IEdge<TVertex> =>
        WriteUndirected(graph, vertexIdSelector, options: null);

    /// <summary>
    /// Writes an undirected graph as GraphML with optional data-key and data-element output.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to write.</param>
    /// <param name="vertexIdSelector">Maps vertices to GraphML node ids.</param>
    /// <param name="options">Optional write options for GraphML key and data output.</param>
    /// <returns>GraphML document text.</returns>
    public static string WriteUndirected<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, string> vertexIdSelector,
        GraphMlWriteOptions<TVertex, TEdge>? options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertexIdSelector);

        return WriteGraph(
            graph.Vertices,
            graph.VertexComparer,
            graph.Edges,
            edge => edge.Source,
            edge => edge.Target,
            "undirected",
            vertexIdSelector,
            options);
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

        var readResult = ReadDirectedWithData<TVertex, Edge<TVertex>>(
            graphMl,
            (id, _) => vertexFactory(id),
            (source, target, _) => new Edge<TVertex>(source, target),
            vertexComparer);

        return readResult.Graph;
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

        var readResult = ReadUndirectedWithData<TVertex, Edge<TVertex>>(
            graphMl,
            (id, _) => vertexFactory(id),
            (source, target, _) => new Edge<TVertex>(source, target),
            vertexComparer);

        return readResult.Graph;
    }

    /// <summary>
    /// Reads a directed graph from GraphML and exposes parsed GraphML data-key metadata.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graphMl">GraphML document text.</param>
    /// <param name="vertexFactory">Maps node id and node data to a vertex.</param>
    /// <param name="edgeFactory">Maps source, target, and edge data to an edge.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Graph and parsed GraphML metadata.</returns>
    public static GraphMlReadResult<DirectedAdjacencyGraph<TVertex, TEdge>> ReadDirectedWithData<TVertex, TEdge>(
        string graphMl,
        Func<string, IReadOnlyDictionary<string, string>, TVertex> vertexFactory,
        Func<TVertex, TVertex, IReadOnlyDictionary<string, string>, TEdge> edgeFactory,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(vertexFactory);
        ArgumentNullException.ThrowIfNull(edgeFactory);

        var parsed = ParseGraph(graphMl, "directed");
        var graph = Graph.CreateDirected<TVertex, TEdge>(vertexComparer);
        var vertexById = new Dictionary<string, TVertex>(StringComparer.Ordinal);

        foreach (var node in parsed.Nodes)
        {
            var vertex = vertexFactory(node.Id, node.Data);
            if (vertex is null)
            {
                throw new FormatException("Vertex factory must return a non-null value.");
            }

            graph.AddVertex(vertex);
            vertexById[node.Id] = vertex;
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

            var mappedEdge = edgeFactory(source, target, edge.Data);
            if (mappedEdge is null)
            {
                throw new FormatException("Edge factory must return a non-null value.");
            }

            graph.AddEdge(mappedEdge);
        }

        return new GraphMlReadResult<DirectedAdjacencyGraph<TVertex, TEdge>>(
            graph,
            parsed.DataKeys,
            parsed.GraphData);
    }

    /// <summary>
    /// Reads an undirected graph from GraphML and exposes parsed GraphML data-key metadata.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graphMl">GraphML document text.</param>
    /// <param name="vertexFactory">Maps node id and node data to a vertex.</param>
    /// <param name="edgeFactory">Maps source, target, and edge data to an edge.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Graph and parsed GraphML metadata.</returns>
    public static GraphMlReadResult<UndirectedGraph<TVertex, TEdge>> ReadUndirectedWithData<TVertex, TEdge>(
        string graphMl,
        Func<string, IReadOnlyDictionary<string, string>, TVertex> vertexFactory,
        Func<TVertex, TVertex, IReadOnlyDictionary<string, string>, TEdge> edgeFactory,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(vertexFactory);
        ArgumentNullException.ThrowIfNull(edgeFactory);

        var parsed = ParseGraph(graphMl, "undirected");
        var graph = Graph.CreateUndirected<TVertex, TEdge>(vertexComparer);
        var vertexById = new Dictionary<string, TVertex>(StringComparer.Ordinal);

        foreach (var node in parsed.Nodes)
        {
            var vertex = vertexFactory(node.Id, node.Data);
            if (vertex is null)
            {
                throw new FormatException("Vertex factory must return a non-null value.");
            }

            graph.AddVertex(vertex);
            vertexById[node.Id] = vertex;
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

            var mappedEdge = edgeFactory(source, target, edge.Data);
            if (mappedEdge is null)
            {
                throw new FormatException("Edge factory must return a non-null value.");
            }

            graph.AddEdge(mappedEdge);
        }

        return new GraphMlReadResult<UndirectedGraph<TVertex, TEdge>>(
            graph,
            parsed.DataKeys,
            parsed.GraphData);
    }

    private static string WriteGraph<TVertex, TEdge>(
        IEnumerable<TVertex> vertices,
        IEqualityComparer<TVertex> vertexComparer,
        IEnumerable<TEdge> edges,
        Func<TEdge, TVertex> sourceSelector,
        Func<TEdge, TVertex> targetSelector,
        string edgeDefault,
        Func<TVertex, string> vertexIdSelector,
        GraphMlWriteOptions<TVertex, TEdge>? options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var writeOptions = options ?? new GraphMlWriteOptions<TVertex, TEdge>();
        var keyById = CreateDataKeyMap(writeOptions.DataKeys, nameof(options));

        var graphData = writeOptions.GraphData ?? new Dictionary<string, string>(StringComparer.Ordinal);
        ValidateDataPayload(graphData, GraphMlDataKeyTarget.Graph, keyById, nameof(options));

        var orderedVertices = new List<TVertex>();
        var vertexIdByVertex = new Dictionary<TVertex, string>(vertexComparer);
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
            new XAttribute("edgedefault", edgeDefault));

        if (graphData.Count > 0)
        {
            graphElement.Add(CreateDataElements(graphData));
        }

        foreach (var vertex in orderedVertices)
        {
            var nodeElement = new XElement(
                GraphMlNamespace + "node",
                new XAttribute("id", vertexIdByVertex[vertex]));

            if (writeOptions.VertexDataSelector is not null)
            {
                var vertexData = writeOptions.VertexDataSelector(vertex)
                    ?? throw new ArgumentException("VertexDataSelector must return a non-null dictionary.", nameof(options));
                ValidateDataPayload(vertexData, GraphMlDataKeyTarget.Node, keyById, nameof(options));

                if (vertexData.Count > 0)
                {
                    nodeElement.Add(CreateDataElements(vertexData));
                }
            }

            graphElement.Add(nodeElement);
        }

        for (var index = 0; index < orderedEdges.Count; index++)
        {
            var edge = orderedEdges[index];

            var edgeElement = new XElement(
                GraphMlNamespace + "edge",
                new XAttribute("id", $"e{index}"),
                new XAttribute("source", vertexIdByVertex[sourceSelector(edge)]),
                new XAttribute("target", vertexIdByVertex[targetSelector(edge)]));

            if (writeOptions.EdgeDataSelector is not null)
            {
                var edgeData = writeOptions.EdgeDataSelector(edge)
                    ?? throw new ArgumentException("EdgeDataSelector must return a non-null dictionary.", nameof(options));
                ValidateDataPayload(edgeData, GraphMlDataKeyTarget.Edge, keyById, nameof(options));

                if (edgeData.Count > 0)
                {
                    edgeElement.Add(CreateDataElements(edgeData));
                }
            }

            graphElement.Add(edgeElement);
        }

        var rootElement = new XElement(GraphMlNamespace + "graphml");
        foreach (var dataKey in writeOptions.DataKeys)
        {
            rootElement.Add(CreateDataKeyElement(dataKey));
        }

        rootElement.Add(graphElement);

        var document = new XDocument(rootElement);
        return document.ToString();
    }

    private static IReadOnlyDictionary<string, GraphMlDataKey> CreateDataKeyMap(
        IReadOnlyList<GraphMlDataKey> dataKeys,
        string parameterName)
    {
        ArgumentNullException.ThrowIfNull(dataKeys);

        var keyById = new Dictionary<string, GraphMlDataKey>(StringComparer.Ordinal);
        foreach (var dataKey in dataKeys)
        {
            ArgumentNullException.ThrowIfNull(dataKey);

            if (!keyById.TryAdd(dataKey.Id, dataKey))
            {
                throw new ArgumentException($"GraphML data key id '{dataKey.Id}' is duplicated.", parameterName);
            }
        }

        return keyById;
    }

    private static XElement CreateDataKeyElement(GraphMlDataKey dataKey)
    {
        ArgumentNullException.ThrowIfNull(dataKey);

        return new XElement(
            GraphMlNamespace + "key",
            new XAttribute("id", dataKey.Id),
            new XAttribute("for", ToGraphMlTarget(dataKey.Target)),
            new XAttribute("attr.name", dataKey.AttributeName),
            new XAttribute("attr.type", dataKey.AttributeType));
    }

    private static IEnumerable<XElement> CreateDataElements(IReadOnlyDictionary<string, string> data)
    {
        foreach (var pair in data.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            yield return new XElement(
                GraphMlNamespace + "data",
                new XAttribute("key", pair.Key),
                pair.Value);
        }
    }

    private static void ValidateDataPayload(
        IReadOnlyDictionary<string, string> data,
        GraphMlDataKeyTarget target,
        IReadOnlyDictionary<string, GraphMlDataKey> keyById,
        string parameterName)
    {
        ArgumentNullException.ThrowIfNull(data);

        foreach (var pair in data)
        {
            if (string.IsNullOrWhiteSpace(pair.Key))
            {
                throw new ArgumentException("GraphML data keys must be non-empty.", parameterName);
            }

            if (!keyById.TryGetValue(pair.Key, out var dataKey))
            {
                throw new ArgumentException($"GraphML data key '{pair.Key}' is not declared.", parameterName);
            }

            if (!IsDataKeyTargetCompatible(dataKey.Target, target))
            {
                throw new ArgumentException(
                    $"GraphML data key '{pair.Key}' cannot be used for target '{ToGraphMlTarget(target)}'.",
                    parameterName);
            }

            if (pair.Value is null)
            {
                throw new ArgumentException($"GraphML data key '{pair.Key}' value must be non-null.", parameterName);
            }
        }
    }

    private static bool IsDataKeyTargetCompatible(GraphMlDataKeyTarget keyTarget, GraphMlDataKeyTarget payloadTarget) =>
        keyTarget == GraphMlDataKeyTarget.All || keyTarget == payloadTarget;

    private static string ToGraphMlTarget(GraphMlDataKeyTarget target) =>
        target switch
        {
            GraphMlDataKeyTarget.Graph => "graph",
            GraphMlDataKeyTarget.Node => "node",
            GraphMlDataKeyTarget.Edge => "edge",
            GraphMlDataKeyTarget.All => "all",
            _ => throw new ArgumentOutOfRangeException(nameof(target), target, "Unsupported GraphML key target.")
        };

    private static GraphMlDataKeyTarget ParseGraphMlTarget(string target)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (string.Equals(target, "graph", StringComparison.OrdinalIgnoreCase))
        {
            return GraphMlDataKeyTarget.Graph;
        }

        if (string.Equals(target, "node", StringComparison.OrdinalIgnoreCase))
        {
            return GraphMlDataKeyTarget.Node;
        }

        if (string.Equals(target, "edge", StringComparison.OrdinalIgnoreCase))
        {
            return GraphMlDataKeyTarget.Edge;
        }

        if (string.Equals(target, "all", StringComparison.OrdinalIgnoreCase))
        {
            return GraphMlDataKeyTarget.All;
        }

        throw new NotSupportedException($"GraphML key target '{target}' is not supported.");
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

        var dataKeys = ParseDataKeys(root);
        var keyById = CreateDataKeyMap(dataKeys, nameof(graphMl));
        var graphData = ParseDataPayload(graphElement, keyById, GraphMlDataKeyTarget.Graph);

        var nodes = new List<ParsedNode>();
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

            var nodeData = ParseDataPayload(node, keyById, GraphMlDataKeyTarget.Node);
            nodes.Add(new ParsedNode(nodeId, nodeData));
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

            var edgeData = ParseDataPayload(edge, keyById, GraphMlDataKeyTarget.Edge);
            edges.Add(new ParsedEdge(sourceId, targetId, edgeData));
        }

        return new ParsedGraph(dataKeys, graphData, nodes, edges);
    }

    private static IReadOnlyList<GraphMlDataKey> ParseDataKeys(XElement root)
    {
        var dataKeys = new List<GraphMlDataKey>();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var keyElement in root.Elements(GraphMlNamespace + "key"))
        {
            var id = (string?)keyElement.Attribute("id");
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new FormatException("GraphML key id is required.");
            }

            if (!seenIds.Add(id))
            {
                throw new FormatException($"Duplicate GraphML key id '{id}'.");
            }

            var rawTarget = (string?)keyElement.Attribute("for") ?? "all";
            var target = ParseGraphMlTarget(rawTarget);

            var attributeName = (string?)keyElement.Attribute("attr.name");
            if (string.IsNullOrWhiteSpace(attributeName))
            {
                attributeName = id;
            }

            var attributeType = (string?)keyElement.Attribute("attr.type");
            if (string.IsNullOrWhiteSpace(attributeType))
            {
                attributeType = "string";
            }

            dataKeys.Add(new GraphMlDataKey(id, target, attributeName, attributeType));
        }

        return dataKeys;
    }

    private static IReadOnlyDictionary<string, string> ParseDataPayload(
        XElement element,
        IReadOnlyDictionary<string, GraphMlDataKey> keyById,
        GraphMlDataKeyTarget payloadTarget)
    {
        var dataByKey = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var dataElement in element.Elements(GraphMlNamespace + "data"))
        {
            var keyId = (string?)dataElement.Attribute("key");
            if (string.IsNullOrWhiteSpace(keyId))
            {
                throw new FormatException("Data key is required.");
            }

            if (!keyById.TryGetValue(keyId, out var key))
            {
                throw new FormatException($"Data key '{keyId}' is not declared.");
            }

            if (!IsDataKeyTargetCompatible(key.Target, payloadTarget))
            {
                throw new FormatException(
                    $"Data key '{keyId}' cannot be used for target '{ToGraphMlTarget(payloadTarget)}'.");
            }

            if (!dataByKey.TryAdd(keyId, dataElement.Value))
            {
                throw new FormatException($"Duplicate data key '{keyId}' on one element.");
            }
        }

        return dataByKey;
    }

    private sealed class ParsedGraph
    {
        public ParsedGraph(
            IReadOnlyList<GraphMlDataKey> dataKeys,
            IReadOnlyDictionary<string, string> graphData,
            IReadOnlyList<ParsedNode> nodes,
            IReadOnlyList<ParsedEdge> edges)
        {
            DataKeys = dataKeys;
            GraphData = graphData;
            Nodes = nodes;
            Edges = edges;
        }

        public IReadOnlyList<GraphMlDataKey> DataKeys { get; }

        public IReadOnlyDictionary<string, string> GraphData { get; }

        public IReadOnlyList<ParsedNode> Nodes { get; }

        public IReadOnlyList<ParsedEdge> Edges { get; }
    }

    private readonly record struct ParsedNode(string Id, IReadOnlyDictionary<string, string> Data);

    private readonly record struct ParsedEdge(
        string SourceId,
        string TargetId,
        IReadOnlyDictionary<string, string> Data);
}
