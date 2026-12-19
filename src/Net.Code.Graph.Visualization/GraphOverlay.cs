using System.Collections.ObjectModel;
using System.Globalization;
using System.Numerics;
using Net.Code.Graph.Algorithms.Flow;
using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Algorithms.SpanningTrees;
using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.Visualization;

/// <summary>
/// A result drawn over the graph: the vertices and edges it marks, optional groups and vertex labels, and an optional
/// verdict. The page lists each overlay as a view of its own and opens on the first one.
/// </summary>
/// <remarks>
/// <para>
/// Edges are matched with the viewed graph's edges by reference for classes, so parallel edges stay apart, and by
/// equality for structs, so every equal edge is marked. A <see cref="GraphOverlayKind.Path"/> or
/// <see cref="GraphOverlayKind.Cycle"/> given as vertices only marks every edge that joins consecutive vertices (and,
/// for a cycle, the last vertex to the first). The endpoints of marked edges are marked too.
/// </para>
/// <para>
/// <see cref="GraphView"/> and <see cref="GraphViewServer"/> check an overlay when they build the page: a name used
/// twice, or a vertex or edge that the graph doesn't contain, is an <see cref="ArgumentException"/>.
/// </para>
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class GraphOverlay<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyList<IReadOnlyList<TVertex>> _groups = [];
    private readonly IReadOnlyDictionary<TVertex, string> _vertexLabels = ReadOnlyDictionary<TVertex, string>.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="GraphOverlay{TVertex, TEdge}"/> class.
    /// </summary>
    /// <param name="name">The name shown in the view picker and used in the page's deep link, <c>#view=overlay:&lt;name&gt;</c>.</param>
    /// <param name="kind">What the overlay shows.</param>
    /// <param name="vertices">The vertices to mark, in order for a path or a cycle.</param>
    /// <param name="edges">The edges to mark, in order for a path or a cycle.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or white space.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not a defined value.</exception>
    public GraphOverlay(string name, GraphOverlayKind kind, IEnumerable<TVertex> vertices, IEnumerable<TEdge> edges)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(vertices);
        ArgumentNullException.ThrowIfNull(edges);
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown overlay kind.");
        }

        Name = name;
        Kind = kind;
        Vertices = vertices.ToArray().AsReadOnly();
        Edges = edges.ToArray().AsReadOnly();
    }

    /// <summary>Gets the name shown in the view picker and used in the deep link <c>#view=overlay:&lt;name&gt;</c>.</summary>
    public string Name { get; }

    /// <summary>Gets what the overlay shows.</summary>
    public GraphOverlayKind Kind { get; }

    /// <summary>Gets the vertices the overlay marks.</summary>
    public IReadOnlyList<TVertex> Vertices { get; }

    /// <summary>Gets the edges the overlay marks.</summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <summary>Gets groups of vertices, each drawn in its own color, such as the sides of a cut. Empty by default.</summary>
    public IReadOnlyList<IReadOnlyList<TVertex>> Groups
    {
        get => _groups;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            _groups = value.Select(group => (IReadOnlyList<TVertex>)group.ToArray().AsReadOnly()).ToArray().AsReadOnly();
        }
    }

    /// <summary>Gets text shown next to vertices, such as the distance from a source. Empty by default.</summary>
    public IReadOnlyDictionary<TVertex, string> VertexLabels
    {
        get => _vertexLabels;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            _vertexLabels = value.ToDictionary().AsReadOnly();
        }
    }

    /// <summary>Gets the verdict on the result, shown as a badge or as highlighted violations; <see langword="null"/> for none.</summary>
    public GraphOverlayVerification<TVertex, TEdge>? Verification { get; init; }
}

/// <summary>
/// Creates <see cref="GraphOverlay{TVertex, TEdge}"/>s from the library's results.
/// </summary>
public static class GraphOverlay
{
    /// <summary>
    /// Creates a <see cref="GraphOverlayKind.Path"/> overlay of a path. With <paramref name="edgeCost"/>, every vertex
    /// is labelled with the cost of the path up to it; without, the source is labelled 0 and the target with the
    /// path's cost.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="name">The overlay's name.</param>
    /// <param name="path">The path.</param>
    /// <param name="edgeCost">The cost of an edge, as the path was computed with; <see langword="null"/> to label only the ends.</param>
    /// <returns>The overlay.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or white space.</exception>
    public static GraphOverlay<TVertex, TEdge> FromPath<TVertex, TEdge, TCost>(
        string name,
        GraphPath<TVertex, TEdge, TCost> path,
        Func<TEdge, TCost>? edgeCost = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(path);

        var labels = new Dictionary<TVertex, string>();
        if (edgeCost is null)
        {
            labels[path.Source] = Format(TCost.Zero);
            labels[path.Target] = Format(path.Cost);
        }
        else
        {
            var cost = TCost.Zero;
            labels[path.Source] = Format(cost);
            for (var i = 0; i < path.Edges.Count; i++)
            {
                cost += edgeCost(path.Edges[i]);
                labels[path.Vertices[i + 1]] = Format(cost);
            }
        }

        return new(name, GraphOverlayKind.Path, path.Vertices, path.Edges) { VertexLabels = labels };
    }

