namespace Net.Code.Graph.Core;

/// <summary>
/// Community detection kernels (Louvain, Leiden, label propagation) and modularity on a weighted undirected graph.
/// </summary>
/// <remarks>
/// <para>
/// Modularity follows the convention of NetworkX: with <c>m</c> the total edge weight (a self-loop counted once),
/// <c>L_c</c> the weight of the edges inside community <c>c</c> (a self-loop counted once) and <c>K_c</c> the sum of
/// the weighted degrees of its vertices (a self-loop adds twice its weight to the degree),
/// <c>Q = Σ_c L_c / m − γ (K_c / 2m)²</c>. A graph whose total edge weight is zero has modularity 0.
/// </para>
/// <para>
/// All kernels work on a <see cref="Level"/>: the graph itself, or the graph of communities that Louvain and Leiden
/// build from it. Moves need a gain above a small tolerance and ties keep the current community, so floating-point
/// noise cannot make a kernel cycle.
/// </para>
/// </remarks>
internal static class CommunityCore
{
    private const double Tolerance = 1e-12;

    /// <summary>The seed of the refinement step of Leiden when the caller gives none.</summary>
    private const int DefaultRefinementSeed = 0;

    /// <summary>
    /// A weighted undirected graph without self-loops in its adjacency: self-loop weight is kept per node in
    /// <see cref="SelfWeight"/>, and <see cref="Degree"/> includes it twice.
    /// </summary>
    internal sealed class Level(int count, int[] offsets, int[] neighbors, double[] weights, double[] selfWeight, double[] degree, double totalWeight)
    {
        public int Count { get; } = count;

        public int[] Offsets { get; } = offsets;

        public int[] Neighbors { get; } = neighbors;

        public double[] Weights { get; } = weights;

        public double[] SelfWeight { get; } = selfWeight;

        public double[] Degree { get; } = degree;

        /// <summary>The total edge weight <c>m</c>, a self-loop counted once.</summary>
        public double TotalWeight { get; } = totalWeight;
    }

    /// <summary>Evaluates the weight of every edge once, rejecting weights that are negative or not finite.</summary>
    public static double[] EvaluateWeights<TEdge>(TEdge[] edges, int edgeCount, Func<TEdge, double> weight)
    {
        var weights = new double[edgeCount];
        for (var e = 0; e < edgeCount; e++)
        {
            var value = weight(edges[e]);
            if (!double.IsFinite(value) || value < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(weight), value, "Edge weights must be finite and non-negative.");
            }

            weights[e] = value;
        }

