using System.Numerics;
using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.Algorithms.SpanningTrees;

/// <summary>
/// The result of a minimum spanning forest computation: one minimum spanning tree per connected component.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
/// <typeparam name="TCost">The edge weight type.</typeparam>
public sealed class MinimumSpanningForestResult<TVertex, TEdge, TCost>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
    where TCost : struct, INumber<TCost>
{
    internal MinimumSpanningForestResult(IReadOnlyList<TEdge> edges, TCost totalWeight, int componentCount, int vertexCount)
    {
        Edges = ReadOnlyResults.List(edges);
        TotalWeight = totalWeight;
        ComponentCount = componentCount;
        VertexCount = vertexCount;
    }

    /// <summary>Gets the chosen edges, in the order the algorithm selected them.</summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <summary>Gets the sum of the weights of <see cref="Edges"/>.</summary>
    public TCost TotalWeight { get; }

    /// <summary>Gets the number of connected components in the graph, isolated vertices included.</summary>
    public int ComponentCount { get; }

    /// <summary>Gets the number of vertices in the graph.</summary>
    public int VertexCount { get; }

    /// <summary>Gets a value indicating whether the graph is connected, so the forest is a single spanning tree.</summary>
    public bool IsSpanningTree => ComponentCount <= 1;

    /// <summary>
    /// Checks this forest against <paramref name="graph"/> and proves it a minimum spanning forest, in O(E log V).
    /// </summary>
    /// <remarks>
    /// It checks that the edges are graph edges that form a forest, that the forest spans every component of the
    /// graph (no graph edge joins two of its trees), and the cycle property: every graph edge weighs at least as much
    /// as each forest edge on the forest path between its endpoints. A violation of the cycle property names the
    /// lighter non-forest edge and the forest edge it should replace. The claim is
    /// <see cref="CertificateClaim.Optimal"/>.
    /// </remarks>
    /// <param name="graph">The graph to check against.</param>
    /// <param name="weight">Gets the weight of an edge; use the selector the algorithm used.</param>
    /// <param name="tolerance">The relative tolerance for floating-point weights; integer and decimal weights compare exactly.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> or <paramref name="weight"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="graph"/> does not contain a vertex of this result.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or not finite.</exception>
    public VerificationResult<TVertex, TEdge> Verify(IReadOnlyUndirectedGraph<TVertex, TEdge> graph, Func<TEdge, TCost> weight, double tolerance = CostTolerance.Default) =>
        SpanningForestChecker.Check(this, CheckGraph<TVertex, TEdge>.Of(graph), weight, tolerance);
}
