using System.Numerics;
using Net.Code.Graph.Algorithms;

namespace Net.Code.Graph;

/// <summary>
/// Outcome of an implicit-graph search (<see cref="Search"/>): costs and paths for every settled node, and the
/// target when one was reached.
/// </summary>
/// <remarks>
/// Only settled nodes are reported; their cost is final. When the search stopped at a target, nodes that were
/// discovered but not yet settled are unknown.
/// </remarks>
/// <typeparam name="TNode">The node type.</typeparam>
/// <typeparam name="TCost">The cost type.</typeparam>
public sealed class SearchResult<TNode, TCost>
    where TNode : notnull
    where TCost : struct, INumber<TCost>
{
    private readonly Func<TNode, int> _slotOf;
    private readonly TNode[] _nodes;
    private readonly TCost[] _cost;
    private readonly int[] _parent;
    private readonly bool[] _settled;
    private readonly int _startSlot;
    private readonly int _targetSlot;
    private IReadOnlyList<TNode>? _path;

    internal SearchResult(
        Func<TNode, int> slotOf,
        TNode[] nodes,
        TCost[] cost,
        int[] parent,
        bool[] settled,
        int startSlot,
        int targetSlot,
        int settledCount)
    {
        _slotOf = slotOf;
        _nodes = nodes;
        _cost = cost;
        _parent = parent;
        _settled = settled;
        _startSlot = startSlot;
        _targetSlot = targetSlot;
        SettledCount = settledCount;
    }

    /// <summary>Gets the start node.</summary>
    public TNode Start => _nodes[_startSlot];

    /// <summary>Gets a value indicating whether a target was reached.</summary>
    public bool Found => _targetSlot >= 0;

    /// <summary>Gets the target node that was reached (useful with a target predicate).</summary>
    /// <exception cref="InvalidOperationException">No target was reached.</exception>
    public TNode Target => Found ? _nodes[_targetSlot] : throw NotFound();

    /// <summary>Gets the cost of the path to <see cref="Target"/>.</summary>
    /// <exception cref="InvalidOperationException">No target was reached.</exception>
    public TCost Cost => Found ? _cost[_targetSlot] : throw NotFound();

    /// <summary>Gets the path from <see cref="Start"/> to <see cref="Target"/>, both included.</summary>
    /// <exception cref="InvalidOperationException">No target was reached.</exception>
    public IReadOnlyList<TNode> Path => Found ? _path ??= ReadOnlyResults.List(BuildPath(_targetSlot)) : throw NotFound();

    /// <summary>Gets the number of settled nodes: how much of the graph the search explored.</summary>
    public int SettledCount { get; }

    /// <summary>Gets the cost of the cheapest path to <paramref name="node"/>.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The cost, or <see langword="null"/> when the node was not settled.</returns>
    public TCost? CostTo(TNode node) => TryGetSlot(node, out var slot) ? _cost[slot] : null;

    /// <summary>Gets the cost of the cheapest path to <paramref name="node"/>.</summary>
    /// <param name="node">The node.</param>
    /// <param name="cost">The cost, when the node was settled.</param>
    /// <returns><see langword="true"/> when the node was settled.</returns>
    public bool TryGetCost(TNode node, out TCost cost)
    {
        if (TryGetSlot(node, out var slot))
        {
            cost = _cost[slot];
            return true;
        }

        cost = default;
        return false;
    }

    /// <summary>Determines whether the search settled <paramref name="node"/>.</summary>
    /// <param name="node">The node.</param>
    /// <returns><see langword="true"/> when the node was settled.</returns>
    public bool Reached(TNode node) => TryGetSlot(node, out _);

    /// <summary>Gets a cheapest path from <see cref="Start"/> to <paramref name="node"/>, both included.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The path, or <see langword="null"/> when the node was not settled.</returns>
    public IReadOnlyList<TNode>? PathTo(TNode node) => TryGetSlot(node, out var slot) ? ReadOnlyResults.List(BuildPath(slot)) : null;

    /// <summary>Enumerates every settled node with its cost.</summary>
    /// <returns>The settled nodes, in no particular order.</returns>
    public IEnumerable<(TNode Node, TCost Cost)> Settled()
    {
        for (var slot = 0; slot < _settled.Length; slot++)
        {
            if (_settled[slot])
            {
                yield return (_nodes[slot], _cost[slot]);
            }
        }
    }

    private bool TryGetSlot(TNode node, out int slot)
    {
        ArgumentNullException.ThrowIfNull(node);
        slot = _slotOf(node);
        return slot >= 0 && _settled[slot];
    }

    private TNode[] BuildPath(int slot)
    {
        var count = 1;
        for (var s = slot; s != _startSlot; s = _parent[s])
        {
            count++;
        }

        var path = new TNode[count];
        for (int s = slot, i = count - 1; i >= 0; s = _parent[s], i--)
        {
            path[i] = _nodes[s];
        }

        return path;
    }

    private static InvalidOperationException NotFound() => new("The search did not reach a target.");
}
