namespace Net.Code.Graph.Core;

/// <summary>The fewest colors of an undirected graph by DSATUR branch and bound, on simple neighbor lists.</summary>
internal static class ExactColoringCore
{
    /// <summary>
    /// Colors a graph without self-loops with as few colors as the budget allows.
    /// </summary>
    /// <remarks>
    /// Starts from the better of the greedy and the DSATUR coloring, and a greedy clique as the lower bound. Vertices
    /// with fewer neighbors than the bound are set aside, repeatedly, because a color is always left for them; every
    /// connected part of the rest is searched on its own.
    /// </remarks>
    /// <param name="neighbors">Distinct neighbors of every vertex in ascending order, without the vertex itself.</param>
    /// <param name="greedy">A proper coloring to improve on.</param>
    /// <param name="budget">The limits.</param>
    public static (int[] Colors, int ColorCount, int LowerBound, int[] Clique) Minimum(int[][] neighbors, int[] greedy, SearchBudget budget)
    {
        var n = neighbors.Length;
        budget.TimeIsUp();
        if (n == 0)
        {
            return ([], 0, 0, []);
        }

        var clique = GreedyClique(neighbors, budget);
        var colors = greedy;
        var saturated = Saturation(neighbors);
        if (Count(saturated) < Count(colors))
        {
            colors = saturated;
        }

        var lower = clique.Length;
        if (Count(colors) == lower)
        {
            return (colors, lower, lower, clique);
        }

        var (kernel, setAside) = Peel(neighbors, lower);
        var result = new int[n];
        Array.Fill(result, -1);
        var proved = true;
        foreach (var part in Parts(neighbors, kernel))
        {
            var partNeighbors = Induce(neighbors, part);
            var partColors = Compact([.. part.Select(v => colors[v])]);
            var partClique = GreedyClique(partNeighbors, budget);
            lower = Math.Max(lower, partClique.Length);
            if (Count(partColors) > lower)
            {
                var finished = new PartSearch(partNeighbors, partClique, partColors, budget).Run(lower, out partColors);
                proved &= finished;
                if (finished)
                {
                    // Either the part reached the bound, or its own optimum is above it and becomes the bound.
                    lower = Math.Max(lower, Count(partColors));
                }
            }

            for (var i = 0; i < part.Length; i++)
            {
                result[part[i]] = partColors[i];
            }
        }

        // Each vertex set aside has fewer colored neighbors than the bound when its turn comes, last one first.
        for (var i = setAside.Count - 1; i >= 0; i--)
        {
            var taken = new HashSet<int>();
            foreach (var w in neighbors[setAside[i]])
            {
                taken.Add(result[w]);
            }

            var color = 0;
            while (taken.Contains(color))
            {
                color++;
            }

            result[setAside[i]] = color;
        }

        var count = Count(result);
        return (result, count, proved ? count : lower, clique);
    }

    private static int Count(int[] colors) => colors.Max() + 1;

    /// <summary>Renumbers colors so that they run from 0 without gaps, in the order they first appear.</summary>
    private static int[] Compact(int[] colors)
    {
        var numbers = new Dictionary<int, int>();
        return [.. colors.Select(color =>
        {
            if (!numbers.TryGetValue(color, out var number))
            {
                number = numbers.Count;
                numbers.Add(color, number);
            }

            return number;
        })];
    }

