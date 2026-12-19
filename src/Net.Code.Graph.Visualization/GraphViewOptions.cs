
namespace Net.Code.Graph.Visualization;

/// <summary>
/// Controls how <see cref="GraphView"/> and <see cref="GraphViewServer"/> label, weigh and draw a graph.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class GraphViewOptions<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    /// <summary>The default for <see cref="RouteVertexLimit"/>.</summary>
    public static int DefaultRouteVertexLimit { get; } = 400;

    /// <summary>
    /// The number of vertices plus edges from which <see cref="GraphViewRenderer.Automatic"/> draws with WebGL. The value
    /// comes from measurements: below it, the 2D canvas draws nearly as smoothly and the page starts faster; above it,
    /// the canvas slows down quickly.
    /// </summary>
    public static int WebGLThreshold { get; } = 2_500;

    /// <summary>Gets the page title. Defaults to "Graph".</summary>
    public string Title { get; init; } = "Graph";

    /// <summary>Gets the text shown for a vertex. Defaults to the vertex's culture-invariant string form.</summary>
    public Func<TVertex, string>? VertexLabel { get; init; }

    /// <summary>
    /// Gets the weight of an edge, used for routes and the spanning tree. When <see langword="null"/>, every edge
    /// counts as one step.
    /// </summary>
    public Func<TEdge, double>? EdgeWeight { get; init; }

    /// <summary>
    /// Gets the largest vertex count for which a static page precomputes routes. The page stores a shortest-path tree
    /// for every vertex, which takes O(V²) space; above this limit, pings and routes are turned off and every other
    /// view still works. <see cref="GraphViewServer"/> computes routes on demand and ignores this limit. Defaults to
    /// <see cref="DefaultRouteVertexLimit"/>.
    /// </summary>
    public int RouteVertexLimit { get; init; } = DefaultRouteVertexLimit;

    /// <summary>Gets how the page draws the graph. Defaults to <see cref="GraphViewRenderer.Automatic"/>.</summary>
    public GraphViewRenderer Renderer { get; init; }

    /// <summary>
    /// Gets results to draw over the graph, each a view of its own; the page opens on the first one. Names must be
    /// unique, and every vertex and edge must be in the graph. Empty by default.
    /// </summary>
    public IReadOnlyList<GraphOverlay<TVertex, TEdge>> Overlays { get; init; } = [];
}
