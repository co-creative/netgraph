namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>
/// What a verified certificate proves about an algorithm's answer.
/// </summary>
public enum CertificateClaim
{
    /// <summary>
    /// The answer is the best possible, or the order or partition it reports is correct: shortest distances, a
    /// maximum flow, a minimum spanning forest, a topological order, the components, a maximum matching.
    /// </summary>
    Optimal,

    /// <summary>
    /// The answer satisfies the problem's constraints, with no claim that it is the best one, for example a proper
    /// coloring or a matching without a vertex cover.
    /// </summary>
    Feasible,

    /// <summary>
    /// A "no" or "impossible" answer comes with evidence: a negative cycle, a directed cycle, an odd cycle, or a
    /// mapping that shows two graphs are isomorphic.
    /// </summary>
    Witnessed,

    /// <summary>
    /// The answer has no short proof (for example "not isomorphic"). Such a result is never reported as valid.
    /// </summary>
    Unverifiable,
}