    /// <summary>
    /// The largest clique found by growing one from every vertex, always adding the neighbor of highest degree that fits.
    /// </summary>
    private static int[] GreedyClique(int[][] neighbors, SearchBudget budget)
    {
        var n = neighbors.Length;
        var byDegree = Enumerable.Range(0, n).OrderByDescending(v => neighbors[v].Length).ToArray();
        var rank = new int[n];
        for (var i = 0; i < n; i++)
        {
            rank[byDegree[i]] = i;
        }

        int[] best = [byDegree[0]];
        var adjacentTo = new int[n];
        var clique = new List<int>();
        foreach (var start in byDegree)
        {
            if (neighbors[start].Length < best.Length || budget.TimeIsUp())
            {
                break;
            }

            clique.Clear();
            Add(start);
            foreach (var candidate in neighbors[start].OrderBy(v => rank[v]))
            {
                if (adjacentTo[candidate] == clique.Count)
                {
                    Add(candidate);
                }
            }

            if (clique.Count > best.Length)
            {
                best = [.. clique.Order()];
            }

            foreach (var v in clique)
            {
                foreach (var w in neighbors[v])
                {
                    adjacentTo[w] = 0;
                }
            }
        }

        return best;

        void Add(int vertex)
        {
            clique.Add(vertex);
            foreach (var w in neighbors[vertex])
            {
                adjacentTo[w]++;
            }
        }
    }

    /// <summary>
    /// DSATUR: colors the vertex whose neighbors have the most different colors next (ties to the higher degree, then
    /// the lower id), with the smallest color that fits. O((V + E) log V).
    /// </summary>
    private static int[] Saturation(int[][] neighbors)
    {
        var n = neighbors.Length;
        var colors = new int[n];
        Array.Fill(colors, -1);
        var taken = new HashSet<int>[n];
        var queue = new PriorityQueue<int, (int Saturation, int Degree, int Id)>(n);
        for (var v = 0; v < n; v++)
        {
            taken[v] = [];
            queue.Enqueue(v, (0, -neighbors[v].Length, v));
        }

        while (queue.TryDequeue(out var v, out _))
        {
            if (colors[v] >= 0)
            {
                continue;
            }

            var color = 0;
            while (taken[v].Contains(color))
            {
                color++;
            }

            colors[v] = color;
            foreach (var w in neighbors[v])
            {
                if (colors[w] < 0 && taken[w].Add(color))
                {
                    queue.Enqueue(w, (-taken[w].Count, -neighbors[w].Length, w));
                }
            }
        }

        return colors;
    }

    /// <summary>Removes vertices with fewer than <paramref name="colors"/> remaining neighbors until none is left.</summary>
    private static (bool[] Kernel, List<int> Removed) Peel(int[][] neighbors, int colors)
    {
        var n = neighbors.Length;
        var kernel = new bool[n];
        var degree = new int[n];
        var removed = new List<int>();
        for (var v = 0; v < n; v++)
        {
            degree[v] = neighbors[v].Length;
            kernel[v] = degree[v] >= colors;
            if (!kernel[v])
            {
                removed.Add(v);
            }
        }

        for (var i = 0; i < removed.Count; i++)
        {
            foreach (var w in neighbors[removed[i]])
            {
                if (kernel[w] && --degree[w] < colors)
                {
                    kernel[w] = false;
                    removed.Add(w);
                }
            }
        }

        return (kernel, removed);
    }

    /// <summary>The connected parts of the kept vertices, each in ascending id order.</summary>
    private static List<int[]> Parts(int[][] neighbors, bool[] kept)
    {
        var parts = new List<int[]>();
        var seen = new bool[neighbors.Length];
        for (var root = 0; root < neighbors.Length; root++)
        {
            if (!kept[root] || seen[root])
            {
                continue;
            }

            seen[root] = true;
            var part = new List<int> { root };
            for (var i = 0; i < part.Count; i++)
            {
                foreach (var w in neighbors[part[i]])
                {
                    if (kept[w] && !seen[w])
                    {
                        seen[w] = true;
                        part.Add(w);
                    }
                }
            }

            part.Sort();
            parts.Add([.. part]);
        }

        return parts;
    }

    private static int[][] Induce(int[][] neighbors, int[] part)
    {
        var position = new Dictionary<int, int>(part.Length);
        for (var i = 0; i < part.Length; i++)
        {
            position.Add(part[i], i);
        }

        return [.. part.Select(v => neighbors[v].Where(position.ContainsKey).Select(w => position[w]).ToArray())];
    }

