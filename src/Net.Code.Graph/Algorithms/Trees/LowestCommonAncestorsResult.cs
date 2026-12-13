namespace Net.Code.Graph.Algorithms.Trees;

/// <summary>
/// The lowest common ancestors of pairs of vertices in a rooted tree.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class LowestCommonAncestorsResult<TVertex>
    where TVertex : notnull
{
    private readonly TVertex[] _first;
    private readonly TVertex[] _second;
    private readonly TVertex[] _ancestors;
    private readonly bool[] _found;
    private readonly Func<TVertex, TVertex, int> _pairIndex;

    internal LowestCommonAncestorsResult(
        TVertex root,
        TVertex[] first, TVertex[] second, TVertex[] ancestors, bool[] found, Func<TVertex, TVertex, int> pairIndex)
    {
        Root = root;
        _first = first;
        _second = second;
        _ancestors = ancestors;
        _found = found;
        _pairIndex = pairIndex;
    }

    /// <summary>
    /// Gets the root of the tree.
    /// </summary>
    public TVertex Root { get; }

    /// <summary>
    /// Gets the number of pairs that were asked about.
    /// </summary>
    public int Count => _ancestors.Length;

    /// <summary>
    /// Tries to get the lowest common ancestor of the pair at a position in the list of pairs that was asked about.
    /// </summary>
    /// <param name="pairIndex">The position of the pair.</param>
    /// <param name="ancestor">The lowest common ancestor, when both vertices of the pair are in the tree.</param>
    /// <returns><see langword="true"/> when both vertices are in the tree below the root; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pairIndex"/> is negative or not less than <see cref="Count"/>.</exception>
    public bool TryGetAncestor(int pairIndex, out TVertex ancestor)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pairIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(pairIndex, Count);
        ancestor = _ancestors[pairIndex];
        return _found[pairIndex];
    }

    /// <summary>
    /// Tries to get the lowest common ancestor of two vertices that were asked about as a pair, in either order.
    /// </summary>
    /// <param name="first">One vertex of the pair.</param>
    /// <param name="second">The other vertex of the pair.</param>
    /// <param name="ancestor">The lowest common ancestor, when both vertices are in the tree.</param>
    /// <returns>
    /// <see langword="true"/> when the pair was asked about and both vertices are in the tree below the root;
    /// otherwise <see langword="false"/>.
    /// </returns>
    public bool TryGetAncestor(TVertex first, TVertex second, out TVertex ancestor)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        var index = _pairIndex(first, second);
        if (index < 0)
        {
            ancestor = default!;
            return false;
        }

        return TryGetAncestor(index, out ancestor);
    }

    /// <summary>
    /// Gets the pair at a position in the list of pairs that was asked about.
    /// </summary>
    /// <param name="pairIndex">The position of the pair.</param>
    /// <returns>The two vertices of the pair.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pairIndex"/> is negative or not less than <see cref="Count"/>.</exception>
    public (TVertex First, TVertex Second) GetPair(int pairIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pairIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(pairIndex, Count);
        return (_first[pairIndex], _second[pairIndex]);
    }
}
