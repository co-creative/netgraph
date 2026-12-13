using System.Collections;

namespace Net.Code.Graph.Algorithms.Traversal;

/// <summary>
/// Represents the result of a depth-first traversal: the vertices reached from the start vertex, in DFS pre-order.
/// </summary>
/// <remarks>The result is itself the list of visited vertices, so it can be enumerated, indexed and counted directly.</remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class DepthFirstTraversalResult<TVertex> : IReadOnlyList<TVertex>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DepthFirstTraversalResult{TVertex}"/> class.
    /// </summary>
    /// <param name="visitOrder">Traversal order.</param>
    public DepthFirstTraversalResult(IReadOnlyList<TVertex> visitOrder)
    {
        ArgumentNullException.ThrowIfNull(visitOrder);
        VisitOrder = ReadOnlyResults.List(visitOrder);
    }

    /// <summary>
    /// Gets the visited vertices in DFS pre-order.
    /// </summary>
    public IReadOnlyList<TVertex> VisitOrder { get; }

    /// <summary>Gets the number of visited vertices.</summary>
    public int Count => VisitOrder.Count;

    /// <summary>Gets the vertex visited at a position.</summary>
    /// <param name="index">Position in visit order.</param>
    public TVertex this[int index] => VisitOrder[index];

    /// <inheritdoc />
    public IEnumerator<TVertex> GetEnumerator() => VisitOrder.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
