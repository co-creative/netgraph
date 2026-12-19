using System.Numerics;
using Net.Code.Graph.Algorithms.SpanningTrees;

namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>
/// Checks a minimum spanning forest: it is a forest, it spans every component, and it satisfies the cycle property.
/// The cycle property is checked in O(E log V) with binary lifting: every tree is rooted, and for each vertex the
/// tables hold its 2^k-th ancestor and the heaviest forest edge on the way there, so the heaviest edge on the forest
/// path between the endpoints of any edge takes O(log V).
/// </summary>
internal static class SpanningForestChecker
{
    /// <summary>Checks the forest, its span, its reported totals and the cycle property. Claim <see cref="CertificateClaim.Optimal"/>.</summary>
    public static VerificationResult<TVertex, TEdge> Check<TVertex, TEdge, TCost>(
        MinimumSpanningForestResult<TVertex, TEdge, TCost> result,
        CheckGraph<TVertex, TEdge> graph,
        Func<TEdge, TCost> weight,
        double tolerance)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(weight);
        CostTolerance.Validate(tolerance, nameof(tolerance));
        var compare = new CostTolerance<TCost>(tolerance);
        var violations = new Violations<TVertex, TEdge>();
        var forest = result.Edges;
        var n = graph.VertexCount;

        // The forest edges must be graph edges without a cycle, and every graph edge must join two vertices of one tree.
        var sets = new DisjointSets(n);
        var from = new int[forest.Count];
        var to = new int[forest.Count];
        var forestWeight = new TCost[forest.Count];
        var total = TCost.Zero;
        for (var i = 0; i < forest.Count; i++)
        {
            var edge = forest[i];
            (from[i], to[i]) = (graph.RequireId(edge.Source), graph.RequireId(edge.Target));
            forestWeight[i] = weight(edge);
            if (!graph.ContainsEdge(edge))
            {
                violations.Add(CertificateViolationKind.MissingEdge, $"The forest edge {edge.Source} - {edge.Target} is not in the graph.", [edge.Source, edge.Target], [edge]);
            }

            if (!sets.Union(from[i], to[i]))
            {
                violations.Add(CertificateViolationKind.NotAForest, $"The forest edge {edge.Source} - {edge.Target} closes a cycle in the forest.", [edge.Source, edge.Target], [edge]);
            }

            if (!CostTolerance.TryAdd(total, forestWeight[i], out total))
            {
                violations.Add(CertificateViolationKind.Overflow, "The forest's total weight overflows the cost type.", [], []);
                return violations.ToResult(CertificateClaim.Optimal);
            }
        }

        for (var e = 0; e < graph.EdgeCount; e++)
        {
            if (sets.Find(graph.Sources[e]) != sets.Find(graph.Targets[e]))
            {
                violations.Add(
                    CertificateViolationKind.NotAForest,
                    $"The forest does not span the component of {graph.Vertices[graph.Sources[e]]} - {graph.Vertices[graph.Targets[e]]}: the edge joins two of its trees.",
                    [graph.Vertices[graph.Sources[e]], graph.Vertices[graph.Targets[e]]],
                    [graph.Edges[e]]);
            }
        }

        if (!compare.AreEqual(total, result.TotalWeight))
        {
            violations.Add(CertificateViolationKind.Value, $"The forest edges weigh {total}, but the result reports {result.TotalWeight}.", [], []);
        }

        if (result.VertexCount != n || result.ComponentCount != n - forest.Count)
        {
            violations.Add(
                CertificateViolationKind.Value,
                $"The result reports {result.VertexCount} vertices in {result.ComponentCount} trees; the graph has {n} vertices and the forest {n - forest.Count} trees.",
                [],
                []);
        }

        if (violations.IsEmpty)
        {
            CheckCycleProperty(graph, weight, compare, forest, from, to, forestWeight, violations);
        }