    /// <summary>
    /// Creates a <see cref="GraphOverlayKind.Cycle"/> overlay from the vertices of a cycle, in order. The page marks the
    /// edges that join consecutive vertices, and the last vertex to the first.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="name">The overlay's name.</param>
    /// <param name="vertices">The vertices of the cycle, in order, such as <c>TopologicalSortResult.Cycle</c>.</param>
    /// <returns>The overlay.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="vertices"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or white space.</exception>
    public static GraphOverlay<TVertex, TEdge> FromCycle<TVertex, TEdge>(string name, IEnumerable<TVertex> vertices)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        new(name, GraphOverlayKind.Cycle, vertices, []);

    /// <summary>Creates a <see cref="GraphOverlayKind.Cycle"/> overlay from the edges of a cycle, in order.</summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="name">The overlay's name.</param>
    /// <param name="edges">The edges of the cycle, in order, such as <c>BellmanFordResult.NegativeCycle</c>.</param>
    /// <returns>The overlay, with the source of each edge as its vertices.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="edges"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or white space.</exception>
    public static GraphOverlay<TVertex, TEdge> FromCycle<TVertex, TEdge>(string name, IEnumerable<TEdge> edges)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(edges);
        var list = edges.ToArray();
        return new(name, GraphOverlayKind.Cycle, list.Select(edge => edge.Source), list);
    }

    /// <summary>
    /// Creates a <see cref="GraphOverlayKind.Cut"/> overlay of a maximum flow's minimum cut: the cut edges, with the
    /// source side and the sink side as two groups.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="name">The overlay's name.</param>
    /// <param name="result">The maximum flow.</param>
    /// <returns>The overlay.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or white space.</exception>
    public static GraphOverlay<TVertex, TEdge> FromMaxFlow<TVertex, TEdge>(string name, MaxFlowResult<TVertex, TEdge> result)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(result);
        return new(name, GraphOverlayKind.Cut, [], result.MinCutEdges)
        {
            Groups = [[.. result.SourcePartition], [.. result.SinkPartition]],
        };
    }

    /// <summary>
    /// Creates a <see cref="GraphOverlayKind.Partition"/> overlay of groups of vertices, such as components, the two
    /// sides of a bipartite graph or communities.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="name">The overlay's name.</param>
    /// <param name="groups">The groups, each drawn in its own color.</param>
    /// <returns>The overlay, marking every vertex of every group.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="groups"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or white space.</exception>
    public static GraphOverlay<TVertex, TEdge> FromPartition<TVertex, TEdge>(string name, IEnumerable<IEnumerable<TVertex>> groups)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(groups);
        IReadOnlyList<TVertex>[] lists = [.. groups.Select(group => (IReadOnlyList<TVertex>)[.. group])];
        return new(name, GraphOverlayKind.Partition, lists.SelectMany(group => group), []) { Groups = lists };
    }

    /// <summary>Creates a <see cref="GraphOverlayKind.Highlight"/> overlay of a minimum spanning forest's edges.</summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The weight type.</typeparam>
    /// <param name="name">The overlay's name.</param>
    /// <param name="forest">The forest.</param>
    /// <returns>The overlay.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="forest"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or white space.</exception>
    public static GraphOverlay<TVertex, TEdge> FromSpanningForest<TVertex, TEdge, TCost>(
        string name,
        MinimumSpanningForestResult<TVertex, TEdge, TCost> forest)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(forest);
        return new(name, GraphOverlayKind.Highlight, [], forest.Edges);
    }

    /// <summary>
    /// Creates a <see cref="GraphOverlayKind.Highlight"/> overlay of a checker's verdict: it marks every vertex and
    /// edge named in a violation, and carries the verdict, so the page shows a badge or the violations.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="name">The overlay's name.</param>
    /// <param name="result">The checker's result.</param>
    /// <returns>The overlay.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or white space.</exception>
    public static GraphOverlay<TVertex, TEdge> FromVerification<TVertex, TEdge>(string name, VerificationResult<TVertex, TEdge> result)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(result);
        return new(
            name,
            GraphOverlayKind.Highlight,
            result.Violations.SelectMany(violation => violation.Vertices).Distinct(),
            result.Violations.SelectMany(violation => violation.Edges).Distinct())
        {
            Verification = GraphOverlayVerification<TVertex, TEdge>.From(result),
        };
    }

    private static string Format<TCost>(TCost cost)
        where TCost : struct, INumber<TCost> =>
        cost.ToString(null, CultureInfo.InvariantCulture);
}
