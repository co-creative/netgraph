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
        IReadOnlyCollection<TVertex> cycleVertices)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(cycleVertices);

        Order = ReadOnlyResults.List(order);
        CycleVertices = ReadOnlyResults.Collection(cycleVertices);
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
    public IReadOnlyCollection<TVertex> CycleVertices { get; }
}
