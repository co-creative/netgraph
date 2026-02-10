using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.Msagl;

/// <summary>
/// Bridge entry points for exporting to and importing from MSAGL graph models through adapter contracts.
/// </summary>
public static class MsaglBridge
{
    /// <summary>
    /// Exports a directed graph through an MSAGL adapter.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TMsaglGraph">The target MSAGL graph model type.</typeparam>
    /// <param name="graph">Graph to export.</param>
    /// <param name="vertexIdSelector">Maps vertices to node ids.</param>
    /// <param name="adapter">MSAGL export adapter.</param>
    /// <param name="options">Optional export options.</param>
    /// <returns>The created MSAGL graph model.</returns>
    public static TMsaglGraph ExportDirected<TVertex, TEdge, TMsaglGraph>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, string> vertexIdSelector,
        IMsaglExportAdapter<TMsaglGraph> adapter,
        MsaglExportOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertexIdSelector);
        ArgumentNullException.ThrowIfNull(adapter);

        return ExportGraph(
            graph.Vertices,
            graph.Edges,
            edge => edge.Source,
            edge => edge.Target,
            isDirected: true,
            vertexIdSelector,
            adapter,
            options);
    }

    /// <summary>
    /// Exports an undirected graph through an MSAGL adapter.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TMsaglGraph">The target MSAGL graph model type.</typeparam>
    /// <param name="graph">Graph to export.</param>
    /// <param name="vertexIdSelector">Maps vertices to node ids.</param>
    /// <param name="adapter">MSAGL export adapter.</param>
    /// <param name="options">Optional export options.</param>
    /// <returns>The created MSAGL graph model.</returns>
    public static TMsaglGraph ExportUndirected<TVertex, TEdge, TMsaglGraph>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, string> vertexIdSelector,
        IMsaglExportAdapter<TMsaglGraph> adapter,
        MsaglExportOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertexIdSelector);
        ArgumentNullException.ThrowIfNull(adapter);

        return ExportGraph(
            graph.Vertices,
            graph.Edges,
            edge => edge.Source,
            edge => edge.Target,
            isDirected: false,
            vertexIdSelector,
            adapter,
            options);
    }

    /// <summary>
    /// Imports a directed graph model through an MSAGL adapter.
    /// </summary>
    /// <typeparam name="TMsaglGraph">The source MSAGL graph model type.</typeparam>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">MSAGL graph model to import.</param>
    /// <param name="adapter">MSAGL import adapter.</param>
    /// <param name="vertexFactory">Maps node ids to vertices.</param>
    /// <param name="edgeFactory">Maps source/target vertices to edges.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Imported directed graph.</returns>
    public static DirectedAdjacencyGraph<TVertex, TEdge> ImportDirected<TMsaglGraph, TVertex, TEdge>(
        TMsaglGraph graph,
        IMsaglImportAdapter<TMsaglGraph> adapter,
        Func<string, TVertex> vertexFactory,
        Func<TVertex, TVertex, TEdge> edgeFactory,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(adapter);
        ArgumentNullException.ThrowIfNull(vertexFactory);
        ArgumentNullException.ThrowIfNull(edgeFactory);

        if (!adapter.IsDirected(graph))
        {
            throw new NotSupportedException("MSAGL graph is not directed.");
        }

        var imported = Graph.CreateDirected<TVertex, TEdge>(vertexComparer);
        ImportGraph(
            graph,
            adapter,
            vertexFactory,
            edgeFactory,
            vertex => imported.AddVertex(vertex),
            edge => imported.AddEdge(edge));
        return imported;
    }

    /// <summary>
    /// Imports an undirected graph model through an MSAGL adapter.
    /// </summary>
    /// <typeparam name="TMsaglGraph">The source MSAGL graph model type.</typeparam>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">MSAGL graph model to import.</param>
    /// <param name="adapter">MSAGL import adapter.</param>
    /// <param name="vertexFactory">Maps node ids to vertices.</param>
    /// <param name="edgeFactory">Maps source/target vertices to edges.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Imported undirected graph.</returns>
    public static UndirectedGraph<TVertex, TEdge> ImportUndirected<TMsaglGraph, TVertex, TEdge>(
        TMsaglGraph graph,
        IMsaglImportAdapter<TMsaglGraph> adapter,
        Func<string, TVertex> vertexFactory,
        Func<TVertex, TVertex, TEdge> edgeFactory,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(adapter);
        ArgumentNullException.ThrowIfNull(vertexFactory);
        ArgumentNullException.ThrowIfNull(edgeFactory);

        if (adapter.IsDirected(graph))
        {
            throw new NotSupportedException("MSAGL graph is directed.");
        }

        var imported = Graph.CreateUndirected<TVertex, TEdge>(vertexComparer);
        ImportGraph(
            graph,
            adapter,
            vertexFactory,
            edgeFactory,
            vertex => imported.AddVertex(vertex),
            edge => imported.AddEdge(edge));
        return imported;
    }

    private static TMsaglGraph ExportGraph<TVertex, TEdge, TMsaglGraph>(
        IEnumerable<TVertex> vertices,
        IEnumerable<TEdge> edges,
        Func<TEdge, TVertex> sourceSelector,
        Func<TEdge, TVertex> targetSelector,
        bool isDirected,
        Func<TVertex, string> vertexIdSelector,
        IMsaglExportAdapter<TMsaglGraph> adapter,
        MsaglExportOptions<TVertex, TEdge>? options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var exportOptions = options ?? new MsaglExportOptions<TVertex, TEdge>();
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

        var targetGraph = adapter.CreateGraph(isDirected);
        foreach (var vertex in orderedVertices)
        {
            var label = exportOptions.VertexLabelSelector?.Invoke(vertex);
            adapter.AddNode(targetGraph, vertexIdByVertex[vertex], label);
        }

        foreach (var edge in orderedEdges)
        {
            var label = exportOptions.EdgeLabelSelector?.Invoke(edge);
            adapter.AddEdge(
                targetGraph,
                vertexIdByVertex[sourceSelector(edge)],
                vertexIdByVertex[targetSelector(edge)],
                label);
        }

        return targetGraph;
    }

    private static void ImportGraph<TGraph, TVertex, TEdge>(
        TGraph graph,
        IMsaglImportAdapter<TGraph> adapter,
        Func<string, TVertex> vertexFactory,
        Func<TVertex, TVertex, TEdge> edgeFactory,
        Action<TVertex> addVertex,
        Action<TEdge> addEdge)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertexById = new Dictionary<string, TVertex>(StringComparer.Ordinal);
        foreach (var nodeId in adapter.GetNodeIds(graph))
        {
            if (string.IsNullOrWhiteSpace(nodeId))
            {
                throw new FormatException("MSAGL node id must be non-empty.");
            }

            if (vertexById.ContainsKey(nodeId))
            {
                throw new FormatException($"Duplicate MSAGL node id '{nodeId}'.");
            }

            var vertex = vertexFactory(nodeId);
            if (vertex is null)
            {
                throw new FormatException("Vertex factory must return a non-null value.");
            }

            addVertex(vertex);
            vertexById[nodeId] = vertex;
        }

        foreach (var edge in adapter.GetEdges(graph))
        {
            if (string.IsNullOrWhiteSpace(edge.SourceId) || string.IsNullOrWhiteSpace(edge.TargetId))
            {
                throw new FormatException("MSAGL edge source and target ids must be non-empty.");
            }

            if (!vertexById.TryGetValue(edge.SourceId, out var source))
            {
                throw new FormatException($"MSAGL edge source '{edge.SourceId}' references an unknown node.");
            }

            if (!vertexById.TryGetValue(edge.TargetId, out var target))
            {
                throw new FormatException($"MSAGL edge target '{edge.TargetId}' references an unknown node.");
            }

            var mappedEdge = edgeFactory(source, target);
            if (mappedEdge is null)
            {
                throw new FormatException("Edge factory must return a non-null value.");
            }

            addEdge(mappedEdge);
        }
    }
}
