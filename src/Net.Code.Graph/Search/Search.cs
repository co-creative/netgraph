using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Writes the neighbours of <paramref name="node"/> into <paramref name="destination"/> and returns how many it wrote.
/// The allocation-free alternative to returning an <see cref="IEnumerable{T}"/>.
/// </summary>
/// <typeparam name="TNode">The node type.</typeparam>
/// <typeparam name="TItem">What is written per neighbour: the node itself, or a (node, cost) pair.</typeparam>
/// <param name="node">The node to expand.</param>
/// <param name="destination">Room for at most the <c>maxDegree</c> given to the search.</param>
/// <returns>The number of items written.</returns>
public delegate int NeighborWriter<in TNode, TItem>(TNode node, Span<TItem> destination);

/// <summary>
/// Options for <see cref="Search"/>.
/// </summary>
/// <typeparam name="TNode">The node type.</typeparam>
public sealed class SearchOptions<TNode>
{
    /// <summary>Gets the comparer that defines node identity; defaults to <see cref="EqualityComparer{T}.Default"/>.</summary>
    public IEqualityComparer<TNode>? Comparer { get; init; }

    /// <summary>Gets the expected number of nodes the search will discover, used to size its tables up front.</summary>
    public int Capacity { get; init; }

    /// <summary>
    /// Gets a function that maps every node to a unique integer in <c>[0, DenseSize)</c>. When set, the search keeps
    /// all per-node state in arrays indexed by that key and never hashes a node: the fastest mode, for grids and
    /// small packed state spaces. Requires <see cref="DenseSize"/>.
    /// </summary>
    public Func<TNode, int>? DenseIndex { get; init; }

    /// <summary>Gets the number of distinct keys <see cref="DenseIndex"/> can return.</summary>
    public int DenseSize { get; init; }
}

/// <summary>
/// Shortest-path searches over implicit graphs: no graph is built; the caller supplies the neighbours of a node on
/// demand. Use this for grids, puzzles, game states and any graph that is cheaper to describe than to store.
/// </summary>
/// <remarks>
/// <para>
/// Every search comes in two forms. The convenient one takes neighbours as a function returning an
/// <see cref="IEnumerable{T}"/>. The fast one takes a <see cref="NeighborWriter{TNode, TItem}"/> that fills a reused
/// buffer of <c>maxDegree</c> items, so expanding a node allocates nothing.
/// </para>
/// <para>
/// Without a target the whole reachable graph is explored; with a target predicate the search stops as soon as the
/// first matching node is settled. Value-type nodes are never boxed: a <c>readonly record struct</c> packing a whole
/// state into a <see cref="ulong"/> or <see cref="UInt128"/> is the fastest node shape.
/// </para>
/// </remarks>
public static class Search
{
    /// <summary>Unweighted shortest paths: every step costs 1.</summary>
    /// <typeparam name="TNode">The node type.</typeparam>
    /// <param name="start">The start node.</param>
    /// <param name="neighbors">Returns the neighbours of a node.</param>
    /// <param name="isTarget">Stops the search at the first node that matches; <see langword="null"/> explores everything reachable.</param>
    /// <param name="options">Optional node comparer, capacity or dense indexing.</param>
    /// <returns>The search result.</returns>
    public static SearchResult<TNode, int> BreadthFirst<TNode>(
        TNode start,
        Func<TNode, IEnumerable<TNode>> neighbors,
        Func<TNode, bool>? isTarget = null,
        SearchOptions<TNode>? options = null)
        where TNode : notnull
    {
        ArgumentNullException.ThrowIfNull(neighbors);
        return RunBreadthFirst(start, new EnumerableExpander<TNode, TNode>(neighbors), isTarget, options);
    }

