namespace Net.Code.Graph.Algorithms.Traversal;

/// <summary>
/// Represents the result of a depth-first traversal.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class DepthFirstTraversalResult<TVertex>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DepthFirstTraversalResult{TVertex}"/> class.
    /// </summary>
    /// <param name="visitOrder">Traversal order.</param>
    public DepthFirstTraversalResult(IReadOnlyList<TVertex> visitOrder)
    {
        ArgumentNullException.ThrowIfNull(visitOrder);
        VisitOrder = visitOrder;
    }

    /// <summary>
    /// Gets the visited vertices in DFS pre-order.
    /// </summary>
    public IReadOnlyList<TVertex> VisitOrder { get; }
}
