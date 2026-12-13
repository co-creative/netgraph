using System.Numerics;

namespace Net.Code.Graph.Core;

/// <summary>
/// A flow network with its residual capacities in compressed-sparse-row form, for repeated maximum-flow searches.
/// </summary>
/// <remarks>
/// Arcs come in pairs: arc <c>2k</c> is the <c>k</c>-th arc passed to the constructor, and arc <c>2k + 1</c> is its
/// reverse, with no capacity of its own. Every vertex lists its arcs in arc order, so the reverse of an arc into a
/// vertex sits among that vertex's arcs where the arc was added.
/// </remarks>
/// <typeparam name="TCapacity">The capacity type.</typeparam>
internal sealed class ResidualNetwork<TCapacity>
    where TCapacity : struct, INumber<TCapacity>
{
    private readonly int[] _offsets;
    private readonly int[] _arcs;
    private readonly int[] _to;
    private readonly TCapacity[] _initial;
    private readonly TCapacity[] _capacity;
    private readonly int[] _parentArc;
    private readonly int[] _queue;
    private readonly int[] _seen;
    private int _stamp;

    public ResidualNetwork(int vertexCount, ReadOnlySpan<int> from, ReadOnlySpan<int> to, ReadOnlySpan<TCapacity> capacity)
    {
        var arcCount = 2 * from.Length;
        _to = new int[arcCount];
        _initial = new TCapacity[arcCount];
        var tail = new int[arcCount];
        for (var k = 0; k < from.Length; k++)
        {
            tail[2 * k] = from[k];
            _to[2 * k] = to[k];
            _initial[2 * k] = capacity[k];
            tail[(2 * k) + 1] = to[k];
            _to[(2 * k) + 1] = from[k];
        }

        _offsets = new int[vertexCount + 1];
        foreach (var vertex in tail)
        {
            _offsets[vertex + 1]++;
        }

        for (var v = 0; v < vertexCount; v++)
        {
            _offsets[v + 1] += _offsets[v];
        }

        _arcs = new int[arcCount];
        var fill = _offsets.AsSpan(0, vertexCount).ToArray();
        for (var arc = 0; arc < arcCount; arc++)
        {
            _arcs[fill[tail[arc]]++] = arc;
        }

        _capacity = (TCapacity[])_initial.Clone();
        _parentArc = new int[vertexCount];
        _queue = new int[vertexCount];
        _seen = new int[vertexCount];
    }

    /// <summary>The residual capacity of an arc.</summary>
    public TCapacity Residual(int arc) => _capacity[arc];

    /// <summary>Whether the last <see cref="ReachableFrom"/> or augmenting search reached <paramref name="vertex"/>.</summary>
    public bool WasReached(int vertex) => _seen[vertex] == _stamp;

    /// <summary>Removes all flow.</summary>
    public void Reset() => _initial.CopyTo(_capacity, 0);

    /// <summary>
    /// Edmonds-Karp: augments along shortest residual paths until none is left or the flow reaches
    /// <paramref name="limit"/>. Each search is breadth-first in arc order and stops as soon as it reaches the sink.
    /// </summary>
    /// <returns>The flow added by this call.</returns>
    public TCapacity MaxFlow(int source, int sink, TCapacity limit, CancellationToken cancellationToken)
    {
        var flow = TCapacity.Zero;
        while (flow < limit)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!TryFindPath(source, sink))
            {
                break;
            }

            var bottleneck = _capacity[_parentArc[sink]];
            for (var v = _to[_parentArc[sink] ^ 1]; v != source; v = _to[_parentArc[v] ^ 1])
            {
                bottleneck = TCapacity.Min(bottleneck, _capacity[_parentArc[v]]);
            }

            for (var v = sink; v != source; v = _to[_parentArc[v] ^ 1])
            {
                _capacity[_parentArc[v]] -= bottleneck;
                _capacity[_parentArc[v] ^ 1] += bottleneck;
            }

            flow += bottleneck;
        }

        return flow;
    }

    /// <summary>Breadth-first search over arcs with residual capacity, in arc order.</summary>
    /// <param name="source">The start vertex.</param>
    /// <param name="order">Receives the reached vertices in discovery order.</param>
    /// <returns>The number of reached vertices.</returns>
    public int ReachableFrom(int source, int[] order)
    {
        _stamp++;
        int head = 0, tail = 0;
        _seen[source] = _stamp;
        order[tail++] = source;
        while (head < tail)
        {
            var u = order[head++];
            for (var slot = _offsets[u]; slot < _offsets[u + 1]; slot++)
            {
                var arc = _arcs[slot];
                if (_capacity[arc] > TCapacity.Zero && _seen[_to[arc]] != _stamp)
                {
                    _seen[_to[arc]] = _stamp;
                    order[tail++] = _to[arc];
                }
            }
        }

        return tail;
    }

    private bool TryFindPath(int source, int sink)
    {
        _stamp++;
        int head = 0, tail = 0;
        _seen[source] = _stamp;
        _queue[tail++] = source;
        while (head < tail && _seen[sink] != _stamp)
        {
            var u = _queue[head++];
            for (var slot = _offsets[u]; slot < _offsets[u + 1]; slot++)
            {
                var arc = _arcs[slot];
                var v = _to[arc];
                if (_capacity[arc] <= TCapacity.Zero || _seen[v] == _stamp)
                {
                    continue;
                }

                _seen[v] = _stamp;
                _parentArc[v] = arc;
                _queue[tail++] = v;
                if (v == sink)
                {
                    break;
                }
            }
        }

        return _seen[sink] == _stamp;
    }
}
