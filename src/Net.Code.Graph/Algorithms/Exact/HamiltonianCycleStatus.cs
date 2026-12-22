namespace Net.Code.Graph.Algorithms.Exact;

/// <summary>
/// What a search for a Hamiltonian cycle found out.
/// </summary>
public enum HamiltonianCycleStatus
{
    /// <summary>
    /// A limit stopped the search before it found a cycle or ruled one out.
    /// </summary>
    Undecided,

    /// <summary>
    /// The graph has a Hamiltonian cycle, and the result holds one.
    /// </summary>
    Found,

    /// <summary>
    /// The search proved that the graph has no Hamiltonian cycle.
    /// </summary>
    DoesNotExist,
}
