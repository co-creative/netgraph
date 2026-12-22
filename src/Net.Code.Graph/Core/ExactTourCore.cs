namespace Net.Code.Graph.Core;

/// <summary>
/// The shortest tour over a symmetric distance matrix, by branch and bound on 1-trees with vertex prices (Held and Karp).
/// </summary>
/// <remarks>
/// A 1-tree is a spanning tree of the vertices other than 0 plus two edges at vertex 0. Every tour is a 1-tree, so a
/// cheapest 1-tree costs at most as much as the shortest tour. Adding a price to every edge at a vertex changes all tours
/// by the same amount but not all 1-trees, and subgradient steps look for the prices that give the highest bound. A 1-tree
/// in which every vertex has two edges is a tour. A step of the search is one 1-tree, in O(V²).
/// </remarks>
internal sealed class ExactTourCore
{
    private const sbyte Free = 0;
    private const sbyte Forced = 1;
    private const sbyte Forbidden = -1;

    /// <summary>The relative improvement below which two tours count as equally long.</summary>
    private const double Tolerance = 1e-9;

    private readonly int _n;
    private readonly double[,] _distance;
    private readonly SearchBudget _budget;
    private readonly bool _wholeNumbers;

    // The 1-tree of the last call to OneTree: its edges and the degree of every vertex.
    private readonly (int U, int V)[] _tree;
    private readonly int[] _degree;
    private readonly double[] _key;
    private readonly bool[] _keyForced;
    private readonly int[] _parent;
    private readonly bool[] _inTree;

    private int[] _tour;
    private double _length;

    private ExactTourCore(double[,] distance, int[] tour, SearchBudget budget)
    {
        _n = distance.GetLength(0);
        _distance = distance;
        _budget = budget;
        _tree = new (int, int)[_n];
        _degree = new int[_n];
        _key = new double[_n];
        _keyForced = new bool[_n];
        _parent = new int[_n];
        _inTree = new bool[_n];
        _tour = tour;
        _length = Length(tour);
        _wholeNumbers = _length < 1L << 50 && distance.Cast<double>().All(double.IsInteger);
    }

    private enum Outcome
    {
        Open,
        Closed,
        OutOfBudget,
    }

    /// <summary>
    /// Improves <paramref name="tour"/> until it is proved shortest or the budget is spent.
    /// </summary>
    /// <returns>The best tour, starting at vertex 0, a lower bound on every tour, and whether the search finished.</returns>
    public static (int[] Tour, double LowerBound, bool Finished) Shortest(double[,] distance, int[] tour, SearchBudget budget)
    {
        // With at most three vertices there is only one tour.
        if (tour.Length <= 3)
        {
            return (tour, 0d, true);
        }

        var core = new ExactTourCore(distance, tour, budget);
        var (bound, finished) = core.Search();
        return (core._tour, bound, finished);
    }

    private (double LowerBound, bool Finished) Search()
    {
        var open = new Stack<Branch>();
        open.Push(new Branch(new sbyte[_n * _n], new double[_n], 0d));
        var isRoot = true;
        while (open.TryPop(out var branch))
        {
            if (IsHopeless(branch.Bound))
            {
                continue;
            }

            var outcome = Raise(branch, isRoot ? 100 + (4 * _n) : 30, out var tree, out var degree);
            isRoot = false;
            if (outcome == Outcome.OutOfBudget)
            {
                var bound = open.Aggregate(Math.Min(_length, branch.Bound), (lowest, other) => Math.Min(lowest, other.Bound));
                return (bound, false);
            }

            if (outcome == Outcome.Open)
            {
                Split(branch, tree, degree, open);
            }
        }

        return (_length, true);
    }

    /// <summary>Whether no tour of at least <paramref name="bound"/> can improve on the best one.</summary>
    private bool IsHopeless(double bound) =>
        bound >= _length - (Tolerance * Math.Max(1d, _length)) || (_wholeNumbers && bound > _length - 1d + 1e-6);

