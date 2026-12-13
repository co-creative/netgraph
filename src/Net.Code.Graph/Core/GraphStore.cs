using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Core;

/// <summary>
/// Id-indexed storage shared by the mutable graph types.
/// </summary>
/// <remarks>
/// Vertices get dense ids <c>0..VertexCount-1</c> in insertion order through one dictionary that uses the
/// graph's comparer; edges get dense ids in insertion order. Per-vertex adjacency is kept as singly linked
/// chains in flat arrays (no per-vertex allocation), so <c>AddEdge</c> is O(1) amortized and adjacency
/// enumeration follows insertion order. Algorithms do not walk the chains: they use the cached
/// compressed-sparse-row <see cref="Topology{TVertex, TEdge}"/>, rebuilt only after a mutation.
/// <para>
/// In an undirected store every edge <c>e</c> owns two adjacency slots, <c>2e</c> at its source and
/// <c>2e + 1</c> at its target; a self-loop uses only the first. A directed store uses slot <c>e</c>.
/// </para>
/// <para>
/// Removal marks edges and vertices dead and leaves them in place, so it costs no more than finding them.
/// Dead entries are dropped by one compaction, into new arrays and in insertion order, before the next read
/// that needs dense ids. Readers may run concurrently: compaction is serialized by a lock and published with a
/// volatile flag, and it never runs during a write because writes and reads must not overlap anyway. A topology
/// that was handed out shares the id map and the source array, so the first removal after that copies them
/// (copy on write) and earlier results stay valid.
/// </para>
/// </remarks>
internal sealed class GraphStore<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private const int NoSlot = -1;
    private const int Dead = -1;        // in _sources: the edge is removed
    private const int DeadVertex = -2;  // in _head: the vertex is removed (an empty chain is NoSlot)

    private readonly bool _undirected;
    private readonly Lock _compaction = new();

    private Dictionary<TVertex, int> _ids;

    private TVertex[] _vertices;
    private int[] _head;
    private int[] _tail;
    private int _vertexCount;

    private TEdge[] _edges;
    private int[] _sources;
    private int[] _targets;
    private int[] _next;
    private int _edgeCount;

    private int _deadVertices;
    private int _deadEdges;
    private volatile bool _needsCompaction;
    private bool _sharesStorage;

    private int _version;
    private Topology<TVertex, TEdge>? _topology;

    public GraphStore(bool undirected, IEqualityComparer<TVertex>? comparer, int vertexCapacity = 0, int edgeCapacity = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(vertexCapacity);
        ArgumentOutOfRangeException.ThrowIfNegative(edgeCapacity);

        _undirected = undirected;
        _ids = new Dictionary<TVertex, int>(vertexCapacity, comparer ?? EqualityComparer<TVertex>.Default);
        _vertices = vertexCapacity == 0 ? [] : new TVertex[vertexCapacity];
        _head = vertexCapacity == 0 ? [] : new int[vertexCapacity];
        _tail = vertexCapacity == 0 ? [] : new int[vertexCapacity];
        _edges = edgeCapacity == 0 ? [] : new TEdge[edgeCapacity];
        _sources = edgeCapacity == 0 ? [] : new int[edgeCapacity];
        _targets = edgeCapacity == 0 ? [] : new int[edgeCapacity];
        _next = edgeCapacity == 0 ? [] : new int[SlotCount(edgeCapacity)];
    }

    public IEqualityComparer<TVertex> Comparer => _ids.Comparer;

    public bool IsUndirected => _undirected;

    public int VertexCount => _vertexCount - _deadVertices;

    public int EdgeCount => _edgeCount - _deadEdges;

    public IReadOnlyList<TVertex> Vertices
    {
        get
        {
            EnsureCompacted();
            return new ArrayView<TVertex>(_vertices, _vertexCount);
        }
    }

    public IReadOnlyList<TEdge> Edges
    {
        get
        {
            EnsureCompacted();
            return new ArrayView<TEdge>(_edges, _edgeCount);
        }
    }

    public bool ContainsVertex(TVertex vertex) => _ids.ContainsKey(vertex);

    public void EnsureCapacity(int vertexCapacity, int edgeCapacity)
    {
        if (vertexCapacity > _vertices.Length)
        {
            _ids.EnsureCapacity(vertexCapacity);
            GrowVertices(vertexCapacity);
        }

        if (edgeCapacity > _edges.Length)
        {
            GrowEdges(edgeCapacity);
        }
    }

    /// <summary>Adds a vertex if absent and returns its id.</summary>
    public int AddVertex(TVertex vertex, out bool added)
    {
        ref var id = ref CollectionsMarshal.GetValueRefOrAddDefault(_ids, vertex, out var exists);
        if (exists)
        {
            added = false;
            return id;
        }

        if (_vertexCount == _vertices.Length)
        {
            GrowVertices(_vertexCount + 1);
        }

        id = _vertexCount;
        _vertices[id] = vertex;
        _head[id] = NoSlot;
        _tail[id] = NoSlot;
        _vertexCount++;
        _version++;
        added = true;
        return id;
    }

    public void AddEdge(TEdge edge)
    {
        var source = AddVertex(edge.Source, out _);
        var target = AddVertex(edge.Target, out _);

        if (_edgeCount == _edges.Length)
        {
            GrowEdges(_edgeCount + 1);
        }

        var id = _edgeCount;
        _edges[id] = edge;
        _sources[id] = source;
        _targets[id] = target;
        LinkEdge(id);

        _edgeCount++;
        _version++;
    }

    /// <summary>Removes the first edge, in insertion order, that equals <paramref name="edge"/> by the edge type's own equality.</summary>
    /// <remarks>Only edges at <c>edge.Source</c> are searched, so this costs O(degree).</remarks>
    public bool RemoveEdge(TEdge edge)
    {
        if (!_ids.TryGetValue(edge.Source, out var source))
        {
            return false;
        }

        var shift = _undirected ? 1 : 0;
        for (var slot = _head[source]; slot != NoSlot; slot = _next[slot])
        {
            var id = slot >> shift;
            if (_sources[id] != Dead && EqualityComparer<TEdge>.Default.Equals(_edges[id], edge))
            {
                PrepareRemoval();
                KillEdge(id);
                return true;
            }
        }

        return false;
    }

    /// <summary>Removes every edge that matches <paramref name="match"/> and returns how many were removed.</summary>
    public int RemoveEdgeWhere(Predicate<TEdge> match)
    {
        var doomed = new List<int>();
        for (var id = 0; id < _edgeCount; id++)
        {
            if (_sources[id] != Dead && match(_edges[id]))
            {
                doomed.Add(id);
            }
        }

        if (doomed.Count > 0)
        {
            PrepareRemoval();
            foreach (var id in doomed)
            {
                KillEdge(id);
            }
        }

        return doomed.Count;
    }

    /// <summary>Removes <paramref name="vertex"/> and every edge that touches it.</summary>
    /// <remarks>O(degree) in an undirected store; a directed store keeps no incoming chains, so it scans all edges.</remarks>
    public bool RemoveVertex(TVertex vertex)
    {
        if (!_ids.TryGetValue(vertex, out var id))
        {
            return false;
        }

        PrepareRemoval();
        if (_undirected)
        {
            for (var slot = _head[id]; slot != NoSlot; slot = _next[slot])
            {
                if (_sources[slot >> 1] != Dead)
                {
                    KillEdge(slot >> 1);
                }
            }
        }
        else
        {
            for (var e = 0; e < _edgeCount; e++)
            {
                if (_sources[e] != Dead && (_sources[e] == id || _targets[e] == id))
                {
                    KillEdge(e);
                }
            }
        }

        KillVertex(id);
        return true;
    }

    /// <summary>Removes every vertex that matches <paramref name="match"/>, with its edges, and returns how many were removed.</summary>
    public int RemoveVertexWhere(Predicate<TVertex> match)
    {
        var doomed = new List<int>();
        for (var id = 0; id < _vertexCount; id++)
        {
            if (_head[id] != DeadVertex && match(_vertices[id]))
            {
                doomed.Add(id);
            }
        }

        if (doomed.Count == 0)
        {
            return 0;
        }

        PrepareRemoval();
        foreach (var id in doomed)
        {
            KillVertex(id);
        }

        for (var e = 0; e < _edgeCount; e++)
        {
            if (_sources[e] != Dead && (_head[_sources[e]] == DeadVertex || _head[_targets[e]] == DeadVertex))
            {
                KillEdge(e);
            }
        }

        return doomed.Count;
    }

    /// <summary>Edges at <paramref name="vertex"/> in insertion order: outgoing edges (directed) or incident edges (undirected).</summary>
    public IEnumerable<TEdge> EdgesAt(TVertex vertex)
    {
        EnsureCompacted();
        if (!_ids.TryGetValue(vertex, out var id) || _head[id] == NoSlot)
        {
            return [];
        }

        return EnumerateChain(_head[id], _version);
    }

    /// <summary>Returns the compressed-sparse-row topology for the current version, building it if needed.</summary>
    public Topology<TVertex, TEdge> GetTopology()
    {
        EnsureCompacted();
        var topology = Volatile.Read(ref _topology);
        if (topology is not null && topology.Version == _version)
        {
            return topology;
        }

        topology = Topology<TVertex, TEdge>.FromStore(
            _ids, _vertices, _vertexCount, _edges, _sources, _targets, _edgeCount, _undirected, _version);
        _sharesStorage = true;
        Volatile.Write(ref _topology, topology);
        return topology;
    }

    /// <summary>Copies what a handed-out topology shares before it is changed, and invalidates enumerators.</summary>
    private void PrepareRemoval()
    {
        if (_sharesStorage)
        {
            _ids = new Dictionary<TVertex, int>(_ids, _ids.Comparer);
            _sources = (int[])_sources.Clone();
            _sharesStorage = false;
        }

        _version++;
        _needsCompaction = true;
    }

    private void KillEdge(int id)
    {
        _sources[id] = Dead;
        _deadEdges++;
    }

    private void KillVertex(int id)
    {
        _ids.Remove(_vertices[id]);
        _head[id] = DeadVertex; // the chain is discarded by compaction; the caller kills its edges
        _deadVertices++;
    }

    private void EnsureCompacted()
    {
        if (!_needsCompaction)
        {
            return;
        }

        lock (_compaction)
        {
            if (_needsCompaction)
            {
                Compact();
                _needsCompaction = false;
            }
        }
    }

    /// <summary>Drops dead vertices and edges into new arrays, keeping insertion order, and relinks the chains.</summary>
    private void Compact()
    {
        var vertexMap = new int[_vertexCount];
        var vertexCount = 0;
        var vertices = new TVertex[Math.Max(VertexCount, 4)];
        for (var v = 0; v < _vertexCount; v++)
        {
            if (_head[v] == DeadVertex)
            {
                vertexMap[v] = Dead;
                continue;
            }

            vertexMap[v] = vertexCount;
            vertices[vertexCount] = _vertices[v];
            if (_deadVertices > 0)
            {
                CollectionsMarshal.GetValueRefOrNullRef(_ids, _vertices[v]) = vertexCount;
            }

            vertexCount++;
        }

        var edgeCapacity = Math.Max(EdgeCount, 4);
        var edges = new TEdge[edgeCapacity];
        var sources = new int[edgeCapacity];
        var targets = new int[edgeCapacity];
        var edgeCount = 0;
        for (var e = 0; e < _edgeCount; e++)
        {
            if (_sources[e] == Dead)
            {
                continue;
            }

            edges[edgeCount] = _edges[e];
            sources[edgeCount] = vertexMap[_sources[e]];
            targets[edgeCount] = vertexMap[_targets[e]];
            edgeCount++;
        }

        _vertices = vertices;
        _vertexCount = vertexCount;
        _head = new int[vertices.Length];
        _tail = new int[vertices.Length];
        Array.Fill(_head, NoSlot, 0, vertexCount);
        Array.Fill(_tail, NoSlot, 0, vertexCount);
        _edges = edges;
        _sources = sources;
        _targets = targets;
        _edgeCount = edgeCount;
        _next = new int[SlotCount(edgeCapacity)];
        for (var e = 0; e < edgeCount; e++)
        {
            LinkEdge(e);
        }

        _deadVertices = 0;
        _deadEdges = 0;
    }

    private IEnumerable<TEdge> EnumerateChain(int slot, int version)
    {
        var shift = _undirected ? 1 : 0;
        while (slot != NoSlot)
        {
            if (version != _version)
            {
                throw new InvalidOperationException("The graph was modified; enumeration operation may not execute.");
            }

            yield return _edges[slot >> shift];
            slot = _next[slot];
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void LinkEdge(int id)
    {
        var source = _sources[id];
        var target = _targets[id];
        if (_undirected)
        {
            Link(source, 2 * id);
            if (source != target)
            {
                Link(target, (2 * id) + 1);
            }
        }
        else
        {
            Link(source, id);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Link(int vertex, int slot)
    {
        _next[slot] = NoSlot;
        if (_tail[vertex] == NoSlot)
        {
            _head[vertex] = slot;
        }
        else
        {
            _next[_tail[vertex]] = slot;
        }

        _tail[vertex] = slot;
    }

    private int SlotCount(int edgeCapacity) => _undirected ? 2 * edgeCapacity : edgeCapacity;

    private void GrowVertices(int minimum)
    {
        var capacity = NextCapacity(_vertices.Length, minimum);
        Array.Resize(ref _vertices, capacity);
        Array.Resize(ref _head, capacity);
        Array.Resize(ref _tail, capacity);
    }

    private void GrowEdges(int minimum)
    {
        var capacity = NextCapacity(_edges.Length, minimum);
        Array.Resize(ref _edges, capacity);
        Array.Resize(ref _sources, capacity);
        Array.Resize(ref _targets, capacity);
        Array.Resize(ref _next, SlotCount(capacity));
    }

    private static int NextCapacity(int current, int minimum)
    {
        var doubled = current == 0 ? 4 : (int)Math.Min((long)current * 2, Array.MaxLength);
        return Math.Max(doubled, minimum);
    }
}
