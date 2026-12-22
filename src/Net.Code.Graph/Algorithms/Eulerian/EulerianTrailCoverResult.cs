namespace Net.Code.Graph.Algorithms.Eulerian;

/// <summary>
/// The fewest trails that together use every edge of a graph exactly once.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class EulerianTrailCoverResult<TVertex, TEdge>
{
    internal EulerianTrailCoverResult(EulerianTrail<TVertex, TEdge>[] trails)
    {
        Trails = ReadOnlyResults.List(trails);
    }

    /// <summary>
    /// Gets the trails, component by component in vertex insertion order; empty for a graph without edges.
    /// </summary>
    public IReadOnlyList<EulerianTrail<TVertex, TEdge>> Trails { get; }

    /// <summary>
    /// Gets the number of trails. No cover has fewer.
    /// </summary>
    public int TrailCount => Trails.Count;
}
