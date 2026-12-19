using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Structure-analysis algorithms for undirected graphs.
/// </summary>
public static class UndirectedStructureAnalysisExtensions
{
    /// <summary>
    /// Finds the connected components: maximal groups of vertices joined by a path.
    /// </summary>
    /// <remarks>
    /// Components are ordered by their first vertex in insertion order; vertices inside a component are in breadth-first
    /// order. An isolated vertex is a component of its own. Runs in O(|V| + |E|).
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>The components.</returns>
    public static ConnectedComponentsResult<TVertex> ConnectedComponents<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (componentOf, components) = StructureCore.ConnectedComponents(topology);
        return StructureAnalysisExtensions.ToResult(topology, componentOf, components);
    }

    /// <summary>
    /// Tests whether the graph is bipartite: whether its vertices split into two sides so that every edge joins the
    /// two sides. Runs in O(|V| + |E|).
    /// </summary>
    /// <remarks>
    /// Each connected component is colored breadth-first from its first vertex in insertion order, which goes to the
    /// left side, so the sides are the same on every run and both list vertices in insertion order. When an edge joins
    /// two vertices of the same side, the search stops and reports the odd cycle that edge closes (a self-loop is an
    /// odd cycle of one vertex); the result can be checked with
    /// <see cref="BipartitionResult{TVertex}.Verify{TEdge}(IReadOnlyUndirectedGraph{TVertex, TEdge})"/>.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>The two sides, or an odd cycle.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> is <see langword="null"/>.</exception>
    public static BipartitionResult<TVertex> Bipartition<TVertex, TEdge>(this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (side, oddCycle) = BipartitionCore.TwoColor(topology);
        if (oddCycle is not null)
        {
            return new BipartitionResult<TVertex>(false, [], [], StructureCore.ToVertices(topology, oddCycle, oddCycle.Length));
        }

        var left = new List<TVertex>();
        var right = new List<TVertex>();
        for (var v = 0; v < topology.VertexCount; v++)
        {
            (side[v] == 0 ? left : right).Add(topology.Vertices[v]);
        }

        return new BipartitionResult<TVertex>(true, left, right, []);
    }

    /// <summary>
    /// Computes articulation points and bridges in an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Connectivity analysis result.</returns>
    public static UndirectedConnectivityResult<TVertex, TEdge> AnalyzeConnectivity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (isArticulation, isBridge) = ConnectivityCore.Analyze(topology);

        var articulationPoints = new List<TVertex>();
        for (var v = 0; v < topology.VertexCount; v++)
        {
            if (isArticulation[v])
            {
                articulationPoints.Add(topology.Vertices[v]);
            }
        }

        var bridges = new List<TEdge>();
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            if (isBridge[e])
            {
                bridges.Add(topology.Edges[e]);
            }
        }

        return new UndirectedConnectivityResult<TVertex, TEdge>(articulationPoints, bridges);
    }

    /// <summary>
    /// Computes articulation points (cut vertices) in an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Articulation points.</returns>
    public static IReadOnlyList<TVertex> ArticulationPoints<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.AnalyzeConnectivity().ArticulationPoints;

    /// <summary>
    /// Computes bridge edges (cut edges) in an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Bridge edges.</returns>
    public static IReadOnlyList<TEdge> Bridges<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.AnalyzeConnectivity().Bridges;

    /// <summary>
    /// Computes Eulerian path/circuit existence and constructs a traversal when available.
    /// </summary>
    /// <remarks>
    /// The traversal starts at the first odd-degree vertex in insertion order, or at the first vertex with an edge when
    /// every degree is even, and always continues along the first unused edge in insertion order (Hierholzer's
    /// algorithm, without recursion). A graph without edges has a trivial traversal: its first vertex, if any, and no
    /// edges. Runs in O(|V| + |E|).
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Eulerian traversal analysis result.</returns>
    public static EulerianTraversalResult<TVertex, TEdge> EulerianTraversal<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var traversal = EulerianCore.Analyze(topology);
        var vertexPath = StructureCore.ToVertices(topology, traversal.VertexIds, traversal.VertexIds.Length);
        var edgePath = new TEdge[traversal.EdgeIds.Length];
        for (var i = 0; i < edgePath.Length; i++)
        {
            edgePath[i] = topology.Edges[traversal.EdgeIds[i]];
        }

        return new EulerianTraversalResult<TVertex, TEdge>(traversal.HasPath, traversal.HasCircuit, vertexPath, edgePath);
    }

    /// <summary>
    /// Determines whether an undirected graph has an Eulerian path.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns><see langword="true"/> when an Eulerian path exists.</returns>
    public static bool HasEulerianPath<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.EulerianTraversal().HasEulerianPath;

    /// <summary>
    /// Determines whether an undirected graph has an Eulerian circuit.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns><see langword="true"/> when an Eulerian circuit exists.</returns>
    public static bool HasEulerianCircuit<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.EulerianTraversal().HasEulerianCircuit;
}
