namespace Net.Code.Graph.Core;

/// <summary>
/// Graph isomorphism and induced subgraph isomorphism with the VF2 algorithm over two <see cref="Topology{TVertex, TEdge}"/>s.
/// </summary>
/// <remarks>
/// The search maps the vertices of a <em>pattern</em> graph onto the vertices of a <em>target</em> graph, one pair at
/// a time, and backtracks when a pair cannot be extended. Pattern vertices are taken in a fixed breadth-first order
/// that starts each component at a vertex of its rarest color (isomorphism only), then of highest degree, so that every later vertex has an already mapped
/// neighbor and its candidates are only the matching neighbors of that neighbor's image. A candidate pair passes
/// the VF2 feasibility rules: edge multiplicities to every mapped vertex (self-loops included) must agree, and the
/// number of neighbors in the in- and out-terminal sets and outside them must agree (isomorphism) or not exceed the
/// target's (induced subgraph isomorphism). For isomorphism, color refinement first gives each vertex an invariant
/// color, and a pair is only tried when both vertices have the same color.
/// </remarks>
internal static class IsomorphismCore
{
    /// <summary>Returns a mapping from <paramref name="first"/> onto <paramref name="second"/>, or <see langword="null"/>.</summary>
    public static IReadOnlyDictionary<TVertex, TVertex>? FindIsomorphism<TVertex, TFirstEdge, TSecondEdge>(
        Topology<TVertex, TFirstEdge> first,
        Topology<TVertex, TSecondEdge> second,
        Func<TVertex, TVertex, bool>? vertexMatch,
        Func<TFirstEdge, TSecondEdge, bool>? edgeMatch,
        CancellationToken cancellationToken)
        where TVertex : notnull
        where TFirstEdge : IEdge<TVertex>
        where TSecondEdge : IEdge<TVertex>
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!HaveEqualInvariants(first, second))
        {
            return null;
        }

        var colors = RefineColors(first, second, cancellationToken);
        if (colors is null)
        {
            return null;
        }

        var matcher = new Matcher<TVertex, TFirstEdge, TSecondEdge>(
            first, second, induced: false, colors.Value.First, colors.Value.Second, vertexMatch, edgeMatch, cancellationToken);
        return matcher.MoveNext() ? matcher.CurrentMapping() : null;
    }

    /// <summary>Enumerates the mappings of <paramref name="pattern"/> onto induced subgraphs of <paramref name="host"/>.</summary>
    public static IEnumerable<IReadOnlyDictionary<TVertex, TVertex>> EnumerateSubgraphIsomorphisms<TVertex, TPatternEdge, THostEdge>(
        Topology<TVertex, TPatternEdge> pattern,
        Topology<TVertex, THostEdge> host,
        Func<TVertex, TVertex, bool>? vertexMatch,
        Func<TPatternEdge, THostEdge, bool>? edgeMatch,
        CancellationToken cancellationToken)
        where TVertex : notnull
        where TPatternEdge : IEdge<TVertex>
        where THostEdge : IEdge<TVertex>
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (pattern.VertexCount > host.VertexCount || pattern.EdgeCount > host.EdgeCount)
        {
            yield break;
        }

        var matcher = new Matcher<TVertex, TPatternEdge, THostEdge>(
            pattern, host, induced: true, patternColors: null, targetColors: null, vertexMatch, edgeMatch, cancellationToken);
        while (matcher.MoveNext())
        {
            yield return matcher.CurrentMapping();
        }
    }

    /// <summary>Vertex count, edge count and the sorted (out-degree, in-degree) sequence must agree.</summary>
    private static bool HaveEqualInvariants<TVertex, TFirstEdge, TSecondEdge>(
        Topology<TVertex, TFirstEdge> first,
        Topology<TVertex, TSecondEdge> second)
        where TVertex : notnull
        where TFirstEdge : IEdge<TVertex>
        where TSecondEdge : IEdge<TVertex>
    {
        if (first.VertexCount != second.VertexCount || first.EdgeCount != second.EdgeCount)
        {
            return false;
        }

        var firstDegrees = DegreeKeys(first);
        var secondDegrees = DegreeKeys(second);
        Array.Sort(firstDegrees);
        Array.Sort(secondDegrees);
        return firstDegrees.AsSpan().SequenceEqual(secondDegrees);
    }

    /// <summary>
    /// Color refinement (one-dimensional Weisfeiler-Leman) over both graphs at once, so that colors are comparable:
    /// a vertex starts with its degree, and each round splits a color by the multiset of neighbor colors, per edge
    /// direction and with parallel edges counted. Isomorphic graphs keep equal color histograms in every round and an
    /// isomorphism maps every vertex to a vertex of the same color. Returns <see langword="null"/> when the histograms
    /// differ. The number of rounds is capped: a partly refined coloring is still a valid invariant.
    /// </summary>
    private static (int[] First, int[] Second)? RefineColors<TVertex, TFirstEdge, TSecondEdge>(
        Topology<TVertex, TFirstEdge> first,
        Topology<TVertex, TSecondEdge> second,
        CancellationToken cancellationToken)
        where TVertex : notnull
        where TFirstEdge : IEdge<TVertex>
        where TSecondEdge : IEdge<TVertex>
    {
        const int MaxRounds = 16;
        var sides = new[] { RefinementSide.Of(first), RefinementSide.Of(second) };
        var colors = new[] { new int[first.VertexCount], new int[second.VertexCount] };

        var initial = new Dictionary<long, int>();
        for (var side = 0; side < 2; side++)
        {
            var keys = side == 0 ? DegreeKeys(first) : DegreeKeys(second);
            for (var v = 0; v < keys.Length; v++)
            {
                if (!initial.TryGetValue(keys[v], out var color))
                {
                    color = initial.Count;
                    initial.Add(keys[v], color);
                }

                colors[side][v] = color;
            }
        }

        var colorCount = initial.Count;
        var buffer = new List<int>();
        for (var round = 0; round < MaxRounds; round++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var signatures = new Dictionary<int[], int>(SequenceComparer.Instance);
            var next = new[] { new int[colors[0].Length], new int[colors[1].Length] };
            for (var side = 0; side < 2; side++)
            {
                var adjacency = sides[side];
                var current = colors[side];
                for (var v = 0; v < current.Length; v++)
                {
                    buffer.Clear();
                    buffer.Add(current[v]);
                    AppendSorted(buffer, current, adjacency.OutOffsets, adjacency.OutNeighbors, v);
                    if (adjacency.InOffsets is not null)
                    {
                        buffer.Add(-1);
                        AppendSorted(buffer, current, adjacency.InOffsets, adjacency.InNeighbors!, v);
                    }

                    var signature = buffer.ToArray();
                    if (!signatures.TryGetValue(signature, out var color))
                    {
                        color = signatures.Count;
                        signatures.Add(signature, color);
                    }

                    next[side][v] = color;
                }
            }

            colors = next;
            if (!HaveEqualHistograms(colors[0], colors[1], signatures.Count))
            {
                return null;
            }

            if (signatures.Count == colorCount)
            {
                break;
            }

            colorCount = signatures.Count;
        }

        return (colors[0], colors[1]);
    }

    private static void AppendSorted(List<int> buffer, int[] colors, int[] offsets, int[] neighbors, int vertex)
    {
        var start = buffer.Count;
        for (var slot = offsets[vertex]; slot < offsets[vertex + 1]; slot++)
        {
            buffer.Add(colors[neighbors[slot]]);
        }

        buffer.Sort(start, buffer.Count - start, Comparer<int>.Default);
    }

    private static bool HaveEqualHistograms(int[] first, int[] second, int colorCount)
    {
        var histogram = new int[colorCount];
        foreach (var color in first)
        {
            histogram[color]++;
        }

        foreach (var color in second)
        {
            if (--histogram[color] < 0)
            {
                return false;
            }
        }

        return true;
    }

    private static long[] DegreeKeys<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var keys = new long[topology.VertexCount];
        var reverse = topology.IsUndirected ? null : topology.Reverse;
        for (var v = 0; v < keys.Length; v++)
        {
            long inDegree = reverse is null ? 0 : reverse.Offsets[v + 1] - reverse.Offsets[v];
            keys[v] = ((long)topology.Degree(v) << 32) | inDegree;
        }

        return keys;
    }

    /// <summary>
    /// The VF2 state: the partial mapping in both directions, the depth at which each vertex entered the in- and
    /// out-terminal sets (0 when it has not), and one candidate list per depth so the search runs without recursion.
    /// </summary>
    private sealed class Matcher<TVertex, TPatternEdge, TTargetEdge>
        where TVertex : notnull
        where TPatternEdge : IEdge<TVertex>
        where TTargetEdge : IEdge<TVertex>
    {
        private readonly Topology<TVertex, TPatternEdge> _pattern;
        private readonly Topology<TVertex, TTargetEdge> _target;
        private readonly bool _induced;
        private readonly bool _directed;
        private readonly Func<TVertex, TVertex, bool>? _vertexMatch;
        private readonly Func<TPatternEdge, TTargetEdge, bool>? _edgeMatch;
        private readonly CancellationToken _cancellationToken;
        private readonly int[]? _patternColors;
        private readonly int[]? _targetColors;
        private readonly Dictionary<int, List<int>>? _targetsByColor;

        private readonly Adjacency _patternOut;
        private readonly Adjacency _patternIn;
        private readonly Adjacency _targetOut;
        private readonly Adjacency _targetIn;
        private readonly Dictionary<long, int> _patternMultiplicity;
        private readonly Dictionary<long, int> _targetMultiplicity;

        private readonly int[] _patternCore;
        private readonly int[] _targetCore;
        private readonly int[] _patternOutDepth;
        private readonly int[] _patternInDepth;
        private readonly int[] _targetOutDepth;
        private readonly int[] _targetInDepth;

        private readonly int[] _order;
        private readonly int[] _parent;
        private readonly bool[] _parentIsPredecessor;
        private readonly IReadOnlyList<int>?[] _candidates;
        private readonly List<int>?[] _ownedCandidates;
        private readonly int[] _allTargets;
        private readonly int[] _next;
        private readonly int[] _candidateStamp;
        private int _candidateStampValue;
        private readonly int[] _bundleStamp;
        private int _bundleStampValue;
        private readonly List<int> _patternBundle = [];
        private readonly List<int> _targetBundle = [];

        private int _depth;
        private bool _started;
        private bool _exhausted;

        public Matcher(
            Topology<TVertex, TPatternEdge> pattern,
            Topology<TVertex, TTargetEdge> target,
            bool induced,
            int[]? patternColors,
            int[]? targetColors,
            Func<TVertex, TVertex, bool>? vertexMatch,
            Func<TPatternEdge, TTargetEdge, bool>? edgeMatch,
            CancellationToken cancellationToken)
        {
            _pattern = pattern;
            _patternColors = patternColors;
            _targetColors = targetColors;
            if (targetColors is not null)
            {
                _targetsByColor = [];
                for (var t = 0; t < targetColors.Length; t++)
                {
                    if (!_targetsByColor.TryGetValue(targetColors[t], out var bucket))
                    {
                        bucket = [];
                        _targetsByColor.Add(targetColors[t], bucket);
                    }

                    bucket.Add(t);
                }
            }

            _target = target;
            _induced = induced;
            _directed = !pattern.IsUndirected;
            _vertexMatch = vertexMatch;
            _edgeMatch = edgeMatch;
            _cancellationToken = cancellationToken;

            _patternOut = new Adjacency(pattern.Offsets, pattern.Neighbors, pattern.EdgeIds);
            _targetOut = new Adjacency(target.Offsets, target.Neighbors, target.EdgeIds);
            if (_directed)
            {
                var patternReverse = pattern.Reverse;
                var targetReverse = target.Reverse;
                _patternIn = new Adjacency(patternReverse.Offsets, patternReverse.Neighbors, patternReverse.EdgeIds);
                _targetIn = new Adjacency(targetReverse.Offsets, targetReverse.Neighbors, targetReverse.EdgeIds);
            }
            else
            {
                _patternIn = _patternOut;
                _targetIn = _targetOut;
            }

            _patternMultiplicity = CountMultiplicities(pattern.Sources, pattern.Targets, pattern.EdgeCount, pattern.VertexCount);
            _targetMultiplicity = CountMultiplicities(target.Sources, target.Targets, target.EdgeCount, target.VertexCount);

            var patternCount = pattern.VertexCount;
            var targetCount = target.VertexCount;
            _patternCore = new int[patternCount];
            _targetCore = new int[targetCount];
            Array.Fill(_patternCore, -1);
            Array.Fill(_targetCore, -1);
            _patternOutDepth = new int[patternCount];
            _targetOutDepth = new int[targetCount];

            // An undirected graph has one terminal set; sharing the array keeps the rules below uniform.
            _patternInDepth = _directed ? new int[patternCount] : _patternOutDepth;
            _targetInDepth = _directed ? new int[targetCount] : _targetOutDepth;

            _order = new int[patternCount];
            _parent = new int[patternCount];
            _parentIsPredecessor = new bool[patternCount];
            _candidates = new IReadOnlyList<int>?[patternCount];
            _ownedCandidates = new List<int>?[patternCount];
            _allTargets = _targetsByColor is null ? [.. Enumerable.Range(0, targetCount)] : [];
            _next = new int[patternCount];
            _candidateStamp = new int[targetCount];
            _bundleStamp = new int[patternCount];
            BuildOrder();
        }

        /// <summary>Advances to the next complete mapping; returns <see langword="false"/> when there is none.</summary>
        public bool MoveNext()
        {
            if (_exhausted)
            {
                return false;
            }

            var count = _order.Length;
            if (!_started)
            {
                _started = true;
                if (count == 0)
                {
                    return true;
                }

                PrepareCandidates(0);
            }
            else
            {
                if (count == 0)
                {
                    _exhausted = true;
                    return false;
                }

                Retreat();
            }

            while (true)
            {
                var vertex = _order[_depth];
                var candidates = _candidates[_depth]!;
                var matched = false;
                while (_next[_depth] < candidates.Count)
                {
                    _cancellationToken.ThrowIfCancellationRequested();
                    var candidate = candidates[_next[_depth]++];
                    if (_targetCore[candidate] < 0 && IsFeasible(vertex, candidate))
                    {
                        AddPair(vertex, candidate, _depth + 1);
                        matched = true;
                        break;
                    }
                }

                if (matched)
                {
                    _depth++;
                    if (_depth == count)
                    {
                        return true;
                    }

                    PrepareCandidates(_depth);
                    continue;
                }

                if (_depth == 0)
                {
                    _exhausted = true;
                    return false;
                }

                Retreat();
            }
        }

        /// <summary>The current mapping, keyed in pattern vertex insertion order.</summary>
        public IReadOnlyDictionary<TVertex, TVertex> CurrentMapping()
        {
            var mapping = new Dictionary<TVertex, TVertex>(_patternCore.Length, _pattern.Comparer);
            for (var v = 0; v < _patternCore.Length; v++)
            {
                mapping.Add(_pattern.Vertices[v], _target.Vertices[_patternCore[v]]);
            }

            return mapping.AsReadOnly();
        }

        private void Retreat()
        {
            _depth--;
            var vertex = _order[_depth];
            RemovePair(vertex, _patternCore[vertex], _depth + 1);
        }

        /// <summary>
        /// Breadth-first order over both edge directions, each component rooted at a vertex of the rarest color,
        /// then highest degree, then lowest id; records the parent through which each non-root vertex was reached.
        /// </summary>
        private void BuildOrder()
        {
            var count = _order.Length;
            if (count == 0)
            {
                return;
            }

            // Rarest color first (all vertices share one class without colors), then highest degree, then lowest id.
            var degree = new int[count];
            var classSize = new int[count];
            var roots = new int[count];
            var colorSizes = new Dictionary<int, int>();
            for (var v = 0; v < count; v++)
            {
                degree[v] = _patternOut.Degree(v) + (_directed ? _patternIn.Degree(v) : 0);
                roots[v] = v;
                var color = _patternColors?[v] ?? 0;
                colorSizes[color] = colorSizes.GetValueOrDefault(color) + 1;
            }

            for (var v = 0; v < count; v++)
            {
                classSize[v] = colorSizes[_patternColors?[v] ?? 0];
            }

            Array.Sort(roots, (a, b) =>
                classSize[a] != classSize[b] ? classSize[a].CompareTo(classSize[b])
                : degree[a] != degree[b] ? degree[b].CompareTo(degree[a])
                : a.CompareTo(b));

            var both = _pattern.BothWays;
            var visited = new bool[count];
            var position = 0;
            var head = 0;
            foreach (var root in roots)
            {
                if (visited[root])
                {
                    continue;
                }

                visited[root] = true;
                _parent[root] = -1;
                _order[position++] = root;
                while (head < position)
                {
                    var vertex = _order[head++];
                    for (var slot = both.Offsets[vertex]; slot < both.Offsets[vertex + 1]; slot++)
                    {
                        var neighbor = both.Neighbors[slot];
                        if (visited[neighbor])
                        {
                            continue;
                        }

                        visited[neighbor] = true;
                        _parent[neighbor] = vertex;
                        _parentIsPredecessor[neighbor] = _pattern.Sources[both.EdgeIds[slot]] == vertex;
                        _order[position++] = neighbor;
                    }
                }
            }
        }

        /// <summary>
        /// Candidates for the pattern vertex at <paramref name="depth"/>: the unmapped neighbors (in the same
        /// direction) of its parent's image, or for a component root every target vertex of its color (every
        /// target vertex without colors); in id order. Root candidates share one list per color instead of a
        /// copy per depth, and the search skips the ones already mapped.
        /// </summary>
        private void PrepareCandidates(int depth)
        {
            _next[depth] = 0;
            var vertex = _order[depth];
            var parent = _parent[vertex];
            if (parent < 0)
            {
                _candidates[depth] = _targetsByColor is null
                    ? _allTargets
                    : _targetsByColor.GetValueOrDefault(_patternColors![vertex]) ?? (IReadOnlyList<int>)[];
                return;
            }

            var list = _ownedCandidates[depth] ??= [];
            list.Clear();
            _candidates[depth] = list;
            var image = _patternCore[parent];
            var adjacency = _parentIsPredecessor[vertex] ? _targetOut : _targetIn;
            var stamp = ++_candidateStampValue;
            for (var slot = adjacency.Offsets[image]; slot < adjacency.Offsets[image + 1]; slot++)
            {
                var neighbor = adjacency.Neighbors[slot];
                if (_targetCore[neighbor] < 0 && _candidateStamp[neighbor] != stamp)
                {
                    _candidateStamp[neighbor] = stamp;
                    list.Add(neighbor);
                }
            }

            list.Sort();
        }

        private bool IsFeasible(int p, int t)
        {
            if (_patternColors is not null && _patternColors[p] != _targetColors![t])
            {
                return false;
            }

            if (!Compare(_patternOut.Degree(p), _targetOut.Degree(t)) ||
                (_directed && !Compare(_patternIn.Degree(p), _targetIn.Degree(t))))
            {
                return false;
            }

            if (Multiplicity(_patternMultiplicity, _pattern.VertexCount, p, p) != Multiplicity(_targetMultiplicity, _target.VertexCount, t, t))
            {
                return false;
            }

            if (!CheckNeighbors(p, t, _patternOut, _targetOut, outward: true) ||
                (_directed && !CheckNeighbors(p, t, _patternIn, _targetIn, outward: false)))
            {
                return false;
            }

            if (_vertexMatch is not null && !_vertexMatch(_pattern.Vertices[p], _target.Vertices[t]))
            {
                return false;
            }

            return _edgeMatch is null || EdgesMatch(p, t);
        }

        private bool Compare(int patternCount, int targetCount) =>
            _induced ? patternCount <= targetCount : patternCount == targetCount;

        /// <summary>
        /// VF2 rules for one edge direction: equal multiplicity to every mapped neighbor, no extra target edges to
        /// mapped vertices, and the look-ahead counts over the in-terminal, out-terminal and remaining vertices.
        /// </summary>
        private bool CheckNeighbors(int p, int t, Adjacency patternAdjacency, Adjacency targetAdjacency, bool outward)
        {
            var patternVertexCount = _pattern.VertexCount;
            var targetVertexCount = _target.VertexCount;

            int patternMapped = 0, patternIn = 0, patternOut = 0, patternNew = 0;
            for (var slot = patternAdjacency.Offsets[p]; slot < patternAdjacency.Offsets[p + 1]; slot++)
            {
                var q = patternAdjacency.Neighbors[slot];
                if (q == p)
                {
                    continue;
                }

                var image = _patternCore[q];
                if (image >= 0)
                {
                    patternMapped++;
                    var expected = outward
                        ? Multiplicity(_patternMultiplicity, patternVertexCount, p, q)
                        : Multiplicity(_patternMultiplicity, patternVertexCount, q, p);
                    var actual = outward
                        ? Multiplicity(_targetMultiplicity, targetVertexCount, t, image)
                        : Multiplicity(_targetMultiplicity, targetVertexCount, image, t);
                    if (expected != actual)
                    {
                        return false;
                    }

                    continue;
                }

                Classify(_patternInDepth[q], _patternOutDepth[q], ref patternIn, ref patternOut, ref patternNew);
            }

            int targetMapped = 0, targetIn = 0, targetOut = 0, targetNew = 0;
            for (var slot = targetAdjacency.Offsets[t]; slot < targetAdjacency.Offsets[t + 1]; slot++)
            {
                var u = targetAdjacency.Neighbors[slot];
                if (u == t)
                {
                    continue;
                }

                if (_targetCore[u] >= 0)
                {
                    targetMapped++;
                    continue;
                }

                Classify(_targetInDepth[u], _targetOutDepth[u], ref targetIn, ref targetOut, ref targetNew);
            }

            // Every pattern edge to a mapped vertex has its counterpart, so equal totals leave no extra target edge.
            return patternMapped == targetMapped
                && Compare(patternIn, targetIn)
                && Compare(patternOut, targetOut)
                && Compare(patternNew, targetNew);
        }

        private static void Classify(int inDepth, int outDepth, ref int inCount, ref int outCount, ref int newCount)
        {
            if (inDepth > 0)
            {
                inCount++;
            }

            if (outDepth > 0)
            {
                outCount++;
            }

            if (inDepth == 0 && outDepth == 0)
            {
                newCount++;
            }
        }

        /// <summary>Every bundle of parallel edges to a mapped vertex (and the self-loops) pairs up under the edge predicate.</summary>
        private bool EdgesMatch(int p, int t)
        {
            if (!BundleMatches(p, t, _patternOut, _targetOut, p, t))
            {
                return false;
            }

            if (!BundlesMatch(p, t, _patternOut, _targetOut))
            {
                return false;
            }

            return !_directed || BundlesMatch(p, t, _patternIn, _targetIn);
        }

        private bool BundlesMatch(int p, int t, Adjacency patternAdjacency, Adjacency targetAdjacency)
        {
            var stamp = ++_bundleStampValue;
            for (var slot = patternAdjacency.Offsets[p]; slot < patternAdjacency.Offsets[p + 1]; slot++)
            {
                var q = patternAdjacency.Neighbors[slot];
                if (q == p || _patternCore[q] < 0 || _bundleStamp[q] == stamp)
                {
                    continue;
                }

                _bundleStamp[q] = stamp;
                if (!BundleMatches(p, t, patternAdjacency, targetAdjacency, q, _patternCore[q]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// The edges between <paramref name="p"/> and <paramref name="q"/> must pair one-to-one with the edges between
        /// <paramref name="t"/> and <paramref name="u"/> under the edge predicate (a perfect bipartite matching).
        /// </summary>
        private bool BundleMatches(int p, int t, Adjacency patternAdjacency, Adjacency targetAdjacency, int q, int u)
        {
            _patternBundle.Clear();
            _targetBundle.Clear();
            for (var slot = patternAdjacency.Offsets[p]; slot < patternAdjacency.Offsets[p + 1]; slot++)
            {
                if (patternAdjacency.Neighbors[slot] == q)
                {
                    _patternBundle.Add(patternAdjacency.EdgeIds[slot]);
                }
            }

            for (var slot = targetAdjacency.Offsets[t]; slot < targetAdjacency.Offsets[t + 1]; slot++)
            {
                if (targetAdjacency.Neighbors[slot] == u)
                {
                    _targetBundle.Add(targetAdjacency.EdgeIds[slot]);
                }
            }

            var size = _patternBundle.Count;
            if (size != _targetBundle.Count)
            {
                return false;
            }

            if (size == 0)
            {
                return true;
            }

            if (size == 1)
            {
                return _edgeMatch!(_pattern.Edges[_patternBundle[0]], _target.Edges[_targetBundle[0]]);
            }

            var owner = new int[size];
            Array.Fill(owner, -1);
            var visited = new bool[size];
            for (var a = 0; a < size; a++)
            {
                Array.Clear(visited);
                if (!Augment(a, owner, visited))
                {
                    return false;
                }
            }

            return true;
        }

        private bool Augment(int a, int[] owner, bool[] visited)
        {
            var patternEdge = _pattern.Edges[_patternBundle[a]];
            for (var b = 0; b < owner.Length; b++)
            {
                if (visited[b] || !_edgeMatch!(patternEdge, _target.Edges[_targetBundle[b]]))
                {
                    continue;
                }

                visited[b] = true;
                if (owner[b] < 0 || Augment(owner[b], owner, visited))
                {
                    owner[b] = a;
                    return true;
                }
            }

            return false;
        }

        private void AddPair(int p, int t, int depth)
        {
            _patternCore[p] = t;
            _targetCore[t] = p;
            Mark(p, _patternOut, _patternIn, _patternOutDepth, _patternInDepth, depth);
            Mark(t, _targetOut, _targetIn, _targetOutDepth, _targetInDepth, depth);
        }

        private void RemovePair(int p, int t, int depth)
        {
            Unmark(p, _patternOut, _patternIn, _patternOutDepth, _patternInDepth, depth);
            Unmark(t, _targetOut, _targetIn, _targetOutDepth, _targetInDepth, depth);
            _patternCore[p] = -1;
            _targetCore[t] = -1;
        }

        /// <summary>Adds the vertex and its successors (predecessors) to the out- (in-) terminal set at this depth.</summary>
        private void Mark(int vertex, Adjacency outward, Adjacency inward, int[] outDepth, int[] inDepth, int depth)
        {
            SetIfZero(outDepth, vertex, depth);
            for (var slot = outward.Offsets[vertex]; slot < outward.Offsets[vertex + 1]; slot++)
            {
                SetIfZero(outDepth, outward.Neighbors[slot], depth);
            }

            if (!_directed)
            {
                return;
            }

            SetIfZero(inDepth, vertex, depth);
            for (var slot = inward.Offsets[vertex]; slot < inward.Offsets[vertex + 1]; slot++)
            {
                SetIfZero(inDepth, inward.Neighbors[slot], depth);
            }
        }

        private void Unmark(int vertex, Adjacency outward, Adjacency inward, int[] outDepth, int[] inDepth, int depth)
        {
            ClearIfEqual(outDepth, vertex, depth);
            for (var slot = outward.Offsets[vertex]; slot < outward.Offsets[vertex + 1]; slot++)
            {
                ClearIfEqual(outDepth, outward.Neighbors[slot], depth);
            }

            if (!_directed)
            {
                return;
            }

            ClearIfEqual(inDepth, vertex, depth);
            for (var slot = inward.Offsets[vertex]; slot < inward.Offsets[vertex + 1]; slot++)
            {
                ClearIfEqual(inDepth, inward.Neighbors[slot], depth);
            }
        }

        private static void SetIfZero(int[] depths, int vertex, int depth)
        {
            if (depths[vertex] == 0)
            {
                depths[vertex] = depth;
            }
        }

        private static void ClearIfEqual(int[] depths, int vertex, int depth)
        {
            if (depths[vertex] == depth)
            {
                depths[vertex] = 0;
            }
        }

        private Dictionary<long, int> CountMultiplicities(int[] sources, int[] targets, int edgeCount, int vertexCount)
        {
            var multiplicity = new Dictionary<long, int>(edgeCount);
            for (var e = 0; e < edgeCount; e++)
            {
                var key = Key(sources[e], targets[e], vertexCount);
                multiplicity[key] = multiplicity.GetValueOrDefault(key) + 1;
            }

            return multiplicity;
        }

        private int Multiplicity(Dictionary<long, int> multiplicity, int vertexCount, int from, int to) =>
            multiplicity.GetValueOrDefault(Key(from, to, vertexCount));

        /// <summary>Pair key; an undirected pair is ordered so both orientations share it.</summary>
        private long Key(int from, int to, int vertexCount) =>
            _directed || from <= to ? ((long)from * vertexCount) + to : ((long)to * vertexCount) + from;
    }

    /// <summary>The adjacency arrays color refinement reads; <see cref="InOffsets"/> is <see langword="null"/> for an undirected graph.</summary>
    private sealed record RefinementSide(int[] OutOffsets, int[] OutNeighbors, int[]? InOffsets, int[]? InNeighbors)
    {
        public static RefinementSide Of<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
            where TVertex : notnull
            where TEdge : IEdge<TVertex>
        {
            if (topology.IsUndirected)
            {
                return new RefinementSide(topology.Offsets, topology.Neighbors, null, null);
            }

            var reverse = topology.Reverse;
            return new RefinementSide(topology.Offsets, topology.Neighbors, reverse.Offsets, reverse.Neighbors);
        }
    }

    /// <summary>Compares color signatures element by element.</summary>
    private sealed class SequenceComparer : IEqualityComparer<int[]>
    {
        public static readonly SequenceComparer Instance = new();

        public bool Equals(int[]? x, int[]? y) => x.AsSpan().SequenceEqual(y);

        public int GetHashCode(int[] obj)
        {
            var hash = new HashCode();
            hash.AddBytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes(obj.AsSpan()));
            return hash.ToHashCode();
        }
    }

    /// <summary>CSR adjacency arrays: neighbors of <c>v</c> are <c>Neighbors[Offsets[v]..Offsets[v + 1]]</c>.</summary>
    private sealed record Adjacency(int[] Offsets, int[] Neighbors, int[] EdgeIds)
    {
        public int Degree(int vertex) => Offsets[vertex + 1] - Offsets[vertex];
    }
}
