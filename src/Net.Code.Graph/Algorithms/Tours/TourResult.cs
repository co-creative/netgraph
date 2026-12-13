namespace Net.Code.Graph.Algorithms.Tours;

/// <summary>
/// A closed tour that visits every vertex of a graph and returns to its start.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class TourResult<TVertex, TEdge>
{
    internal TourResult(TVertex[] order, TVertex[] vertices, TEdge[] edges, double cost)
    {
        Order = ReadOnlyResults.List(order);
        Vertices = ReadOnlyResults.List(vertices);
        Edges = ReadOnlyResults.List(edges);
        Cost = cost;
    }

    /// <summary>
    /// Gets the order in which the tour visits the vertices: every vertex once, starting with the start vertex. The
    /// tour returns from the last vertex to the first.
    /// </summary>
    public IReadOnlyList<TVertex> Order { get; }

    /// <summary>
    /// Gets the whole closed walk, from the start vertex back to it. Where two consecutive vertices of
    /// <see cref="Order"/> are not adjacent, the walk follows a shortest path between them, so it can pass through a
    /// vertex more than once.
    /// </summary>
    public IReadOnlyList<TVertex> Vertices { get; }

    /// <summary>
    /// Gets the edges of the closed walk: edge <c>i</c> joins vertex <c>i</c> and vertex <c>i + 1</c> of
    /// <see cref="Vertices"/>.
    /// </summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <summary>
    /// Gets the total weight of <see cref="Edges"/>.
    /// </summary>
    public double Cost { get; }
}
