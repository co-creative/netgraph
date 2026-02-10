namespace Net.Code.Graph.Algorithms.Traversal;

/// <summary>
/// Represents the result of a breadth-first traversal.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class BreadthFirstTraversalResult<TVertex>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BreadthFirstTraversalResult{TVertex}"/> class.
    /// </summary>
    /// <param name="visitOrder">Traversal order.</param>
    public BreadthFirstTraversalResult(IReadOnlyList<TVertex> visitOrder)
    {
        ArgumentNullException.ThrowIfNull(visitOrder);
        VisitOrder = visitOrder;
    }

    /// <summary>
    /// Gets the visited vertices in BFS order.
    /// </summary>
    public IReadOnlyList<TVertex> VisitOrder { get; }
}
