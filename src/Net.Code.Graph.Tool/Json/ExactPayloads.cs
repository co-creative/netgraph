using System.Collections.Immutable;

namespace Net.Code.Graph.Tool.Json;

/// <summary>The payload of <c>graph run minimum-coloring</c>.</summary>
internal sealed record MinimumColoringPayload : VerifiablePayload<MinimumColoringCertificate>
{
    public required bool InputDirected { get; init; }

    /// <summary>Whether fewer colors are proved impossible; <see langword="false"/> when a limit stopped the search.</summary>
    public required bool Optimal { get; init; }

    public required int ColorCount { get; init; }

    /// <summary>The number of colors that every coloring needs at least.</summary>
    public required int LowerBound { get; init; }

    public required ImmutableSortedDictionary<string, int> Colors { get; init; }

    /// <summary>Vertices that are all adjacent to each other, so that each needs its own color.</summary>
    public required IReadOnlyList<string> Clique { get; init; }
}

/// <summary>The certificate of <c>run minimum-coloring</c>: the color of each vertex, and a clique that bounds the number of colors.</summary>
internal sealed record MinimumColoringCertificate(ImmutableSortedDictionary<string, int> Colors, IReadOnlyList<string> Clique);

/// <summary>The payload of <c>graph run hamiltonian-cycle</c>.</summary>
internal sealed record HamiltonianCyclePayload : CliPayload
{
    /// <summary>The values of <see cref="Status"/>.</summary>
    public static IReadOnlyList<string> Statuses { get; } = ["found", "none", "undecided"];

    public required bool InputDirected { get; init; }

    /// <summary><c>found</c>, <c>none</c> when no such cycle exists, or <c>undecided</c> when a limit stopped the search.</summary>
    public required string Status { get; init; }

    /// <summary>The vertices in cycle order, with the first one again at the end; empty unless a cycle was found.</summary>
    public required IReadOnlyList<string> Cycle { get; init; }

    /// <summary>The edges of the cycle, in order.</summary>
    public required IReadOnlyList<EdgeReference> Edges { get; init; }
}

/// <summary>The payload of <c>graph run optimal-tour</c>.</summary>
internal sealed record OptimalTourPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    /// <summary>Whether a shorter tour is proved impossible; <see langword="false"/> when a limit stopped the search.</summary>
    public required bool Optimal { get; init; }

    public required double Cost { get; init; }

    /// <summary>The length that every tour has at least.</summary>
    public required double LowerBound { get; init; }

    /// <summary>Every vertex once, in the order the tour visits them.</summary>
    public required IReadOnlyList<string> Order { get; init; }

    /// <summary>The whole closed walk, which can pass a vertex more than once.</summary>
    public required IReadOnlyList<string> Walk { get; init; }
}
