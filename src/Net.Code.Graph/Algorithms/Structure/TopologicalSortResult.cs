namespace Net.Code.Graph.Algorithms.Structure;

/// <summary>
/// Represents the result of a topological sort.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class TopologicalSortResult<TVertex>
    where TVertex : notnull
{
    internal TopologicalSortResult(
        IReadOnlyList<TVertex> order,
        IReadOnlyCollection<TVertex> cycleVertices,
        IReadOnlyList<TVertex> cycle)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(cycleVertices);
        ArgumentNullException.ThrowIfNull(cycle);

        Order = ReadOnlyResults.List(order);
        CycleVertices = ReadOnlyResults.Collection(cycleVertices);
        Cycle = ReadOnlyResults.List(cycle);
    }

    /// <summary>
    /// Gets a value indicating whether a cycle was detected.
    /// </summary>
    public bool HasCycle => CycleVertices.Count > 0;

    /// <summary>
    /// Gets the topological order for all sorted vertices.
    /// </summary>
    public IReadOnlyList<TVertex> Order { get; }

    /// <summary>
    /// Gets vertices that still had incoming dependencies after sorting.
    /// </summary>
    /// <remarks>
    /// These vertices are not a cycle: they include vertices behind a cycle. Use <see cref="Cycle"/> for the vertices
    /// of one directed cycle, in order.
    /// </remarks>
    public IReadOnlyCollection<TVertex> CycleVertices { get; }

    /// <summary>
    /// Gets the vertices of one directed cycle, in order: each vertex has an edge to the next, and the last one has an
    /// edge to the first. Empty when <see cref="HasCycle"/> is <see langword="false"/>; a self-loop gives one vertex.
    /// </summary>
    /// <remarks>This is the witness that no topological order exists.</remarks>
    public IReadOnlyList<TVertex> Cycle { get; }
}
