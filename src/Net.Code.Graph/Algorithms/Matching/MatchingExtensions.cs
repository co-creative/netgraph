using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.Matching;

/// <summary>
/// Matching algorithms for undirected graphs.
/// </summary>
public static class MatchingExtensions
{
    /// <summary>
    /// Computes a greedy maximal matching.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Matching result.</returns>
    public static MatchingResult<TVertex, TEdge> GreedyMaximalMatching<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var matchedSet = new HashSet<TVertex>(comparer);
        var matchedVertices = new List<TVertex>();
        var edges = new List<TEdge>();

        foreach (var edge in graph.Edges)
        {
            if (comparer.Equals(edge.Source, edge.Target))
            {
                continue;
            }

            if (matchedSet.Contains(edge.Source) || matchedSet.Contains(edge.Target))
            {
                continue;
            }

            edges.Add(edge);
            AddMatchedVertex(edge.Source);
            AddMatchedVertex(edge.Target);
        }

        return new MatchingResult<TVertex, TEdge>(edges, matchedVertices);

        void AddMatchedVertex(TVertex vertex)
        {
            if (matchedSet.Add(vertex))
            {
                matchedVertices.Add(vertex);
            }
        }
    }
}
