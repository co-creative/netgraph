using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.Coloring;

/// <summary>
/// Coloring algorithms for undirected graphs.
/// </summary>
public static class ColoringExtensions
{
    /// <summary>
    /// Computes a deterministic greedy vertex coloring.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Coloring result.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the graph contains a self-loop.
    /// </exception>
    public static GraphColoringResult<TVertex> GreedyColoring<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var orderedVertices = GetOrderedVertices(graph, comparer);
        var colors = new Dictionary<TVertex, int>(orderedVertices.Count, comparer);
        var usedColors = new HashSet<int>();

        foreach (var vertex in orderedVertices)
        {
            usedColors.Clear();
            foreach (var edge in graph.AdjacentEdges(vertex))
            {
                if (comparer.Equals(edge.Source, edge.Target))
                {
                    throw new InvalidOperationException(
                        "Greedy coloring is undefined for graphs containing self-loops.");
                }

                var neighbor = comparer.Equals(edge.Source, vertex)
                    ? edge.Target
                    : edge.Source;
                if (colors.TryGetValue(neighbor, out var neighborColor))
                {
                    usedColors.Add(neighborColor);
                }
            }

            var color = 0;
            while (usedColors.Contains(color))
            {
                color++;
            }

            colors[vertex] = color;
        }

        var colorCount = colors.Count == 0 ? 0 : colors.Values.Max() + 1;
        return new GraphColoringResult<TVertex>(
            new Dictionary<TVertex, int>(colors, comparer),
            colorCount);
    }

    private static List<TVertex> GetOrderedVertices<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = new List<TVertex>();
        var seen = new HashSet<TVertex>(comparer);

        foreach (var vertex in graph.Vertices)
        {
            if (seen.Add(vertex))
            {
                vertices.Add(vertex);
            }
        }

        foreach (var edge in graph.Edges)
        {
            if (seen.Add(edge.Source))
            {
                vertices.Add(edge.Source);
            }

            if (seen.Add(edge.Target))
            {
                vertices.Add(edge.Target);
            }
        }

        return vertices;
    }
}
