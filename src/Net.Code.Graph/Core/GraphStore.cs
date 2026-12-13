using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Core;

/// <summary>
/// Append-only, id-indexed storage shared by the mutable graph types.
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
/// </remarks>
internal sealed class GraphStore<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private const int NoSlot = -1;

    private readonly Dictionary<TVertex, int> _ids;
    private readonly bool _undirected;

    private TVertex[] _vertices;
    private int[] _head;
    private int[] _tail;
    private int _vertexCount;

    private TEdge[] _edges;
    private int[] _sources;
    private int[] _targets;
    private int[] _next;
    private int _edgeCount;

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

    public int VertexCount => _vertexCount;

    public int EdgeCount => _edgeCount;

    public IReadOnlyList<TVertex> Vertices => new ArrayView<TVertex>(_vertices, _vertexCount);

    public IReadOnlyList<TEdge> Edges => new ArrayView<TEdge>(_edges, _edgeCount);

    public bool ContainsVertex(TVertex vertex) => _ids.ContainsKey(vertex);

    public bool TryGetId(TVertex vertex, out int id) => _ids.TryGetValue(vertex, out id);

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

        _edgeCount++;
        _version++;
    }

    /// <summary>Edges at <paramref name="vertex"/> in insertion order: outgoing edges (directed) or incident edges (undirected).</summary>
    public IEnumerable<TEdge> EdgesAt(TVertex vertex)
    {
        if (!_ids.TryGetValue(vertex, out var id) || _head[id] == NoSlot)
        {
            return [];
        }

        return EnumerateChain(_head[id], _version);
    }

    /// <summary>Returns the compressed-sparse-row topology for the current version, building it if needed.</summary>
    public Topology<TVertex, TEdge> GetTopology()
    {
        var topology = Volatile.Read(ref _topology);
        if (topology is not null && topology.Version == _version)
        {
            return topology;
        }

        topology = Topology<TVertex, TEdge>.FromStore(
            _ids, _vertices, _vertexCount, _edges, _sources, _targets, _edgeCount, _undirected, _version);
        Volatile.Write(ref _topology, topology);
        return topology;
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