    /// <summary>Branch and bound over one connected part. A step is one partial coloring.</summary>
    private sealed class PartSearch
    {
        private readonly int[][] _neighbors;
        private readonly int[] _clique;
        private readonly SearchBudget _budget;
        private readonly int _palette;
        private readonly int[] _color;
        private readonly int[] _saturation;

        /// <summary>How many neighbors of vertex v have color c, at <c>v * palette + c</c>.</summary>
        private readonly int[] _taken;
        private int[] _best;

        public PartSearch(int[][] neighbors, int[] clique, int[] best, SearchBudget budget)
        {
            _neighbors = neighbors;
            _clique = clique;
            _budget = budget;
            _best = best;
            _palette = Count(best) - 1;
            _color = new int[neighbors.Length];
            Array.Fill(_color, -1);
            _saturation = new int[neighbors.Length];
            _taken = new int[checked(neighbors.Length * _palette)];
        }

        /// <summary>
        /// Looks for colorings with fewer colors, down to <paramref name="target"/>. Returns whether the search finished:
        /// it reached the target, or proved that <paramref name="best"/> has the fewest colors.
        /// </summary>
        public bool Run(int target, out int[] best)
        {
            var finished = Search(target);
            best = _best;
            return finished;
        }

        private bool Search(int target)
        {
            var n = _neighbors.Length;
            var bestCount = Count(_best);
            var vertexAt = new int[n];
            var usedAt = new int[n];

            // The clique needs a color per vertex in every coloring; fixing them removes equivalent branches.
            var depth = 0;
            foreach (var v in _clique)
            {
                Assign(v, depth);
                depth++;
            }

            var first = depth;
            var used = depth;
            while (true)
            {
                if (!_budget.TryStep())
                {
                    return false;
                }

                int vertex = -1, color = -1;
                if (depth == n)
                {
                    _best = [.. _color];
                    bestCount = used;
                    if (bestCount <= target)
                    {
                        return true;
                    }
                }
                else
                {
                    vertex = MostSaturated();
                    color = NextColor(vertex, -1, used, bestCount);
                }

                while (color < 0)
                {
                    if (depth == first)
                    {
                        return true;
                    }

                    depth--;
                    vertex = vertexAt[depth];
                    used = usedAt[depth];
                    var last = _color[vertex];
                    Unassign(vertex);
                    color = NextColor(vertex, last, used, bestCount);
                }

                Assign(vertex, color);
                vertexAt[depth] = vertex;
                usedAt[depth] = used;
                used = Math.Max(used, color + 1);
                depth++;
            }
        }

        /// <summary>
        /// The next color after <paramref name="last"/> that no neighbor has and that can still beat
        /// <paramref name="bestCount"/>, or -1. Of the unused colors only the first is tried: the others are equivalent.
        /// </summary>
        private int NextColor(int vertex, int last, int used, int bestCount)
        {
            if (used >= bestCount)
            {
                return -1;
            }

            for (var color = last + 1; color <= Math.Min(used, bestCount - 2); color++)
            {
                if (_taken[(vertex * _palette) + color] == 0)
                {
                    return color;
                }
            }

            return -1;
        }

        private int MostSaturated()
        {
            var best = -1;
            for (var v = 0; v < _color.Length; v++)
            {
                if (_color[v] < 0
                    && (best < 0
                        || _saturation[v] > _saturation[best]
                        || (_saturation[v] == _saturation[best] && _neighbors[v].Length > _neighbors[best].Length)))
                {
                    best = v;
                }
            }

            return best;
        }

        private void Assign(int vertex, int color)
        {
            _color[vertex] = color;
            foreach (var w in _neighbors[vertex])
            {
                if (_taken[(w * _palette) + color]++ == 0)
                {
                    _saturation[w]++;
                }
            }
        }

        private void Unassign(int vertex)
        {
            var color = _color[vertex];
            _color[vertex] = -1;
            foreach (var w in _neighbors[vertex])
            {
                if (--_taken[(w * _palette) + color] == 0)
                {
                    _saturation[w]--;
                }
            }
        }
    }
}
