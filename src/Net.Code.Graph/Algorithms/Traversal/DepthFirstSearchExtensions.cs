using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.Traversal;

/// <summary>
/// Depth-first traversal algorithms for directed graphs.
/// </summary>
public static class DepthFirstSearchExtensions
{
    /// <summary>
    /// Traverses a graph from a start vertex in depth-first order.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to traverse.</param>
    /// <param name="startVertex">The start vertex.</param>
    /// <returns>The traversal result.</returns>
    public static DepthFirstTraversalResult<TVertex> DepthFirst<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex startVertex)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        DepthFirst(graph, startVertex, null);

    /// <summary>
    /// Traverses a graph from a start vertex in depth-first order.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to traverse.</param>
    /// <param name="startVertex">The start vertex.</param>
    /// <param name="options">Traversal options.</param>
    /// <returns>The traversal result.</returns>
    public static DepthFirstTraversalResult<TVertex> DepthFirst<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex startVertex,
        TraversalOptions<TVertex>? options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(startVertex);

        if (!graph.ContainsVertex(startVertex))
        {
            throw new ArgumentException("The start vertex must exist in the graph.", nameof(startVertex));
        }

        var comparer = options?.VertexComparer ?? EqualityComparer<TVertex>.Default;
        var visited = new HashSet<TVertex>(comparer);
        var stack = new Stack<TVertex>();
        var visitOrder = new List<TVertex>();

        stack.Push(startVertex);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (!visited.Add(current))
            {
                continue;
            }

            visitOrder.Add(current);

            // Reverse push so traversal follows the original edge insertion order.
            var outEdges = graph.OutEdges(current).ToArray();
            for (var i = outEdges.Length - 1; i >= 0; i--)
            {
                var target = outEdges[i].Target;
                if (!visited.Contains(target))
                {
                    stack.Push(target);
                }
            }
        }

        return new DepthFirstTraversalResult<TVertex>(visitOrder);
    }
}
