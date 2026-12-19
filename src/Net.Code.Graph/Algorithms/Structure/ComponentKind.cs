namespace Net.Code.Graph.Algorithms.Structure;

/// <summary>
/// Which kind of connected components of a directed graph a result holds, for
/// <see cref="ConnectedComponentsResult{TVertex}.Verify{TEdge}(IReadOnlyDirectedGraph{TVertex, TEdge}, ComponentKind)"/>.
/// </summary>
public enum ComponentKind
{
    /// <summary>Weakly connected components: connected when edge directions are ignored.</summary>
    Weak,

    /// <summary>Strongly connected components: every vertex reaches every other along edge directions.</summary>
    Strong,
}