        return violations.ToResult(CertificateClaim.Optimal);
    }

    private static void CheckCycleProperty<TVertex, TEdge, TCost>(
        CheckGraph<TVertex, TEdge> graph,
        Func<TEdge, TCost> weight,
        CostTolerance<TCost> compare,
        IReadOnlyList<TEdge> forest,
        int[] from,
        int[] to,
        TCost[] forestWeight,
        Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var lifting = new Lifting<TCost>(graph.VertexCount, from, to, forestWeight);
        for (var e = 0; e < graph.EdgeCount; e++)
        {
            var (u, v) = (graph.Sources[e], graph.Targets[e]);
            if (u == v)
            {
                continue;
            }

            var heaviest = lifting.HeaviestOnPath(u, v);
            var w = weight(graph.Edges[e]);
            if (heaviest >= 0 && !compare.LessOrEqual(forestWeight[heaviest], w))
            {
                var replaced = forest[heaviest];
                violations.Add(
                    CertificateViolationKind.CycleRule,
                    $"The non-forest edge {graph.Vertices[u]} - {graph.Vertices[v]} weighs {w}, less than the forest edge {replaced.Source} - {replaced.Target} ({forestWeight[heaviest]}) on the path between its endpoints; it should replace that edge.",
                    [graph.Vertices[u], graph.Vertices[v], replaced.Source, replaced.Target],
                    [graph.Edges[e], replaced]);
            }
        }
    }

    /// <summary>Union-find with path halving and union by size.</summary>
    private sealed class DisjointSets
    {
        private readonly int[] _parent;
        private readonly int[] _size;

        public DisjointSets(int count)
        {
            _parent = new int[count];
            _size = new int[count];
            for (var i = 0; i < count; i++)
            {
                _parent[i] = i;
                _size[i] = 1;
            }
        }

        public int Find(int x)
        {
            while (_parent[x] != x)
            {
                _parent[x] = _parent[_parent[x]];
                x = _parent[x];
            }

            return x;
        }

        public bool Union(int a, int b)
        {
            (a, b) = (Find(a), Find(b));
            if (a == b)
            {
                return false;
            }

            if (_size[a] < _size[b])
            {
                (a, b) = (b, a);
            }

            _parent[b] = a;
            _size[a] += _size[b];
            return true;
        }
    }

    /// <summary>Binary-lifting tables over a rooted forest; O(V log V) to build, O(log V) per query.</summary>
    private sealed class Lifting<TCost>
        where TCost : struct, INumber<TCost>
    {
        private readonly int[][] _up;
        private readonly int[][] _heaviest;
        private readonly int[] _depth;
        private readonly TCost[] _weight;

        public Lifting(int n, int[] from, int[] to, TCost[] weight)
        {
            _weight = weight;
            var levels = 1;
            while ((1 << levels) < Math.Max(n, 1))
            {
                levels++;
            }

            _up = new int[levels][];
            _heaviest = new int[levels][];
            _depth = new int[n];

            // Forest adjacency, then a breadth-first search from each untouched vertex roots its tree.
            var offsets = new int[n + 1];
            for (var i = 0; i < from.Length; i++)
            {
                offsets[from[i] + 1]++;
                offsets[to[i] + 1]++;
            }

            for (var v = 0; v < n; v++)
            {
                offsets[v + 1] += offsets[v];
            }

            var incident = new int[offsets[n]];
            var fill = offsets[..n];
            for (var i = 0; i < from.Length; i++)
            {
                incident[fill[from[i]]++] = i;
                incident[fill[to[i]]++] = i;
            }

            var parent = new int[n];
            var parentEdge = new int[n];
            var visited = new bool[n];
            var queue = new int[n];
            for (var root = 0; root < n; root++)
            {
                if (visited[root])
                {
                    continue;
                }

                int head = 0, tail = 0;
                visited[root] = true;
                parent[root] = root;
                parentEdge[root] = -1;
                queue[tail++] = root;
                while (head < tail)
                {
                    var u = queue[head++];
                    for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
                    {
                        var edge = incident[slot];
                        var v = from[edge] == u ? to[edge] : from[edge];
                        if (!visited[v])
                        {
                            visited[v] = true;
                            parent[v] = u;
                            parentEdge[v] = edge;
                            _depth[v] = _depth[u] + 1;
                            queue[tail++] = v;
                        }
                    }
                }
            }

            _up[0] = parent;
            _heaviest[0] = parentEdge;
            for (var k = 1; k < levels; k++)
            {
                var up = new int[n];
                var heaviest = new int[n];
                for (var v = 0; v < n; v++)
                {
                    var middle = _up[k - 1][v];
                    up[v] = _up[k - 1][middle];
                    heaviest[v] = Heavier(_heaviest[k - 1][v], _heaviest[k - 1][middle]);
                }

                _up[k] = up;
                _heaviest[k] = heaviest;
            }
        }

        /// <summary>Gets the heaviest forest edge on the path between <paramref name="u"/> and <paramref name="v"/>, or -1 when they are in different trees or equal.</summary>
        public int HeaviestOnPath(int u, int v)
        {
            var best = -1;
            if (_depth[u] < _depth[v])
            {
                (u, v) = (v, u);
            }

            var lift = _depth[u] - _depth[v];
            for (var k = 0; lift > 0; k++, lift >>= 1)
            {
                if ((lift & 1) != 0)
                {
                    best = Heavier(best, _heaviest[k][u]);
                    u = _up[k][u];
                }
            }

            if (u == v)
            {
                return best;
            }

            for (var k = _up.Length - 1; k >= 0; k--)
            {
                if (_up[k][u] != _up[k][v])
                {
                    best = Heavier(best, Heavier(_heaviest[k][u], _heaviest[k][v]));
                    (u, v) = (_up[k][u], _up[k][v]);
                }
            }

            return _up[0][u] == _up[0][v] && u != v && _heaviest[0][u] >= 0 && _heaviest[0][v] >= 0
                ? Heavier(best, Heavier(_heaviest[0][u], _heaviest[0][v]))
                : -1;
        }

        private int Heavier(int a, int b) => a < 0 ? b : b < 0 ? a : _weight[b] > _weight[a] ? b : a;
    }
}
