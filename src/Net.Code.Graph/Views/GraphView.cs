using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Keeps the topology of a view in step with the graph it reads: rebuilt only when the graph's own topology changes.
/// </summary>
internal sealed class ViewTopology<TVertex, TSourceEdge, TEdge>(
    Func<Topology<TVertex, TSourceEdge>> source,
    Func<Topology<TVertex, TSourceEdge>, Topology<TVertex, TEdge>> project)
    where TVertex : notnull
    where TSourceEdge : IEdge<TVertex>
    where TEdge : IEdge<TVertex>
{
    private Snapshot? _cache;

    public Topology<TVertex, TEdge> Get()
    {
        var current = source();
        var cache = Volatile.Read(ref _cache);
        if (cache is not null && ReferenceEquals(cache.Source, current))
        {
            return cache.View;
        }

        var view = project(current);
        Volatile.Write(ref _cache, new Snapshot(current, view));
        return view;
    }

    public static IReadOnlyList<TVertex> VerticesOf(Topology<TVertex, TEdge> topology) =>
        new ArrayView<TVertex>(topology.Vertices, topology.VertexCount);

    public static IReadOnlyList<TEdge> EdgesOf(Topology<TVertex, TEdge> topology) =>
        new ArrayView<TEdge>(topology.Edges, topology.EdgeCount);

    /// <summary>The edges in the adjacency of <paramref name="vertex"/>, in edge insertion order.</summary>
    public static IEnumerable<TEdge> Adjacent(Topology<TVertex, TEdge> topology, Topology<TVertex, TEdge>.ReverseAdjacency adjacency, TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        if (!topology.TryGetId(vertex, out var id))
        {
            return [];
        }

        return Slice(topology.Edges, adjacency.EdgeIds, adjacency.Offsets[id], adjacency.Offsets[id + 1]);
    }

    private sealed record Snapshot(Topology<TVertex, TSourceEdge> Source, Topology<TVertex, TEdge> View);

    private static IEnumerable<TEdge> Slice(TEdge[] edges, int[] edgeIds, int start, int end)
    {
        for (var slot = start; slot < end; slot++)
        {
            yield return edges[edgeIds[slot]];
        }
    }
}
