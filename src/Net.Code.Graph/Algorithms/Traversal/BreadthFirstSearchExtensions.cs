using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.Traversal;

/// <summary>
/// Breadth-first traversal algorithms for directed graphs.
/// </summary>
public static class BreadthFirstSearchExtensions
{
    /// <summary>
    /// Traverses a graph from a start vertex in breadth-first order.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to traverse.</param>
    /// <param name="startVertex">The start vertex.</param>
    /// <returns>The traversal result.</returns>
    public static BreadthFirstTraversalResult<TVertex> BreadthFirst<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex startVertex)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        BreadthFirst(graph, startVertex, null);

    /// <summary>
    /// Traverses a graph from a start vertex in breadth-first order.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to traverse.</param>
    /// <param name="startVertex">The start vertex.</param>
    /// <param name="options">Traversal options.</param>
    /// <returns>The traversal result.</returns>
    public static BreadthFirstTraversalResult<TVertex> BreadthFirst<TVertex, TEdge>(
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
        var queue = new Queue<TVertex>();
        var visitOrder = new List<TVertex>();

        visited.Add(startVertex);
        queue.Enqueue(startVertex);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            visitOrder.Add(current);

            foreach (var edge in graph.OutEdges(current))
            {
                var target = edge.Target;
                if (visited.Add(target))
                {
                    queue.Enqueue(target);
                }
            }
        }

        return new BreadthFirstTraversalResult<TVertex>(visitOrder);
    }
}