    /// <summary>
    /// Raises the bound of a branch with subgradient steps on the prices, until it is hopeless, solved, or out of
    /// iterations; then gives the tree of the best bound to branch on.
    /// </summary>
    private Outcome Raise(Branch branch, int iterations, out (int U, int V)[] bestTree, out int[] bestDegree)
    {
        bestTree = [];
        bestDegree = [];
        var price = branch.Price.AsSpan().ToArray();
        var best = double.NegativeInfinity;
        var scale = 1d;
        var stalled = 0;
        for (var i = 0; i < iterations; i++)
        {
            if (!_budget.TryStep())
            {
                return Outcome.OutOfBudget;
            }

            var cost = OneTree(branch.Edges, price);
            if (double.IsPositiveInfinity(cost))
            {
                return Outcome.Closed;
            }

            if (cost > best)
            {
                best = cost;
                stalled = 0;
                bestTree = [.. _tree];
                bestDegree = [.. _degree];
                price.CopyTo(branch.Price, 0);
                branch.Bound = Math.Max(branch.Bound, cost);
            }
            else if (++stalled == 6)
            {
                stalled = 0;
                scale /= 2d;
            }

            var excess = 0;
            foreach (var d in _degree)
            {
                excess += (d - 2) * (d - 2);
            }

            if (excess == 0)
            {
                // The tree is a tour: no tour of this branch is shorter.
                Keep(TourOfTree());
                return Outcome.Closed;
            }

            if (IsHopeless(branch.Bound))
            {
                return Outcome.Closed;
            }

            var step = scale * (_length - cost) / excess;
            if (!(step > 1e-12 * Math.Max(1d, _length)))
            {
                break;
            }

            for (var v = 0; v < _n; v++)
            {
                price[v] += step * (_degree[v] - 2);
            }
        }

        return Outcome.Open;
    }

    /// <summary>
    /// Splits a branch at a vertex with more than two tree edges. With two of them, a and b, that are neither forced nor
    /// forbidden, every tour either avoids a, or takes a and avoids b, or takes both.
    /// </summary>
    private void Split(Branch branch, (int U, int V)[] tree, int[] degree, Stack<Branch> open)
    {
        var vertex = Array.IndexOf(degree, degree.Max());
        var free = tree
            .Where(edge => (edge.U == vertex || edge.V == vertex) && branch.Edges[(edge.U * _n) + edge.V] == Free)
            .Select(edge => edge.U == vertex ? edge.V : edge.U)
            .OrderBy(other => _distance[vertex, other])
            .ToArray();
        var (a, b) = (free[0], free[1]);
        Add((a, Forbidden));
        Add((a, Forced), (b, Forbidden));
        Add((a, Forced), (b, Forced));

        void Add(params ReadOnlySpan<(int Other, sbyte Use)> choices)
        {
            var edges = branch.Edges.AsSpan().ToArray();
            foreach (var (other, use) in choices)
            {
                Set(edges, vertex, other, use);
            }

            if (Propagate(edges))
            {
                open.Push(new Branch(edges, branch.Price.AsSpan().ToArray(), branch.Bound));
            }
        }
    }

    private void Set(sbyte[] edges, int u, int v, sbyte use) => edges[(u * _n) + v] = edges[(v * _n) + u] = use;

    /// <summary>
    /// Applies the rule that a tour takes two edges at every vertex: two forced edges forbid the others, and two edges
    /// that are left are forced. Returns whether a tour is still possible at every vertex.
    /// </summary>
    private bool Propagate(sbyte[] edges)
    {
        bool changed;
        do
        {
            changed = false;
            for (var v = 0; v < _n; v++)
            {
                int forced = 0, usable = 0;
                for (var w = 0; w < _n; w++)
                {
                    if (w != v)
                    {
                        var use = edges[(v * _n) + w];
                        forced += use == Forced ? 1 : 0;
                        usable += use != Forbidden ? 1 : 0;
                    }
                }

                if (forced > 2 || usable < 2)
                {
                    return false;
                }

                if (usable > 2 ? forced == 2 : forced < 2)
                {
                    var rest = usable > 2 ? Forbidden : Forced;
                    for (var w = 0; w < _n; w++)
                    {
                        if (w != v && edges[(v * _n) + w] == Free)
                        {
                            Set(edges, v, w, rest);
                            changed = true;
                        }
                    }
                }
            }
        }
        while (changed);

        return true;
    }

