using System.Collections;

namespace Net.Code.Graph.Algorithms.Traversal;

/// <summary>
/// Represents the result of a breadth-first traversal: the vertices reached from the start vertex, in BFS order.
/// </summary>
/// <remarks>The result is itself the list of visited vertices, so it can be enumerated, indexed and counted directly.</remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class BreadthFirstTraversalResult<TVertex> : IReadOnlyList<TVertex>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BreadthFirstTraversalResult{TVertex}"/> class.
    /// </summary>
    /// <param name="visitOrder">Traversal order.</param>
    public BreadthFirstTraversalResult(IReadOnlyList<TVertex> visitOrder)
    {
        ArgumentNullException.ThrowIfNull(visitOrder);
        VisitOrder = ReadOnlyResults.List(visitOrder);
    }

    /// <summary>
    /// Gets the visited vertices in BFS order.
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
