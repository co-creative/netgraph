using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Connected components that follow edge additions: a disjoint-set (union-find) structure over vertices.
/// </summary>
/// <remarks>
/// Adding an edge joins the components of its endpoints, and the structure answers whether two vertices are connected
/// at any time, without running a search. Edges are taken as undirected, so on a directed graph the components are
/// the weakly connected ones. Edges cannot be removed. The structure is separate from any graph: it does not see
/// changes made to a graph after it was created from it. Union by size and path halving make every operation take
/// O(α(V)) amortized time, where α is the inverse Ackermann function, which is at most 4 for any graph that fits in
/// memory. The structure is not thread-safe.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class IncrementalConnectedComponents<TVertex>
    where TVertex : notnull
{
    private readonly Dictionary<TVertex, int> _ids;
    private int[] _parent = new int[4];
    private int[] _size = new int[4];

    /// <summary>
    /// Initializes a new instance of the <see cref="IncrementalConnectedComponents{TVertex}"/> class without vertices.
    /// </summary>
    /// <param name="vertexComparer">Comparer that defines vertex identity; defaults to <see cref="EqualityComparer{T}.Default"/>.</param>
    public IncrementalConnectedComponents(IEqualityComparer<TVertex>? vertexComparer = null)
    {
        _ids = new Dictionary<TVertex, int>(vertexComparer);
    }

    /// <summary>
    /// Gets the comparer that defines vertex identity.
    /// </summary>
    public IEqualityComparer<TVertex> VertexComparer => _ids.Comparer;

    /// <summary>
    /// Gets the number of vertices.
    /// </summary>
    public int VertexCount => _ids.Count;

    /// <summary>
    /// Gets the number of components. Every vertex without edges is a component of its own.
    /// </summary>
    public int ComponentCount { get; private set; }

    /// <summary>
    /// Determines whether a vertex has been added.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns><see langword="true"/> when the vertex has been added; otherwise <see langword="false"/>.</returns>
    public bool ContainsVertex(TVertex vertex)
    {
        Guard.NotNull(vertex);
        return _ids.ContainsKey(vertex);
    }

    /// <summary>
    /// Adds a vertex as a component of its own, unless it is already there.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns><see langword="true"/> when the vertex is new; otherwise <see langword="false"/>.</returns>
    public bool AddVertex(TVertex vertex)
    {
        Guard.NotNull(vertex);
        if (_ids.ContainsKey(vertex))
        {
            return false;
        }

        Id(vertex);
        return true;
    }

    /// <summary>
    /// Adds an edge, adding its endpoints first when they are new, and joins their components.
    /// </summary>
    /// <param name="source">One endpoint.</param>
    /// <param name="target">The other endpoint.</param>
    /// <returns><see langword="true"/> when the edge joined two components; <see langword="false"/> when its endpoints were already connected.</returns>
    public bool AddEdge(TVertex source, TVertex target)
    {
        Guard.NotNull(source);
        Guard.NotNull(target);
        var a = Find(Id(source));
        var b = Find(Id(target));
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
        ComponentCount--;
        return true;
    }

    /// <summary>
    /// Adds an edge, adding its endpoints first when they are new, and joins their components.
    /// </summary>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="edge">The edge.</param>
    /// <returns><see langword="true"/> when the edge joined two components; <see langword="false"/> when its endpoints were already connected.</returns>
    public bool AddEdge<TEdge>(TEdge edge)
        where TEdge : IEdge<TVertex>
    {
        Guard.NotNull(edge);
        return AddEdge(edge.Source, edge.Target);
    }

    /// <summary>
    /// Determines whether two vertices are in the same component.
    /// </summary>
    /// <param name="first">A vertex.</param>
    /// <param name="second">Another vertex.</param>
    /// <returns><see langword="true"/> when a path of added edges joins the two vertices; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException">A vertex has not been added.</exception>
    public bool AreConnected(TVertex first, TVertex second) =>
        Find(RequiredId(first, nameof(first))) == Find(RequiredId(second, nameof(second)));

    /// <summary>
    /// Gets the number of vertices in the component of a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>The size of its component, at least 1.</returns>
    /// <exception cref="ArgumentException">The vertex has not been added.</exception>
    public int GetComponentSize(TVertex vertex) => _size[Find(RequiredId(vertex, nameof(vertex)))];

    private int RequiredId(TVertex vertex, string parameterName)
    {
        Guard.NotNull(vertex, parameterName);
        return _ids.TryGetValue(vertex, out var id)
            ? id
            : throw new ArgumentException("The vertex has not been added.", parameterName);
    }

    private int Id(TVertex vertex)
    {
        if (!_ids.TryGetValue(vertex, out var id))
        {
            id = _ids.Count;
            if (id == _parent.Length)
            {
                Array.Resize(ref _parent, id * 2);
                Array.Resize(ref _size, id * 2);
            }

            _ids.Add(vertex, id);
            _parent[id] = id;
            _size[id] = 1;
            ComponentCount++;
        }

        return id;
    }

    private int Find(int id)
    {
        while (_parent[id] != id)
        {
            _parent[id] = _parent[_parent[id]];
            id = _parent[id];
        }

        return id;
    }
}