    /// <summary>
    /// A cheapest 1-tree with every forced edge and no forbidden one: Prim's algorithm on the vertices from 1 on, then
    /// two edges at vertex 0. Returns its cost without the prices, or infinity when there is none.
    /// </summary>
    private double OneTree(sbyte[] edges, double[] price)
    {
        Array.Clear(_degree);
        Array.Clear(_inTree);
        Array.Fill(_key, double.PositiveInfinity);
        Array.Clear(_keyForced);
        var total = 0d;
        var forcedUsed = 0;
        var count = 0;
        var at = 1;
        _inTree[1] = true;
        for (var added = 1; added < _n - 1; added++)
        {
            var next = -1;
            for (var v = 1; v < _n; v++)
            {
                if (_inTree[v])
                {
                    continue;
                }

                var use = edges[(at * _n) + v];
                if (use != Forbidden)
                {
                    var cost = _distance[at, v] + price[at] + price[v];
                    if (IsBetter(use == Forced, cost, _keyForced[v], _key[v]))
                    {
                        (_key[v], _keyForced[v], _parent[v]) = (cost, use == Forced, at);
                    }
                }

                if (!double.IsPositiveInfinity(_key[v]) && (next < 0 || IsBetter(_keyForced[v], _key[v], _keyForced[next], _key[next])))
                {
                    next = v;
                }
            }

            if (next < 0)
            {
                return double.PositiveInfinity;
            }

            Take(_parent[next], next, _key[next], _keyForced[next]);
            _inTree[next] = true;
            at = next;
        }

        int first = -1, second = -1;
        for (var v = 1; v < _n; v++)
        {
            if (edges[v] == Forbidden)
            {
                continue;
            }

            if (first < 0 || CloserToZero(v, first))
            {
                (first, second) = (v, first);
            }
            else if (second < 0 || CloserToZero(v, second))
            {
                second = v;
            }
        }

        if (second < 0)
        {
            return double.PositiveInfinity;
        }

        Take(0, first, CostAtZero(first), edges[first] == Forced);
        Take(0, second, CostAtZero(second), edges[second] == Forced);

        // A forced edge that is left out closes a cycle of forced edges that misses a vertex.
        if (forcedUsed < edges.AsSpan().Count(Forced) / 2)
        {
            return double.PositiveInfinity;
        }

        foreach (var p in price)
        {
            total -= 2d * p;
        }

        return total;

        double CostAtZero(int v) => _distance[0, v] + price[0] + price[v];

        bool CloserToZero(int v, int w) => IsBetter(edges[v] == Forced, CostAtZero(v), edges[w] == Forced, CostAtZero(w));

        void Take(int u, int v, double cost, bool forced)
        {
            _tree[count++] = (u, v);
            _degree[u]++;
            _degree[v]++;
            total += cost;
            forcedUsed += forced ? 1 : 0;
        }
    }

    private static bool IsBetter(bool forced, double cost, bool otherForced, double otherCost) =>
        forced == otherForced ? cost < otherCost : forced;

    /// <summary>The vertices of the last 1-tree in cycle order from vertex 0; every vertex has two tree edges.</summary>
    private int[] TourOfTree()
    {
        var neighbors = new List<int>[_n];
        for (var v = 0; v < _n; v++)
        {
            neighbors[v] = new List<int>(2);
        }

        foreach (var (u, v) in _tree)
        {
            neighbors[u].Add(v);
            neighbors[v].Add(u);
        }

        var tour = new int[_n];
        var (previous, at) = (0, neighbors[0].Min());
        for (var i = 1; i < _n; i++)
        {
            tour[i] = at;
            (previous, at) = (at, neighbors[at][0] == previous ? neighbors[at][1] : neighbors[at][0]);
        }

        return tour;
    }

    private void Keep(int[] tour)
    {
        var length = Length(tour);
        if (length < _length)
        {
            (_tour, _length) = (tour, length);
        }
    }

    private double Length(int[] tour)
    {
        var length = 0d;
        for (var i = 0; i < tour.Length; i++)
        {
            length += _distance[tour[i], tour[(i + 1) % tour.Length]];
        }

        return length;
    }

    /// <summary>A part of the search: the use of every edge so far, the best prices known, and their bound.</summary>
    private sealed class Branch(sbyte[] edges, double[] price, double bound)
    {
        public sbyte[] Edges { get; } = edges;

        public double[] Price { get; } = price;

        public double Bound { get; set; } = bound;
    }
}
