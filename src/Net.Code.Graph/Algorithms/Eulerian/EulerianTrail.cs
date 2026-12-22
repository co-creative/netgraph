namespace Net.Code.Graph.Algorithms.Eulerian;

/// <summary>
/// A walk that uses no edge twice, as part of an <see cref="EulerianTrailCoverResult{TVertex, TEdge}"/>.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class EulerianTrail<TVertex, TEdge>
{
    internal EulerianTrail(TVertex[] vertices, TEdge[] edges, bool isCircuit)
    {
        Vertices = ReadOnlyResults.List(vertices);
        Edges = ReadOnlyResults.List(edges);
        IsCircuit = isCircuit;
    }

    /// <summary>
    /// Gets the vertices in walking order, one more than <see cref="Edges"/>.
    /// </summary>
    public IReadOnlyList<TVertex> Vertices { get; }

    /// <summary>
    /// Gets the edges in walking order; at least one.
    /// </summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <summary>
    /// Gets a value indicating whether the trail ends where it starts.
    /// </summary>
    public bool IsCircuit { get; }
}