    /// <summary>Unweighted shortest paths with an allocation-free neighbour writer: every step costs 1.</summary>
    /// <typeparam name="TNode">The node type.</typeparam>
    /// <param name="start">The start node.</param>
    /// <param name="neighbors">Writes the neighbours of a node into a buffer.</param>
    /// <param name="maxDegree">The most neighbours any node has.</param>
    /// <param name="isTarget">Stops the search at the first node that matches; <see langword="null"/> explores everything reachable.</param>
    /// <param name="options">Optional node comparer, capacity or dense indexing.</param>
    /// <returns>The search result.</returns>
    public static SearchResult<TNode, int> BreadthFirst<TNode>(
        TNode start,
        NeighborWriter<TNode, TNode> neighbors,
        int maxDegree,
        Func<TNode, bool>? isTarget = null,
        SearchOptions<TNode>? options = null)
        where TNode : notnull
    {
        ArgumentNullException.ThrowIfNull(neighbors);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDegree);
        return RunBreadthFirst(start, new WriterExpander<TNode, TNode>(neighbors, maxDegree), isTarget, options);
    }

    /// <summary>Weighted shortest paths (Dijkstra). Step costs must be finite and non-negative.</summary>
    /// <typeparam name="TNode">The node type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="neighbors"/>.</typeparam>
    /// <param name="start">The start node.</param>
    /// <param name="neighbors">Returns the neighbours of a node with the cost of stepping to each.</param>
    /// <param name="isTarget">Stops the search at the first node that matches; <see langword="null"/> explores everything reachable.</param>
    /// <param name="options">Optional node comparer, capacity or dense indexing.</param>
    /// <returns>The search result.</returns>
    public static SearchResult<TNode, TCost> Dijkstra<TNode, TCost>(
        TNode start,
        Func<TNode, IEnumerable<(TNode Node, TCost Cost)>> neighbors,
        Func<TNode, bool>? isTarget = null,
        SearchOptions<TNode>? options = null)
        where TNode : notnull
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(neighbors);
        return RunWeighted<TNode, TCost, EnumerableExpander<TNode, (TNode, TCost)>>(start, new(neighbors), isTarget, heuristic: null, options);
    }

    /// <summary>Weighted shortest paths (Dijkstra) with an allocation-free neighbour writer.</summary>
    /// <typeparam name="TNode">The node type.</typeparam>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="start">The start node.</param>
    /// <param name="neighbors">Writes the neighbours of a node, with step costs, into a buffer.</param>
    /// <param name="maxDegree">The most neighbours any node has.</param>
    /// <param name="isTarget">Stops the search at the first node that matches; <see langword="null"/> explores everything reachable.</param>
    /// <param name="options">Optional node comparer, capacity or dense indexing.</param>
    /// <returns>The search result.</returns>
    public static SearchResult<TNode, TCost> Dijkstra<TNode, TCost>(
        TNode start,
        NeighborWriter<TNode, (TNode Node, TCost Cost)> neighbors,
        int maxDegree,
        Func<TNode, bool>? isTarget = null,
        SearchOptions<TNode>? options = null)
        where TNode : notnull
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(neighbors);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDegree);
        return RunWeighted<TNode, TCost, WriterExpander<TNode, (TNode, TCost)>>(start, new(neighbors, maxDegree), isTarget, heuristic: null, options);
    }

    /// <summary>
    /// A* search: Dijkstra guided by <paramref name="heuristic"/>, an estimate of the remaining cost to a target.
    /// </summary>
    /// <remarks>
    /// The path is optimal when the heuristic is consistent: never more than the true remaining cost, and
    /// <c>h(u) &lt;= cost(u, v) + h(v)</c> for every step. Manhattan distance on a 4-connected grid with step costs of
    /// at least 1 is consistent.
    /// </remarks>
    /// <typeparam name="TNode">The node type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="neighbors"/>.</typeparam>
    /// <param name="start">The start node.</param>
    /// <param name="neighbors">Returns the neighbours of a node with the cost of stepping to each.</param>
    /// <param name="isTarget">Identifies a target node.</param>
    /// <param name="heuristic">Estimates the remaining cost from a node to the nearest target.</param>
    /// <param name="options">Optional node comparer, capacity or dense indexing.</param>
    /// <returns>The search result.</returns>
    public static SearchResult<TNode, TCost> AStar<TNode, TCost>(
        TNode start,
        Func<TNode, IEnumerable<(TNode Node, TCost Cost)>> neighbors,
        Func<TNode, bool> isTarget,
        Func<TNode, TCost> heuristic,
        SearchOptions<TNode>? options = null)
        where TNode : notnull
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(neighbors);
        ArgumentNullException.ThrowIfNull(isTarget);
        ArgumentNullException.ThrowIfNull(heuristic);
        return RunWeighted(start, new EnumerableExpander<TNode, (TNode, TCost)>(neighbors), isTarget, heuristic, options);
    }

    /// <summary>A* search with an allocation-free neighbour writer.</summary>
    /// <typeparam name="TNode">The node type.</typeparam>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="start">The start node.</param>
    /// <param name="neighbors">Writes the neighbours of a node, with step costs, into a buffer.</param>
    /// <param name="maxDegree">The most neighbours any node has.</param>
    /// <param name="isTarget">Identifies a target node.</param>
    /// <param name="heuristic">Estimates the remaining cost from a node to the nearest target.</param>
    /// <param name="options">Optional node comparer, capacity or dense indexing.</param>
    /// <returns>The search result.</returns>
    public static SearchResult<TNode, TCost> AStar<TNode, TCost>(
        TNode start,
        NeighborWriter<TNode, (TNode Node, TCost Cost)> neighbors,
        int maxDegree,
        Func<TNode, bool> isTarget,
        Func<TNode, TCost> heuristic,
        SearchOptions<TNode>? options = null)
        where TNode : notnull
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(neighbors);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDegree);
        ArgumentNullException.ThrowIfNull(isTarget);
        ArgumentNullException.ThrowIfNull(heuristic);
        return RunWeighted(start, new WriterExpander<TNode, (TNode, TCost)>(neighbors, maxDegree), isTarget, heuristic, options);
    }

    private static SearchResult<TNode, int> RunBreadthFirst<TNode, TExpander>(
        TNode start, TExpander expander, Func<TNode, bool>? isTarget, SearchOptions<TNode>? options)
        where TNode : notnull
        where TExpander : struct, IExpander<TNode, TNode>
    {
        ArgumentNullException.ThrowIfNull(start);
        return options?.DenseIndex is null
            ? BreadthFirstCore(start, expander, new HashedTable<TNode>(options), isTarget)
            : BreadthFirstCore(start, expander, new DenseTable<TNode>(options), isTarget);
    }

    private static SearchResult<TNode, TCost> RunWeighted<TNode, TCost, TExpander>(
        TNode start, TExpander expander, Func<TNode, bool>? isTarget, Func<TNode, TCost>? heuristic, SearchOptions<TNode>? options)
        where TNode : notnull
        where TCost : struct, INumber<TCost>
        where TExpander : struct, IExpander<TNode, (TNode, TCost)>
    {
        ArgumentNullException.ThrowIfNull(start);
        return options?.DenseIndex is null
            ? WeightedCore(start, expander, new HashedTable<TNode>(options), isTarget, heuristic)
            : WeightedCore(start, expander, new DenseTable<TNode>(options), isTarget, heuristic);
    }

    private static SearchResult<TNode, int> BreadthFirstCore<TNode, TExpander, TTable>(
        TNode start, TExpander expander, TTable table, Func<TNode, bool>? isTarget)
        where TNode : notnull
        where TExpander : struct, IExpander<TNode, TNode>
        where TTable : struct, INodeTable<TNode>
    {
        var state = new NodeState<TNode, int>(table.InitialCapacity);
        var startSlot = table.Slot(start);
        state.Discover(startSlot, start, 0, startSlot);
        state.Settled[startSlot] = true;
        var settledCount = 1;
        if (isTarget?.Invoke(start) == true)
        {
            return state.ToResult(table, startSlot, startSlot, settledCount);
        }

        var buffer = expander.CreateBuffer();
        var queue = new Queue<int>();
        queue.Enqueue(startSlot);
        while (queue.TryDequeue(out var u))
        {
            var next = state.Cost[u] + 1;
            var count = expander.Expand(state.Nodes[u], ref buffer);
            for (var i = 0; i < count; i++)
            {
                var node = buffer[i];
                var slot = table.Slot(node);
                state.EnsureSlot(slot);
                if (state.Seen[slot])
                {
                    continue;
                }

                state.Discover(slot, node, next, u);
                state.Settled[slot] = true;
                settledCount++;
                if (isTarget?.Invoke(node) == true)
                {
                    return state.ToResult(table, startSlot, slot, settledCount);
                }

                queue.Enqueue(slot);
            }
        }

        return state.ToResult(table, startSlot, -1, settledCount);
    }

    private static SearchResult<TNode, TCost> WeightedCore<TNode, TCost, TExpander, TTable>(
        TNode start, TExpander expander, TTable table, Func<TNode, bool>? isTarget, Func<TNode, TCost>? heuristic)
        where TNode : notnull
        where TCost : struct, INumber<TCost>
        where TExpander : struct, IExpander<TNode, (TNode, TCost)>
        where TTable : struct, INodeTable<TNode>
    {
        var state = new NodeState<TNode, TCost>(table.InitialCapacity);
        var startSlot = table.Slot(start);
        state.Discover(startSlot, start, TCost.Zero, startSlot);

        var heap = new MinHeap<TCost>(Math.Min(table.InitialCapacity, 1024));
        heap.Push(startSlot, heuristic is null ? TCost.Zero : Heuristic(heuristic, start));
        var buffer = expander.CreateBuffer();
        var settledCount = 0;
        var found = -1;

        while (heap.TryPop(out var u, out _))
        {
            if (state.Settled[u])
            {
                continue;
            }

            state.Settled[u] = true;
            settledCount++;
            var current = state.Nodes[u];
            if (isTarget?.Invoke(current) == true)
            {
                found = u;
                break;
            }

            var costU = state.Cost[u];
            var count = expander.Expand(current, ref buffer);
            for (var i = 0; i < count; i++)
            {
                var (node, step) = buffer[i];
                if (!TCost.IsFinite(step) || step < TCost.Zero)
                {
                    ThrowInvalidStep(step);
                }

                var slot = table.Slot(node);
                state.EnsureSlot(slot);
                if (state.Settled[slot])
                {
                    continue;
                }

                var candidate = checked(costU + step);
                if (state.Seen[slot] && candidate >= state.Cost[slot])
                {
                    continue;
                }

                state.Discover(slot, node, candidate, u);
                heap.Push(slot, heuristic is null ? candidate : checked(candidate + Heuristic(heuristic, node)));
            }
        }

        return state.ToResult(table, startSlot, found, settledCount);
    }

    private static void ThrowInvalidStep<TCost>(TCost step) =>
        throw new ArgumentOutOfRangeException("neighbors", step, "Step costs must be finite and non-negative.");

    private static TCost Heuristic<TNode, TCost>(Func<TNode, TCost> heuristic, TNode node)
        where TCost : struct, INumber<TCost>
    {
        var value = heuristic(node);
        return TCost.IsFinite(value)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(heuristic), "Heuristic values must be finite numbers.");
    }

    /// <summary>Per-node search state in growable arrays indexed by slot.</summary>
    private sealed class NodeState<TNode, TCost>(int capacity)
        where TNode : notnull
        where TCost : struct, INumber<TCost>
    {
        public TNode[] Nodes = new TNode[capacity];
        public TCost[] Cost = new TCost[capacity];
        public int[] Parent = new int[capacity];
        public bool[] Seen = new bool[capacity];
        public bool[] Settled = new bool[capacity];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void EnsureSlot(int slot)
        {
            if (slot >= Nodes.Length)
            {
                Grow(slot);
            }
        }

        public void Discover(int slot, TNode node, TCost cost, int parent)
        {
            EnsureSlot(slot);
            Seen[slot] = true;
            Nodes[slot] = node;
            Cost[slot] = cost;
            Parent[slot] = parent;
        }

        public SearchResult<TNode, TCost> ToResult<TTable>(TTable table, int startSlot, int targetSlot, int settledCount)
            where TTable : struct, INodeTable<TNode>
        {
            var settled = Settled;
            return new SearchResult<TNode, TCost>(table.CreateLookup(), Nodes, Cost, Parent, settled, startSlot, targetSlot, settledCount);
        }

        private void Grow(int slot)
        {
            var size = (int)Math.Min(Math.Max((long)Nodes.Length * 2, slot + 1L), Array.MaxLength);
            Array.Resize(ref Nodes, size);
            Array.Resize(ref Cost, size);
            Array.Resize(ref Parent, size);
            Array.Resize(ref Seen, size);
            Array.Resize(ref Settled, size);
        }
    }

    /// <summary>Maps nodes to dense slots. Structs, so the search loop is specialized per table.</summary>
    private interface INodeTable<TNode>
    {
        int InitialCapacity { get; }

        int Slot(TNode node);

        Func<TNode, int> CreateLookup();
    }

    /// <summary>Slots handed out in discovery order through one dictionary.</summary>
    private readonly struct HashedTable<TNode> : INodeTable<TNode>
        where TNode : notnull
    {
        private readonly Dictionary<TNode, int> _slots;

        public HashedTable(SearchOptions<TNode>? options)
        {
            var capacity = Math.Max(options?.Capacity ?? 0, 0);
            _slots = new Dictionary<TNode, int>(capacity, options?.Comparer);
            InitialCapacity = Math.Max(capacity, 16);
        }

        public int InitialCapacity { get; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Slot(TNode node)
        {
            ref var slot = ref CollectionsMarshal.GetValueRefOrAddDefault(_slots, node, out var exists);
            if (!exists)
            {
                slot = _slots.Count - 1;
            }

            return slot;
        }

        public Func<TNode, int> CreateLookup()
        {
            var slots = _slots;
            return node => slots.TryGetValue(node, out var slot) ? slot : -1;
        }
    }

    /// <summary>Slots given by a caller-supplied dense index: no hashing at all.</summary>
    private readonly struct DenseTable<TNode> : INodeTable<TNode>
        where TNode : notnull
    {
        private readonly Func<TNode, int> _index;
        private readonly int _size;

        public DenseTable(SearchOptions<TNode>? options)
        {
            _index = options!.DenseIndex!;
            _size = options.DenseSize > 0
                ? options.DenseSize
                : throw new ArgumentException("DenseSize must be positive when DenseIndex is set.", nameof(options));
        }

        public int InitialCapacity => _size;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Slot(TNode node)
        {
            var slot = _index(node);
            if ((uint)slot >= (uint)_size)
            {
                ThrowOutOfRange(slot, _size);
            }

            return slot;
        }

        public Func<TNode, int> CreateLookup()
        {
            var index = _index;
            var size = _size;
            return node =>
            {
                var slot = index(node);
                return (uint)slot < (uint)size ? slot : -1;
            };
        }

        private static void ThrowOutOfRange(int slot, int size) =>
            throw new ArgumentOutOfRangeException("options", $"DenseIndex returned {slot}, outside [0, {size}).");
    }

    private interface IExpander<TNode, TItem>
    {
        TItem[] CreateBuffer();

        int Expand(TNode node, ref TItem[] buffer);
    }

    private readonly struct EnumerableExpander<TNode, TItem>(Func<TNode, IEnumerable<TItem>> neighbors) : IExpander<TNode, TItem>
    {
        public TItem[] CreateBuffer() => new TItem[8];

        public int Expand(TNode node, ref TItem[] buffer)
        {
            var count = 0;
            foreach (var item in neighbors(node))
            {
                if (count == buffer.Length)
                {
                    Array.Resize(ref buffer, buffer.Length * 2);
                }

                buffer[count++] = item;
            }

            return count;
        }
    }

    private readonly struct WriterExpander<TNode, TItem>(NeighborWriter<TNode, TItem> neighbors, int maxDegree) : IExpander<TNode, TItem>
    {
        public TItem[] CreateBuffer() => new TItem[maxDegree];

        public int Expand(TNode node, ref TItem[] buffer)
        {
            var count = neighbors(node, buffer);
            if ((uint)count > (uint)buffer.Length)
            {
                throw new InvalidOperationException($"The neighbor writer returned {count}; it must be between 0 and maxDegree ({buffer.Length}).");
            }

            return count;
        }
    }
}
