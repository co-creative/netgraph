namespace Net.Code.Graph.Core;

/// <summary>Drawing an edge in proportion to its weight, for random walks and random spanning trees.</summary>
internal static class RandomWalkCore
{
    /// <summary>The weight of every edge by edge id, checked to be finite and non-negative.</summary>
    public static double[] EdgeWeights<TVertex, TEdge>(Topology<TVertex, TEdge> topology, Func<TEdge, double> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var weights = new double[topology.EdgeCount];
        for (var e = 0; e < weights.Length; e++)
        {
            var w = weight(topology.Edges[e]);
            if (!double.IsFinite(w) || w < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(weight), w, "Every weight must be finite and non-negative.");
            }

            weights[e] = w;
        }

        return weights;
    }

    /// <summary>
    /// The first slot in <c>[from, to)</c> whose running total exceeds <paramref name="draw"/>, so that a slot of weight
    /// 0 is never chosen; the last slot of positive weight when rounding put the draw at the total.
    /// </summary>
    public static int Choose(double[] cumulative, int from, int to, double draw)
    {
        int low = from, high = to;
        while (low < high)
        {
            var middle = low + ((high - low) >> 1);
            if (cumulative[middle] > draw)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        if (low == to)
        {
            low = to - 1;
            while (low > from && cumulative[low] == cumulative[low - 1])
            {
                low--;
            }
        }

        return low;
    }

    /// <summary>Running totals of the weights over the adjacency slots of each vertex, starting from 0 at every vertex.</summary>
    public static double[] CumulativeWeights<TVertex, TEdge>(Topology<TVertex, TEdge> topology, Func<TEdge, double> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var weights = EdgeWeights(topology, weight);
        var cumulative = new double[topology.EdgeIds.Length];
        for (var v = 0; v < topology.VertexCount; v++)
        {
            var sum = 0d;
            for (var slot = topology.Offsets[v]; slot < topology.Offsets[v + 1]; slot++)
            {
                sum += weights[topology.EdgeIds[slot]];
                cumulative[slot] = sum;
            }
        }

        return cumulative;
    }
}
