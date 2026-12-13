namespace Net.Code.Graph.Core;

/// <summary>The Kernighan–Lin bisection heuristic on an undirected topology.</summary>
internal static class PartitionCore
{
    /// <summary>
    /// Splits the vertices into two halves (the first gets the extra vertex when the count is odd) with a small total
    /// weight of edges between them. Returns true for the vertices of the first half.
    /// </summary>
    public static bool[] KernighanLin<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, double[] weights, int? seed, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var order = Enumerable.Range(0, n).ToArray();
        if (seed is { } value)
        {
            new Random(value).Shuffle(order);
        }

        var inFirst = new bool[n];
        for (var i = 0; i < (n + 1) / 2; i++)
        {
            inFirst[order[i]] = true;
        }

        // The total weight between each pair of distinct adjacent vertices, parallel edges added up.
        var between = new Dictionary<(int, int), double>();
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            var (u, v) = (topology.Sources[e], topology.Targets[e]);
            if (u != v)
            {
                var key = u < v ? (u, v) : (v, u);
                between[key] = between.GetValueOrDefault(key) + weights[e];
            }
        }

        var neighbors = new List<(int Vertex, double Weight)>[n];
        for (var v = 0; v < n; v++)
        {
            neighbors[v] = [];
        }

        foreach (var ((u, v), w) in between)
        {
            neighbors[u].Add((v, w));
            neighbors[v].Add((u, w));
        }

        var gain = new double[n];
        var locked = new bool[n];
        var firstFree = new List<int>(n);
        var secondFree = new List<int>(n);
        Comparison<int> byGain = (x, y) => gain[x] != gain[y] ? gain[y].CompareTo(gain[x]) : x.CompareTo(y);
        var swaps = new List<(int First, int Second, double Gain)>();
        var steps = n / 2;
        var cut = Cut(between, inFirst);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // D(v): weight to the other half minus weight to its own half.
            for (var v = 0; v < n; v++)
            {
                gain[v] = 0d;
                foreach (var (w, weight) in neighbors[v])
                {
                    gain[v] += inFirst[w] == inFirst[v] ? -weight : weight;
                }
            }

            Array.Clear(locked);
            swaps.Clear();
            for (var step = 0; step < steps; step++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                // Free vertices of each half by gain, highest first (ties by id). Since a swap gains
                // D(a) + D(b) - 2·c(a, b) and c is never negative, the scan stops once D(a) + D(b) cannot beat the best.
                firstFree.Clear();
                secondFree.Clear();
                for (var v = 0; v < n; v++)
                {
                    if (!locked[v])
                    {
                        (inFirst[v] ? firstFree : secondFree).Add(v);
                    }
                }

                firstFree.Sort(byGain);
                secondFree.Sort(byGain);
                int bestA = -1, bestB = -1;
                var best = double.NegativeInfinity;
                foreach (var a in firstFree)
                {
                    if (bestA >= 0 && gain[a] + gain[secondFree[0]] <= best)
                    {
                        break;
                    }

                    foreach (var b in secondFree)
                    {
                        if (bestA >= 0 && gain[a] + gain[b] <= best)
                        {
                            break;
                        }

                        var g = gain[a] + gain[b] - (2d * between.GetValueOrDefault(a < b ? (a, b) : (b, a)));
                        if (g > best)
                        {
                            (best, bestA, bestB) = (g, a, b);
                        }
                    }
                }

                locked[bestA] = true;
                locked[bestB] = true;
                swaps.Add((bestA, bestB, best));

                // As if a and b had swapped sides: update the gains of the vertices still free.
                foreach (var (x, w) in neighbors[bestA])
                {
                    gain[x] += inFirst[x] ? 2d * w : -2d * w;
                }

                foreach (var (x, w) in neighbors[bestB])
                {
                    gain[x] += inFirst[x] ? -2d * w : 2d * w;
                }
            }

            // Keep the prefix of swaps with the largest total gain, if it is positive.
            int bestPrefix = 0;
            double total = 0d, bestTotal = 0d;
            for (var k = 0; k < swaps.Count; k++)
            {
                total += swaps[k].Gain;
                if (total > bestTotal)
                {
                    (bestTotal, bestPrefix) = (total, k + 1);
                }
            }

            if (bestPrefix == 0)
            {
                return inFirst;
            }

            // Apply the swaps, and keep them only if the cut really drops, so that rounding cannot make passes cycle.
            for (var k = 0; k < bestPrefix; k++)
            {
                inFirst[swaps[k].First] = false;
                inFirst[swaps[k].Second] = true;
            }

            var newCut = Cut(between, inFirst);
            if (!(newCut < cut))
            {
                for (var k = 0; k < bestPrefix; k++)
                {
                    inFirst[swaps[k].First] = true;
                    inFirst[swaps[k].Second] = false;
                }

                return inFirst;
            }

            cut = newCut;
        }
    }

    private static double Cut(Dictionary<(int, int), double> between, bool[] inFirst)
    {
        var cut = 0d;
        foreach (var ((u, v), w) in between)
        {
            if (inFirst[u] != inFirst[v])
            {
                cut += w;
            }
        }

        return cut;
    }
}
