namespace Net.Code.Graph.Tool.Json;

/// <summary>The payload of <c>graph run trail-cover</c>.</summary>
internal sealed record TrailCoverPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    /// <summary>The fewest walks that together use every edge exactly once.</summary>
    public required IReadOnlyList<TrailPayload> Trails { get; init; }
}

/// <summary>A walk that uses no edge twice, and whether it ends where it starts.</summary>
internal sealed record TrailPayload(IReadOnlyList<string> Vertices, IReadOnlyList<EdgeReference> Edges, bool IsCircuit);

/// <summary>The payload of <c>graph run merge-paths</c>.</summary>
internal sealed record MergePathsPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    /// <summary>The kept vertices.</summary>
    public required IReadOnlyList<string> Vertices { get; init; }

    /// <summary>One edge for every path between kept vertices that passes only hidden ones.</summary>
    public required IReadOnlyList<MergedEdgePayload> Edges { get; init; }
}

/// <summary>An edge of a graph with merged paths, with the edges of the path it stands for.</summary>
internal sealed record MergedEdgePayload(string Source, string Target, IReadOnlyList<EdgeReference> Path);

/// <summary>The payload of <c>graph run random-tree</c>.</summary>
internal sealed record RandomTreePayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required IReadOnlyList<EdgeReference> Edges { get; init; }

    public required int ComponentCount { get; init; }

    public required bool IsSpanningTree { get; init; }
}
