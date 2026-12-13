namespace Net.Code.Graph.Core;

/// <summary>Bron–Kerbosch clique enumeration and the vertex cover approximation, on an undirected topology.</summary>
internal static class CliqueCore
{
    /// <summary>
    /// The neighbors of every vertex in ascending id order, without the vertex itself and without repeats.
    /// </summary>
    public static int[][] SimpleNeighbors<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var result = new int[n][];
        var mark = new int[n];
        Array.Fill(mark, -1);
        var buffer = new List<int>();
        for (var v = 0; v < n; v++)
        {
            buffer.Clear();
            for (var slot = topology.Offsets[v]; slot < topology.Offsets[v + 1]; slot++)
            {
                var w = topology.Neighbors[slot];
                if (w != v && mark[w] != v)
                {
                    mark[w] = v;
                    buffer.Add(w);
                }
            }

            buffer.Sort();
            result[v] = [.. buffer];
        }

        return result;
    }

    /// <summary>
    /// Enumerates the maximal cliques with Bron–Kerbosch and Tomita's pivot, iteratively, each clique in ascending
    /// id order. With <paramref name="atLeast"/>, a branch is skipped when it cannot give a clique larger than the
    /// number it returns, so only cliques larger than that number are guaranteed to appear.
    /// </summary>
    public static IEnumerable<int[]> MaximalCliques(int[][] neighbors, Func<int>? atLeast, CancellationToken cancellationToken)
    {
        var n = neighbors.Length;
        if (n == 0)
        {
            yield break;
        }

        var clique = new List<int>();
        var frames = new Stack<Frame>();
        frames.Push(NewFrame(neighbors, [.. Enumerable.Range(0, n)], []));
        while (frames.Count > 0)
        {
            var frame = frames.Peek();
            if (frame.Next == frame.Candidates.Length)
            {
                frames.Pop();
                if (clique.Count > 0)
                {
                    clique.RemoveAt(clique.Count - 1);
                }

                continue;
            }

            cancellationToken.ThrowIfCancellationRequested();
            var v = frame.Candidates[frame.Next++];
            var p = Intersect(frame.P, neighbors[v]);
            var x = Intersect(frame.X, neighbors[v]);
            frame.P.RemoveAt(frame.P.BinarySearch(v));
            frame.X.Insert(~frame.X.BinarySearch(v), v);
            clique.Add(v);
            if (p.Count == 0)
            {
                if (x.Count == 0 && (atLeast is null || clique.Count > atLeast()))
                {
                    yield return [.. clique.Order()];
                }

                clique.RemoveAt(clique.Count - 1);
            }
            else if (atLeast is not null && clique.Count + p.Count <= atLeast())
            {
                clique.RemoveAt(clique.Count - 1);
            }
            else
            {
                frames.Push(NewFrame(neighbors, p, x));
            }
        }
    }

    /// <summary>
    /// A vertex cover at most twice the smallest: both ends of every edge of a greedy maximal matching, edges in
    /// insertion order, and every vertex with a self-loop. Returns a flag per vertex.
    /// </summary>
    public static bool[] ApproximateVertexCover<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var inCover = new bool[topology.VertexCount];
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            var (u, v) = (topology.Sources[e], topology.Targets[e]);
            if (!inCover[u] && !inCover[v])
            {
                inCover[u] = true;
                inCover[v] = true;
            }
        }

        return inCover;
    }

    private static Frame NewFrame(int[][] neighbors, List<int> p, List<int> x)
    {
        // Tomita's pivot: the vertex of P ∪ X with the most neighbors in P; ties go to the lowest id.
        int pivot = -1, best = -1;
        foreach (var candidate in p.Concat(x))
        {
            var count = CountCommon(p, neighbors[candidate]);
            if (count > best || (count == best && candidate < pivot))
            {
                (pivot, best) = (candidate, count);
            }
        }

        var excluded = neighbors[pivot];
        var candidates = new List<int>(p.Count - best);
        int i = 0;
        foreach (var v in p)
        {
            while (i < excluded.Length && excluded[i] < v)
            {
                i++;
            }

            if (i == excluded.Length || excluded[i] != v)
            {
                candidates.Add(v);
            }
        }

        return new Frame(p, x, [.. candidates]);
    }

    private static List<int> Intersect(List<int> set, int[] sorted)
    {
        var result = new List<int>(Math.Min(set.Count, sorted.Length));
        int i = 0, j = 0;
        while (i < set.Count && j < sorted.Length)
        {
            if (set[i] < sorted[j])
            {
                i++;
            }
            else if (set[i] > sorted[j])
            {
                j++;
            }
            else
            {
                result.Add(set[i]);
                i++;
                j++;
            }
        }

        return result;
    }

    private static int CountCommon(List<int> set, int[] sorted)
    {
        int i = 0, j = 0, count = 0;
        while (i < set.Count && j < sorted.Length)
        {
            if (set[i] < sorted[j])
            {
                i++;
            }
            else if (set[i] > sorted[j])
            {
                j++;
            }
            else
            {
                count++;
                i++;
                j++;
            }
        }

        return count;
    }

    private sealed class Frame(List<int> p, List<int> x, int[] candidates)
    {
        public List<int> P { get; } = p;

        public List<int> X { get; } = x;

        public int[] Candidates { get; } = candidates;

        public int Next { get; set; }
    }
}
