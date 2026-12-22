using Net.Code.Graph.Algorithms.Exact;

namespace Net.Code.Graph.Core;

/// <summary>Search for a cycle through every vertex exactly once, by extending a path from vertex 0.</summary>
internal static class HamiltonianCore
{
    /// <summary>
    /// Finds a Hamiltonian cycle: the vertex ids in cycle order from vertex 0, without repeating it, and the edge from
    /// each vertex to the next.
    /// </summary>
    public static (HamiltonianCycleStatus Status, int[] Vertices, int[] Edges) Find<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, SearchBudget budget)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        budget.TimeIsUp();
        var n = topology.VertexCount;
        if (n == 0)
        {
            return (HamiltonianCycleStatus.DoesNotExist, [], []);
        }

        if (n == 1)
        {
            return topology.EdgeCount == 0
                ? (HamiltonianCycleStatus.DoesNotExist, [], [])
                : (HamiltonianCycleStatus.Found, [0], [0]);
        }

        if (n == 2 && topology.IsUndirected)
        {
            // Two vertices need two edges between them; a cycle does not use an edge twice.
            var between = Enumerable.Range(0, topology.EdgeCount).Where(e => topology.Sources[e] != topology.Targets[e]).Take(2).ToArray();
            return between.Length < 2
                ? (HamiltonianCycleStatus.DoesNotExist, [], [])
                : (HamiltonianCycleStatus.Found, [0, 1], between);
        }

        if (topology.IsUndirected && IsRuledOut(topology))
        {
            return (HamiltonianCycleStatus.DoesNotExist, [], []);
        }

        var forward = CliqueCore.SimpleNeighbors(topology);
        var backward = topology.IsUndirected ? forward : Reverse(forward);
        var search = new PathSearch(forward, backward, topology.IsUndirected, budget);
        var status = search.Run();
        if (status != HamiltonianCycleStatus.Found)
        {
            return (status, [], []);
        }

        var edges = new int[n];
        for (var i = 0; i < n; i++)
        {
            edges[i] = FirstEdge(topology, search.Path[i], search.Path[(i + 1) % n]);
        }

        return (status, search.Path, edges);
    }

    /// <summary>
    /// Quick proofs that an undirected graph has no Hamiltonian cycle: a vertex whose removal splits the graph, or two
    /// sides of different size with every edge between them.
    /// </summary>
    private static bool IsRuledOut<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        if (StructureCore.ConnectedComponents(topology).Components.Count > 1
            || ConnectivityCore.Analyze(topology).IsArticulation.AsSpan().Contains(true))
        {
            return true;
        }

        var (side, oddCycle) = BipartitionCore.TwoColor(topology);
        return oddCycle is null && 2 * side.Sum() != side.Length;
    }

    private static int[][] Reverse(int[][] forward)
    {
        var backward = new List<int>[forward.Length];
        for (var v = 0; v < backward.Length; v++)
        {
            backward[v] = [];
        }

        for (var u = 0; u < forward.Length; u++)
        {
            foreach (var v in forward[u])
            {
                backward[v].Add(u);
            }
        }

        return [.. backward.Select(list => list.ToArray())];
    }

    private static int FirstEdge<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int from, int to)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        for (var slot = topology.Offsets[from]; slot < topology.Offsets[from + 1]; slot++)
        {
            if (topology.Neighbors[slot] == to)
            {
                return topology.EdgeIds[slot];
            }
        }

        throw new InvalidOperationException("The cycle uses an edge that is not in the graph.");
    }

    /// <summary>
    /// Depth-first search over paths from vertex 0. A step is one path; it is dropped as soon as the vertices not on it
    /// cannot all be visited on the way back to the start.
    /// </summary>
    private sealed class PathSearch(int[][] forward, int[][] backward, bool undirected, SearchBudget budget)
    {
        private readonly int _n = forward.Length;
        private readonly bool[] _onPath = new bool[forward.Length];
        private readonly int[] _queue = new int[forward.Length];
        private readonly int[] _mark = new int[forward.Length];
        private int _round;

        public int[] Path { get; } = new int[forward.Length];

        public HamiltonianCycleStatus Run()
        {
            var choices = new int[_n][];
            var next = new int[_n];
            _onPath[0] = true;
            var length = 1;
            while (true)
            {
                if (!budget.TryStep())
                {
                    return HamiltonianCycleStatus.Undecided;
                }

                var end = Path[length - 1];
                if (length == _n && Array.BinarySearch(forward[end], 0) >= 0)
                {
                    return HamiltonianCycleStatus.Found;
                }

                choices[length - 1] = length < _n && CanFinish(end, length) ? Choices(end) : [];
                next[length - 1] = 0;
                while (next[length - 1] == choices[length - 1].Length)
                {
                    length--;
                    if (length == 0)
                    {
                        return HamiltonianCycleStatus.DoesNotExist;
                    }

                    _onPath[Path[length]] = false;
                }

                var vertex = choices[length - 1][next[length - 1]++];
                Path[length++] = vertex;
                _onPath[vertex] = true;
            }
        }

        /// <summary>The free vertices after <paramref name="end"/>, those with the fewest free vertices after them first.</summary>
        private int[] Choices(int end) =>
            [.. forward[end].Where(v => !_onPath[v]).OrderBy(v => forward[v].Count(w => !_onPath[w]))];

        /// <summary>
        /// Necessary conditions, in O(V + E): every free vertex can be entered from a free vertex or the end of the path
        /// and left to a free vertex or the start, by two different edges, and the path can reach every free vertex and
        /// come back from it.
        /// </summary>
        private bool CanFinish(int end, int length)
        {
            for (var v = 0; v < _n; v++)
            {
                if (_onPath[v])
                {
                    continue;
                }

                if (undirected)
                {
                    if (forward[v].Count(w => !_onPath[w] || w == end || w == 0) < 2)
                    {
                        return false;
                    }
                }
                else if (!backward[v].Any(w => !_onPath[w] || w == end) || !forward[v].Any(w => !_onPath[w] || w == 0))
                {
                    return false;
                }
            }

            var free = _n - length;
            return Reaches(forward, end) == free && Reaches(backward, 0) == free;
        }

        /// <summary>How many free vertices can be reached from <paramref name="from"/> through free vertices only.</summary>
        private int Reaches(int[][] neighbors, int from)
        {
            _round++;
            int head = 0, tail = 0;
            var at = from;
            while (true)
            {
                foreach (var w in neighbors[at])
                {
                    if (!_onPath[w] && _mark[w] != _round)
                    {
                        _mark[w] = _round;
                        _queue[tail++] = w;
                    }
                }

                if (head == tail)
                {
                    return tail;
                }

                at = _queue[head++];
            }
        }
    }
}