        return weights;
    }

    /// <summary>Builds the first level from an undirected topology; every edge weighs 1 when <paramref name="weights"/> is null.</summary>
    public static Level FromTopology<TVertex, TEdge>(Topology<TVertex, TEdge> topology, double[]? weights)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var offsets = new int[n + 1];
        var selfWeight = new double[n];
        var degree = new double[n];
        var total = 0d;
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            var w = weights?[e] ?? 1d;
            var s = topology.Sources[e];
            var t = topology.Targets[e];
            total += w;
            if (s == t)
            {
                selfWeight[s] += w;
                degree[s] += 2d * w;
            }
            else
            {
                offsets[s + 1]++;
                offsets[t + 1]++;
                degree[s] += w;
                degree[t] += w;
            }
        }

        for (var v = 0; v < n; v++)
        {
            offsets[v + 1] += offsets[v];
        }

        var neighbors = new int[offsets[n]];
        var slotWeights = new double[offsets[n]];
        var slot = 0;
        for (var v = 0; v < n; v++)
        {
            for (var i = topology.Offsets[v]; i < topology.Offsets[v + 1]; i++)
            {
                var u = topology.Neighbors[i];
                if (u != v)
                {
                    neighbors[slot] = u;
                    slotWeights[slot] = weights?[topology.EdgeIds[i]] ?? 1d;
                    slot++;
                }
            }
        }

        return new Level(n, offsets, neighbors, slotWeights, selfWeight, degree, total);
    }

    /// <summary>
    /// Runs the Louvain method (Blondel et al. 2008): local moving in sweeps until no vertex moves, then aggregation,
    /// until a level changes nothing.
    /// </summary>
    /// <returns>The community of every vertex of <paramref name="graph"/>, numbered by first vertex.</returns>
    public static int[] Louvain(Level graph, double resolution, int? seed, CancellationToken cancellationToken)
    {
        var membership = Identity(graph.Count);
        if (graph.TotalWeight <= 0d)
        {
            return membership;
        }

        var random = seed is { } value ? new Random(value) : null;
        var level = graph;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var community = Identity(level.Count);
            if (!MoveInSweeps(level, community, resolution, Order(level.Count, random), cancellationToken))
            {
                break;
            }

            // A node only moves into a community that has another node, so a level with a move always shrinks.
            var count = Renumber(community);
            Compose(membership, community);
            level = Aggregate(level, community, count);
        }

        Renumber(membership);
        return membership;
    }

    /// <summary>
    /// Runs the Leiden algorithm (Traag, Waltman and van Eck 2019): fast local moving, refinement of every community
    /// into well-connected sub-communities, and aggregation of the refined partition, until local moving leaves
    /// every node of a level in a community of its own.
    /// </summary>
    /// <returns>The community of every vertex of <paramref name="graph"/>, numbered by first vertex.</returns>
    public static int[] Leiden(Level graph, double resolution, double theta, int? seed, CancellationToken cancellationToken)
    {
        var membership = Identity(graph.Count);
        if (graph.TotalWeight <= 0d)
        {
            return membership;
        }

        var orderRandom = seed is { } value ? new Random(value) : null;
        var refineRandom = new Random(seed ?? DefaultRefinementSeed);
        var level = graph;
        var community = Identity(level.Count);
        var aggregatedUnrefined = false;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            MoveWithQueue(level, community, resolution, Order(level.Count, orderRandom), cancellationToken);
            var count = Renumber(community);
            if (count == level.Count)
            {
                Compose(membership, community);
                break;
            }

            var refined = Refine(level, community, count, resolution, theta, Order(level.Count, orderRandom), refineRandom, cancellationToken);
            var refinedCount = Renumber(refined);
            if (refinedCount == level.Count)
            {
                // Refinement merged nothing, so aggregating it would not shrink the graph and the loop would not end.
                // Aggregate the unrefined partition instead. Its communities come from local moving, not refinement,
                // so they lose the guarantee of being connected; the split below restores it.
                refined = community;
                refinedCount = count;
                aggregatedUnrefined = true;
            }

            var next = new int[refinedCount];
            for (var v = 0; v < level.Count; v++)
            {
                next[refined[v]] = community[v];
            }

            Compose(membership, refined);
            level = Aggregate(level, refined, refinedCount);
            community = next;
        }

        if (aggregatedUnrefined)
        {
            SplitDisconnected(graph, membership);
        }
        else
        {
            Renumber(membership);
        }

        return membership;
    }

    /// <summary>
    /// Runs asynchronous label propagation (Raghavan, Albert and Kumara 2007): every vertex in turn takes the label
    /// with the largest total edge weight among its neighbors, keeping its own label on a tie, until a sweep changes
    /// nothing or <paramref name="maxIterations"/> sweeps have run. Other ties go to a random label with a seed, and
    /// to the label met first in the vertex's adjacency (edge insertion order) without one.
    /// </summary>
    /// <returns>The community of every vertex of <paramref name="graph"/>, numbered by first vertex.</returns>
    public static int[] LabelPropagation(Level graph, int? seed, int maxIterations, CancellationToken cancellationToken)
    {
        var n = graph.Count;
        var label = Identity(n);
        var random = seed is { } value ? new Random(value) : null;
        var order = Identity(n);
        var weightTo = new Accumulator(n);
        var ties = new int[n];
        for (var iteration = 0; iteration < maxIterations; iteration++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            random?.Shuffle(order);
            var changed = false;
            foreach (var v in order)
            {
                for (var i = graph.Offsets[v]; i < graph.Offsets[v + 1]; i++)
                {
                    weightTo.Add(label[graph.Neighbors[i]], graph.Weights[i]);
                }

                var best = 0d;
                for (var i = 0; i < weightTo.Count; i++)
                {
                    best = Math.Max(best, weightTo.WeightOf(weightTo[i]));
                }

                var threshold = best - (Tolerance * best);
                if (weightTo.Count > 0 && weightTo.WeightOf(label[v]) < threshold)
                {
                    var tieCount = 0;
                    for (var i = 0; i < weightTo.Count; i++)
                    {
                        if (weightTo.WeightOf(weightTo[i]) >= threshold)
                        {
                            ties[tieCount++] = weightTo[i];
                        }
                    }

                    label[v] = random is null ? ties[0] : ties[random.Next(tieCount)];
                    changed = true;
                }

                weightTo.Clear();
            }

            if (!changed)
            {
                break;
            }
        }

        Renumber(label);
        return label;
    }

    /// <summary>Computes the modularity of a partition at resolution <paramref name="resolution"/>.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="community">The community of every node, in <c>0 .. count - 1</c>.</param>
    /// <param name="count">The number of community ids.</param>
    /// <param name="resolution">The resolution γ.</param>
    public static double Modularity(Level graph, int[] community, int count, double resolution)
    {
        var m = graph.TotalWeight;
        if (m <= 0d)
        {
            return 0d;
        }

        var inside = new double[count];
        var total = new double[count];
        for (var v = 0; v < graph.Count; v++)
        {
            var c = community[v];
            inside[c] += graph.SelfWeight[v];
            total[c] += graph.Degree[v];
            for (var i = graph.Offsets[v]; i < graph.Offsets[v + 1]; i++)
            {
                var u = graph.Neighbors[i];
                if (u > v && community[u] == c)
                {
                    inside[c] += graph.Weights[i];
                }
            }
        }

        var q = 0d;
        for (var c = 0; c < count; c++)
        {
            var share = total[c] / (2d * m);
            q += (inside[c] / m) - (resolution * share * share);
        }

        return q;
    }

    /// <summary>Renumbers community ids by first appearance, in place.</summary>
    /// <returns>The number of communities.</returns>
    public static int Renumber(int[] community)
    {
        var map = new int[community.Length];
        Array.Fill(map, -1);
        var count = 0;
        for (var v = 0; v < community.Length; v++)
        {
            ref var id = ref map[community[v]];
            if (id < 0)
            {
                id = count++;
            }

            community[v] = id;
        }

        return count;
    }

    /// <summary>
    /// Local moving as in the original Louvain method: sweeps over all nodes, each moving to the neighboring
    /// community with the largest modularity gain, until a sweep moves nothing.
    /// </summary>
    /// <returns>Whether any node moved.</returns>
    private static bool MoveInSweeps(Level level, int[] community, double resolution, int[] order, CancellationToken cancellationToken)
    {
        var n = level.Count;
        var scale = resolution / (2d * level.TotalWeight);
        var total = (double[])level.Degree.Clone();
        var weightTo = new Accumulator(n);
        var movedAny = false;
        bool moved;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            moved = false;
            foreach (var v in order)
            {
                var k = level.Degree[v];
                if (k <= 0d)
                {
                    continue;
                }

                Gather(level, community, v, weightTo);
                var current = community[v];
                total[current] -= k;
                var (best, _) = BestNeighborCommunity(weightTo, total, current, scale * k, Tolerance * k);
                weightTo.Clear();
                total[best] += k;
                community[v] = best;
                moved |= best != current;
            }

            movedAny |= moved;
        }
        while (moved);

        return movedAny;
    }

    /// <summary>
    /// The fast local moving of Leiden: nodes wait in a queue, and when a node moves, its neighbors outside its new
    /// community join the queue again. A node may also move to an empty community.
    /// </summary>
    private static void MoveWithQueue(Level level, int[] community, double resolution, int[] order, CancellationToken cancellationToken)
    {
        var n = level.Count;
        var scale = resolution / (2d * level.TotalWeight);
        var total = new double[n];
        var size = new int[n];
        for (var v = 0; v < n; v++)
        {
            total[community[v]] += level.Degree[v];
            size[community[v]]++;
        }

        var empty = new Stack<int>();
        for (var c = n - 1; c >= 0; c--)
        {
            if (size[c] == 0)
            {
                empty.Push(c);
            }
        }

        var queue = new Queue<int>(order);
        var queued = new bool[n];
        Array.Fill(queued, true);
        var weightTo = new Accumulator(n);
        var steps = 0;
        while (queue.TryDequeue(out var v))
        {
            if ((++steps & 0x3FF) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            queued[v] = false;
            var k = level.Degree[v];
            if (k <= 0d)
            {
                continue;
            }

            Gather(level, community, v, weightTo);
            var current = community[v];
            total[current] -= k;
            size[current]--;
            var (best, bestGain) = BestNeighborCommunity(weightTo, total, current, scale * k, Tolerance * k);
            weightTo.Clear();

            // An empty community gains 0; the current community is that already when v was alone in it.
            if (size[current] > 0 && 0d > bestGain + (Tolerance * k))
            {
                best = empty.Pop();
            }

            total[best] += k;
            size[best]++;
            community[v] = best;
            if (best == current)
            {
                continue;
            }

            if (size[current] == 0)
            {
                empty.Push(current);
            }

            for (var i = level.Offsets[v]; i < level.Offsets[v + 1]; i++)
            {
                var u = level.Neighbors[i];
                if (community[u] != best && !queued[u])
                {
                    queued[u] = true;
                    queue.Enqueue(u);
                }
            }
        }
    }

    /// <summary>
    /// The refinement of Leiden: inside every community, start from singletons and merge each node that is still alone
    /// and well connected to its community into a well-connected sub-community, chosen at random with probability
    /// proportional to <c>exp(ΔQ / θ)</c> among the moves that do not lower modularity (staying alone gains 0). ΔQ is
    /// the change in modularity itself, so it shrinks as the graph grows.
    /// </summary>
    /// <returns>The refined community of every node; refined communities are subsets of the given ones.</returns>
    private static int[] Refine(
        Level level,
        int[] community,
        int count,
        double resolution,
        double theta,
        int[] order,
        Random random,
        CancellationToken cancellationToken)
    {
        var n = level.Count;
        var m = level.TotalWeight;
        var scale = resolution / (2d * m);
        var communityTotal = new double[count];
        for (var v = 0; v < n; v++)
        {
            communityTotal[community[v]] += level.Degree[v];
        }

        // Refined communities start as singletons: id v holds node v. external[r] is the weight from refined
        // community r to the rest of its community.
        var refined = Identity(n);
        var refinedTotal = (double[])level.Degree.Clone();
        var refinedSize = new int[n];
        Array.Fill(refinedSize, 1);
        var external = new double[n];
        for (var v = 0; v < n; v++)
        {
            for (var i = level.Offsets[v]; i < level.Offsets[v + 1]; i++)
            {
                if (community[level.Neighbors[i]] == community[v])
                {
                    external[v] += level.Weights[i];
                }
            }
        }

        var weightTo = new Accumulator(n);
        var candidates = new int[n];
        var gains = new double[n];
        var odds = new double[n];
        var steps = 0;
        foreach (var v in order)
        {
            if ((++steps & 0x3FF) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            // Only a node that is still alone may move; refined id v is its singleton until it moves.
            if (refined[v] != v || refinedSize[v] != 1)
            {
                continue;
            }

            var k = level.Degree[v];
            var whole = communityTotal[community[v]];
            if (external[v] < scale * k * (whole - k))
            {
                continue;
            }

            for (var i = level.Offsets[v]; i < level.Offsets[v + 1]; i++)
            {
                var u = level.Neighbors[i];
                if (community[u] == community[v])
                {
                    weightTo.Add(refined[u], level.Weights[i]);
                }
            }

            // Candidate 0 is staying alone, with gain 0.
            var candidateCount = 1;
            candidates[0] = v;
            gains[0] = 0d;
            var bestGain = 0d;
            for (var i = 0; i < weightTo.Count; i++)
            {
                var r = weightTo[i];
                if (external[r] < scale * refinedTotal[r] * (whole - refinedTotal[r]))
                {
                    continue;
                }

                var gain = (weightTo.WeightOf(r) - (scale * k * refinedTotal[r])) / m;
                if (gain >= 0d)
                {
                    candidates[candidateCount] = r;
                    gains[candidateCount] = gain;
                    candidateCount++;
                    bestGain = Math.Max(bestGain, gain);
                }
            }

            var target = candidateCount > 1
                ? candidates[Sample(gains.AsSpan(0, candidateCount), odds, bestGain, theta, random)]
                : v;
            if (target != v)
            {
                refinedSize[v] = 0;
                refined[v] = target;
                refinedSize[target]++;
                refinedTotal[target] += k;
                external[target] += external[v] - (2d * weightTo.WeightOf(target));
            }

            weightTo.Clear();
        }

        return refined;
    }

    /// <summary>Draws an index with probability proportional to <c>exp((gain − best) / θ)</c>.</summary>
    private static int Sample(ReadOnlySpan<double> gains, double[] odds, double best, double theta, Random random)
    {
        // Subtracting the best gain keeps exp from overflowing for a small θ; the best move has odds 1.
        var sum = 0d;
        for (var i = 0; i < gains.Length; i++)
        {
            odds[i] = Math.Exp((gains[i] - best) / theta);
            sum += odds[i];
        }

        var draw = random.NextDouble() * sum;
        for (var i = 0; i < gains.Length; i++)
        {
            draw -= odds[i];
            if (draw < 0d)
            {
                return i;
            }
        }

        return gains.Length - 1;
    }

    /// <summary>Builds the graph of communities: one node per community, internal weight as a self-loop.</summary>
    private static Level Aggregate(Level level, int[] community, int count)
    {
        var selfWeight = new double[count];
        var degree = new double[count];
        var members = new int[level.Count];
        var start = new int[count + 1];
        for (var v = 0; v < level.Count; v++)
        {
            start[community[v] + 1]++;
            selfWeight[community[v]] += level.SelfWeight[v];
            degree[community[v]] += level.Degree[v];
        }

        for (var c = 0; c < count; c++)
        {
            start[c + 1] += start[c];
        }

        var fill = start.AsSpan(0, count).ToArray();
        for (var v = 0; v < level.Count; v++)
        {
            members[fill[community[v]]++] = v;
        }

        var offsets = new int[count + 1];
        var neighbors = new List<int>();
        var weights = new List<double>();
        var weightTo = new Accumulator(count);
        for (var c = 0; c < count; c++)
        {
            for (var j = start[c]; j < start[c + 1]; j++)
            {
                var v = members[j];
                for (var i = level.Offsets[v]; i < level.Offsets[v + 1]; i++)
                {
                    var u = level.Neighbors[i];
                    var d = community[u];
                    if (d == c)
                    {
                        if (u > v)
                        {
                            selfWeight[c] += level.Weights[i];
                        }

                        continue;
                    }

                    weightTo.Add(d, level.Weights[i]);
                }
            }

            for (var i = 0; i < weightTo.Count; i++)
            {
                neighbors.Add(weightTo[i]);
                weights.Add(weightTo.WeightOf(weightTo[i]));
            }

            weightTo.Clear();

            offsets[c + 1] = neighbors.Count;
        }

        return new Level(count, offsets, [.. neighbors], [.. weights], selfWeight, degree, level.TotalWeight);
    }

    /// <summary>Gives every connected part of a community an id of its own, then renumbers by first vertex.</summary>
    private static void SplitDisconnected(Level graph, int[] community)
    {
        var n = graph.Count;
        var split = new int[n];
        Array.Fill(split, -1);
        var stack = new Stack<int>();
        var next = 0;
        for (var s = 0; s < n; s++)
        {
            if (split[s] >= 0)
            {
                continue;
            }

            split[s] = next;
            stack.Push(s);
            while (stack.TryPop(out var v))
            {
                for (var i = graph.Offsets[v]; i < graph.Offsets[v + 1]; i++)
                {
                    var u = graph.Neighbors[i];
                    if (split[u] < 0 && community[u] == community[s])
                    {
                        split[u] = next;
                        stack.Push(u);
                    }
                }
            }

            next++;
        }

        split.CopyTo(community, 0);
    }

    /// <summary>Sums the weight from node <paramref name="v"/> to each neighboring community.</summary>
    private static void Gather(Level level, int[] community, int v, Accumulator weightTo)
    {
        for (var i = level.Offsets[v]; i < level.Offsets[v + 1]; i++)
        {
            weightTo.Add(community[level.Neighbors[i]], level.Weights[i]);
        }
    }

    /// <summary>
    /// Finds the community with the largest gain <c>w(v, C) − γ k_v K_C / 2m</c> for a node already taken out of
    /// <paramref name="current"/>; another community must beat the current one by more than <paramref name="tolerance"/>.
    /// </summary>
    private static (int Community, double Gain) BestNeighborCommunity(
        Accumulator weightTo, double[] total, int current, double penalty, double tolerance)
    {
        var best = current;
        var bestGain = weightTo.WeightOf(current) - (penalty * total[current]);
        for (var i = 0; i < weightTo.Count; i++)
        {
            var c = weightTo[i];
            var gain = weightTo.WeightOf(c) - (penalty * total[c]);
            if (gain > bestGain + tolerance)
            {
                best = c;
                bestGain = gain;
            }
        }

        return (best, bestGain);
    }

    /// <summary>Replaces the community of every vertex by the community its current node belongs to.</summary>
    private static void Compose(int[] membership, int[] community)
    {
        for (var v = 0; v < membership.Length; v++)
        {
            membership[v] = community[membership[v]];
        }
    }

    private static int[] Order(int count, Random? random)
    {
        var order = Identity(count);
        random?.Shuffle(order);
        return order;
    }

    private static int[] Identity(int count)
    {
        var identity = new int[count];
        for (var i = 0; i < count; i++)
        {
            identity[i] = i;
        }

        return identity;
    }

    /// <summary>
    /// Sums weights per key over a dense key range and remembers the keys in first-seen order; <see cref="Clear"/>
    /// resets only the keys that were used.
    /// </summary>
    private sealed class Accumulator(int capacity)
    {
        private readonly double[] _weights = new double[capacity];
        private readonly bool[] _seen = new bool[capacity];
        private readonly int[] _keys = new int[capacity];

        public int Count { get; private set; }

        /// <summary>Gets the key seen in position <paramref name="index"/>.</summary>
        public int this[int index] => _keys[index];

        public double WeightOf(int key) => _weights[key];

        public void Add(int key, double weight)
        {
            if (!_seen[key])
            {
                _seen[key] = true;
                _keys[Count++] = key;
            }

            _weights[key] += weight;
        }

        public void Clear()
        {
            for (var i = 0; i < Count; i++)
            {
                _weights[_keys[i]] = 0d;
                _seen[_keys[i]] = false;
            }

            Count = 0;
        }
    }
}
