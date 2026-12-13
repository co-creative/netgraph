using Microsoft.Msagl.Core;
using Microsoft.Msagl.Core.Geometry;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Miscellaneous;
using MsaglEdge = Microsoft.Msagl.Core.Layout.Edge;
using MsaglNode = Microsoft.Msagl.Core.Layout.Node;

namespace Net.Code.Graph.Msagl;

/// <summary>
/// Lays out graphs with Microsoft Automatic Graph Layout (MSAGL) and reads the result back as a
/// <see cref="GraphLayout{TVertex, TEdge}"/>.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="ComputeLayout{TVertex, TEdge}(IReadOnlyDirectedGraph{TVertex, TEdge}, MsaglLayoutOptions{TVertex}?, CancellationToken)"/>
/// is the common path and needs no MSAGL types. For full control, <c>ToGeometryGraph</c> builds the MSAGL
/// <see cref="GeometryGraph"/>, the caller runs any MSAGL algorithm on it, and
/// <see cref="ReadLayout{TVertex, TEdge}(GeometryGraph, bool, Func{TVertex, string}?, IEqualityComparer{TVertex}?)"/>
/// reads the result.
/// </para>
/// <para>
/// The same graph and options give the same layout every time in a process. MSAGL computes in floating point, so
/// coordinates on another runtime or processor can differ in the last digits.
/// </para>
/// </remarks>
public static class MsaglLayout
{
    /// <summary>
    /// Lays out a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">The algorithm, labels and sizes; <see langword="null"/> for a top-to-bottom layered layout.</param>
    /// <param name="cancellationToken">Stops the layout.</param>
    /// <returns>The placement of every vertex and the route of every edge.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A vertex size from <see cref="MsaglLayoutOptions{TVertex}.VertexSize"/> is not positive and finite.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static GraphLayout<TVertex, TEdge> ComputeLayout<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        MsaglLayoutOptions<TVertex>? options = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        options ??= new();
        var sizes = new List<LayoutSize>(graph.VertexCount);
        var geometry = Build(graph.Vertices, graph.Edges, graph.VertexComparer, options, sizes);
        Run(geometry, options, cancellationToken);
        return Read<TVertex, TEdge>(geometry, isDirected: true, options.GetLabel, graph.VertexComparer, sizes);
    }

    /// <summary>
    /// Lays out an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">The algorithm, labels and sizes; <see langword="null"/> for a top-to-bottom layered layout.</param>
    /// <param name="cancellationToken">Stops the layout.</param>
    /// <returns>The placement of every vertex and the route of every edge.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A vertex size from <see cref="MsaglLayoutOptions{TVertex}.VertexSize"/> is not positive and finite.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static GraphLayout<TVertex, TEdge> ComputeLayout<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        MsaglLayoutOptions<TVertex>? options = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        options ??= new();
        var sizes = new List<LayoutSize>(graph.VertexCount);
        var geometry = Build(graph.Vertices, graph.Edges, graph.VertexComparer, options, sizes);
        Run(geometry, options, cancellationToken);
        return Read<TVertex, TEdge>(geometry, isDirected: false, options.GetLabel, graph.VertexComparer, sizes);
    }

    /// <summary>
    /// Builds the MSAGL geometry graph of a directed graph, without laying it out. Every node has a rounded box of
    /// the vertex size and the vertex as its <see cref="GeometryObject.UserData"/>; every edge has the graph edge as
    /// its user data.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">The vertex labels and sizes; <see langword="null"/> for defaults.</param>
    /// <returns>A new geometry graph, ready for an MSAGL layout algorithm.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A vertex size from <see cref="MsaglLayoutOptions{TVertex}.VertexSize"/> is not positive and finite.</exception>
    public static GeometryGraph ToGeometryGraph<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        MsaglLayoutOptions<TVertex>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Build(graph.Vertices, graph.Edges, graph.VertexComparer, options ?? new(), sizes: null);
    }

    /// <summary>
    /// Builds the MSAGL geometry graph of an undirected graph, without laying it out. Every node has a rounded box of
    /// the vertex size and the vertex as its <see cref="GeometryObject.UserData"/>; every edge runs from the edge's
    /// <see cref="IEdge{TVertex}.Source"/> to its <see cref="IEdge{TVertex}.Target"/> and has the graph edge as its
    /// user data.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">The vertex labels and sizes; <see langword="null"/> for defaults.</param>
    /// <returns>A new geometry graph, ready for an MSAGL layout algorithm.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A vertex size from <see cref="MsaglLayoutOptions{TVertex}.VertexSize"/> is not positive and finite.</exception>
    public static GeometryGraph ToGeometryGraph<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        MsaglLayoutOptions<TVertex>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Build(graph.Vertices, graph.Edges, graph.VertexComparer, options ?? new(), sizes: null);
    }

    /// <summary>
    /// Reads a laid-out MSAGL geometry graph, such as one built by <c>ToGeometryGraph</c>, back into a
    /// <see cref="GraphLayout{TVertex, TEdge}"/>.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="geometryGraph">The geometry graph after an MSAGL layout has run on it.</param>
    /// <param name="isDirected">Whether edges are drawn with arrowheads.</param>
    /// <param name="vertexLabel">The text of a vertex; <see langword="null"/> for its culture-invariant string form.</param>
    /// <param name="vertexComparer">Compares vertices for <see cref="GraphLayout{TVertex, TEdge}.GetVertex(TVertex)"/>; <see langword="null"/> for the default comparer.</param>
    /// <returns>
    /// The layout, converted to coordinates with y growing down and the top-left corner at (0, 0). Vertex sizes are
    /// those of the node boundaries.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="geometryGraph"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A node does not carry a <typeparamref name="TVertex"/>, an edge does not carry a <typeparamref name="TEdge"/>, or an edge has no route.</exception>
    public static GraphLayout<TVertex, TEdge> ReadLayout<TVertex, TEdge>(
        GeometryGraph geometryGraph,
        bool isDirected,
        Func<TVertex, string>? vertexLabel = null,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(geometryGraph);
        var options = new MsaglLayoutOptions<TVertex> { VertexLabel = vertexLabel };
        return Read<TVertex, TEdge>(geometryGraph, isDirected, options.GetLabel, vertexComparer ?? EqualityComparer<TVertex>.Default, sizes: null);
    }

    private static GeometryGraph Build<TVertex, TEdge>(
        IEnumerable<TVertex> vertices,
        IEnumerable<TEdge> edges,
        IEqualityComparer<TVertex> vertexComparer,
        MsaglLayoutOptions<TVertex> options,
        List<LayoutSize>? sizes)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var geometry = new GeometryGraph();
        var nodes = new Dictionary<TVertex, MsaglNode>(vertexComparer);
        foreach (var vertex in vertices)
        {
            var size = options.GetSize(vertex, options.GetLabel(vertex));
            sizes?.Add(size);
            var corner = Math.Min(4, Math.Min(size.Width, size.Height) / 4);
            var node = new MsaglNode(CurveFactory.CreateRectangleWithRoundedCorners(size.Width, size.Height, corner, corner, new Point()), vertex);
            nodes.Add(vertex, node);
            geometry.Nodes.Add(node);
        }

        foreach (var edge in edges)
        {
            var source = nodes[edge.Source];
            var target = nodes[edge.Target];
            var msaglEdge = new MsaglEdge(source, target) { UserData = edge };
            if (ReferenceEquals(source, target))
            {
                source.AddSelfEdge(msaglEdge);
            }
            else
            {
                source.AddOutEdge(msaglEdge);
                target.AddInEdge(msaglEdge);
            }

            geometry.Edges.Add(msaglEdge);
        }

        return geometry;
    }

    private static void Run<TVertex>(GeometryGraph geometry, MsaglLayoutOptions<TVertex> options, CancellationToken cancellationToken)
        where TVertex : notnull
    {
        cancellationToken.ThrowIfCancellationRequested();
        var cancelToken = new CancelToken();
        using var registration = cancellationToken.Register(() => cancelToken.Canceled = true);
        try
        {
            LayoutHelpers.CalculateLayout(geometry, options.CreateLayoutSettings(), cancelToken);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested && IsCancellation(exception))
        {
            throw new OperationCanceledException(exception.Message, exception, cancellationToken);
        }
    }

    // MSAGL throws OperationCanceledException, wrapped in an AggregateException when it was computing in parallel.
    private static bool IsCancellation(Exception exception) => exception switch
    {
        OperationCanceledException => true,
        AggregateException aggregate => aggregate.Flatten().InnerExceptions.All(inner => inner is OperationCanceledException),
        _ => false,
    };

    private static GraphLayout<TVertex, TEdge> Read<TVertex, TEdge>(
        GeometryGraph geometryGraph,
        bool isDirected,
        Func<TVertex, string> label,
        IEqualityComparer<TVertex> vertexComparer,
        List<LayoutSize>? sizes)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        geometryGraph.UpdateBoundingBox();
        var bounds = geometryGraph.BoundingBox;
        var (left, top) = geometryGraph.Nodes.Count == 0 ? (0.0, 0.0) : (bounds.Left, bounds.Top);
        LayoutPoint Map(Point point) => new(point.X - left, top - point.Y);

        var vertices = new VertexLayout<TVertex>[geometryGraph.Nodes.Count];
        for (var i = 0; i < vertices.Length; i++)
        {
            var node = geometryGraph.Nodes[i];
            if (node.UserData is not TVertex vertex)
            {
                throw new ArgumentException($"Node {i} does not carry a vertex of type {typeof(TVertex).Name} as its user data.", nameof(geometryGraph));
            }

            // The requested size, when known: the size measured from the boundary curve can be off in the last digits.
            var vertexSize = sizes is null ? new LayoutSize(node.Width, node.Height) : sizes[i];
            vertices[i] = new VertexLayout<TVertex>(vertex, label(vertex), Map(node.Center), vertexSize);
        }

        var edges = new EdgeLayout<TVertex, TEdge>[geometryGraph.Edges.Count];
        var index = 0;
        foreach (var msaglEdge in geometryGraph.Edges)
        {
            if (msaglEdge.UserData is not TEdge edge)
            {
                throw new ArgumentException($"Edge {index} does not carry an edge of type {typeof(TEdge).Name} as its user data.", nameof(geometryGraph));
            }

            if (msaglEdge.Curve is null)
            {
                throw new ArgumentException($"Edge {index} has no route; run an MSAGL layout on the geometry graph first.", nameof(geometryGraph));
            }

            edges[index++] = new EdgeLayout<TVertex, TEdge>(edge, Array.AsReadOnly(RouteConverter.Convert(msaglEdge.Curve, Map)));
        }

        var size = geometryGraph.Nodes.Count == 0 ? default : new LayoutSize(bounds.Width, bounds.Height);
        return new GraphLayout<TVertex, TEdge>(isDirected, size, vertices, edges, vertexComparer);
    }
}
