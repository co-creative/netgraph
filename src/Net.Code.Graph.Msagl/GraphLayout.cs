namespace Net.Code.Graph.Msagl;

/// <summary>
/// A computed layout: where every vertex sits and how every edge runs.
/// </summary>
/// <remarks>
/// Coordinates are in layout units (one unit is one pixel when drawn at scale 1), with x growing to the right and
/// y growing down, as in SVG and most drawing APIs. The layout fits the rectangle from (0, 0) to
/// (<see cref="Size"/>.Width, <see cref="Size"/>.Height).
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class GraphLayout<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly Dictionary<TVertex, int> _indexByVertex;

    internal GraphLayout(
        bool isDirected,
        LayoutSize size,
        VertexLayout<TVertex>[] vertices,
        EdgeLayout<TVertex, TEdge>[] edges,
        IEqualityComparer<TVertex> vertexComparer)
    {
        IsDirected = isDirected;
        Size = size;
        Vertices = Array.AsReadOnly(vertices);
        Edges = Array.AsReadOnly(edges);
        _indexByVertex = new Dictionary<TVertex, int>(vertices.Length, vertexComparer);
        for (var i = 0; i < vertices.Length; i++)
        {
            _indexByVertex.Add(vertices[i].Vertex, i);
        }
    }

    /// <summary>Gets a value indicating whether the graph is directed, which decides whether edges get arrowheads.</summary>
    public bool IsDirected { get; }

    /// <summary>Gets the size of the rectangle, starting at (0, 0), that holds every vertex box and edge route.</summary>
    public LayoutSize Size { get; }

    /// <summary>Gets the vertex placements, in the order of the graph's vertices.</summary>
    public IReadOnlyList<VertexLayout<TVertex>> Vertices { get; }

    /// <summary>Gets the edge routes, in the order of the graph's edges. Parallel edges have a route each.</summary>
    public IReadOnlyList<EdgeLayout<TVertex, TEdge>> Edges { get; }

    /// <summary>
    /// Gets the placement of a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>The vertex placement.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="vertex"/> is <see langword="null"/>.</exception>
    /// <exception cref="KeyNotFoundException">The vertex is not part of the layout.</exception>
    public VertexLayout<TVertex> GetVertex(TVertex vertex) =>
        TryGetVertex(vertex, out var layout) ? layout : throw new KeyNotFoundException($"Vertex '{vertex}' is not part of the layout.");

    /// <summary>
    /// Gets the placement of a vertex, if the vertex is part of the layout.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <param name="layout">The vertex placement, when found.</param>
    /// <returns><see langword="true"/> when the vertex is part of the layout; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="vertex"/> is <see langword="null"/>.</exception>
    public bool TryGetVertex(TVertex vertex, out VertexLayout<TVertex> layout)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        if (_indexByVertex.TryGetValue(vertex, out var index))
        {
            layout = Vertices[index];
            return true;
        }

        layout = default;
        return false;
    }

    /// <summary>
    /// Draws the layout as a standalone SVG document: rounded boxes with their labels, and the edge routes, with
    /// arrowheads when the graph is directed.
    /// </summary>
    /// <returns>The SVG document.</returns>
    public string ToSvg() => SvgLayoutWriter.Write(this);
}
