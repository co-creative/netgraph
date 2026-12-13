using System.Collections.ObjectModel;

namespace Net.Code.Graph.Algorithms.Isomorphism;

/// <summary>
/// Result of an isomorphism test between two graphs: whether they are isomorphic, and if so one vertex mapping.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class IsomorphismResult<TVertex>
    where TVertex : notnull
{
    internal IsomorphismResult(IReadOnlyDictionary<TVertex, TVertex>? mapping)
    {
        IsIsomorphic = mapping is not null;
        Mapping = mapping ?? ReadOnlyDictionary<TVertex, TVertex>.Empty;
    }

    /// <summary>
    /// Gets a value indicating whether the two graphs are isomorphic.
    /// </summary>
    public bool IsIsomorphic { get; }

    /// <summary>
    /// Gets the mapping from each vertex of the first graph to a vertex of the second graph, keyed in the first
    /// graph's vertex insertion order. The mapping is a bijection that carries every edge of the first graph onto an
    /// edge of the second, with equal multiplicity. Empty when the graphs are not isomorphic.
    /// </summary>
    public IReadOnlyDictionary<TVertex, TVertex> Mapping { get; }
}
