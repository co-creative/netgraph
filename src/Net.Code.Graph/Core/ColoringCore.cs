namespace Net.Code.Graph.Core;

/// <summary>Vertex coloring on an undirected <see cref="Topology{TVertex, TEdge}"/>.</summary>
internal static class ColoringCore
{
    /// <summary>
    /// Colors vertices in id order, each with the smallest color no earlier neighbor has, in O(V + E).
    /// </summary>
    /// <returns>The color of every vertex and the number of colors used.</returns>
    /// <exception cref="InvalidOperationException">The graph has a self-loop.</exception>
    public static (int[] Colors, int ColorCount) Greedy<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            if (topology.Sources[e] == topology.Targets[e])
            {
                throw new InvalidOperationException("Greedy coloring is undefined for graphs containing self-loops.");
            }
        }

        var n = topology.VertexCount;
        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var colors = new int[n];

        // usedBy[c] == v + 1 marks color c as taken by a neighbor of v; a vertex never needs more than n colors.
        var usedBy = new int[n + 1];
        var colorCount = 0;
        for (var v = 0; v < n; v++)
        {
            for (var slot = offsets[v]; slot < offsets[v + 1]; slot++)
            {
                var neighbor = neighbors[slot];
                if (neighbor < v)
                {
                    usedBy[colors[neighbor]] = v + 1;
                }
            }

            var color = 0;
            while (usedBy[color] == v + 1)
            {
                color++;
            }

            colors[v] = color;
            colorCount = Math.Max(colorCount, color + 1);
        }

        return (colors, colorCount);
    }
}
