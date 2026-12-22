namespace Net.Code.Graph.Algorithms.Exact;

/// <summary>
/// The answer to whether a graph has a Hamiltonian cycle, a cycle through every vertex exactly once.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class HamiltonianCycleResult<TVertex, TEdge>
{
    internal HamiltonianCycleResult(HamiltonianCycleStatus status, TVertex[] vertices, TEdge[] edges)
    {
        Status = status;
        Vertices = ReadOnlyResults.List(vertices);
        Edges = ReadOnlyResults.List(edges);
    }

    /// <summary>
    /// Gets whether a cycle was found, was proved not to exist, or is undecided because a limit stopped the search.
    /// </summary>
    public HamiltonianCycleStatus Status { get; }

    /// <summary>
    /// Gets the cycle, from the first vertex of the graph back to it, so that vertex is listed twice; empty unless
    /// <see cref="Status"/> is <see cref="HamiltonianCycleStatus.Found"/>.
    /// </summary>
    public IReadOnlyList<TVertex> Vertices { get; }

    /// <summary>
    /// Gets the edges of the cycle, one per vertex: edge <c>i</c> joins vertex <c>i</c> and vertex <c>i + 1</c> of
    /// <see cref="Vertices"/>.
    /// </summary>
    public IReadOnlyList<TEdge> Edges { get; }
}
