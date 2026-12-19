using System.Collections.Immutable;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Net.Code.Graph.Tool.Json;

/// <summary>The payload of <c>graph inspect</c>.</summary>
internal sealed record InspectPayload : CliPayload
{
    public required bool IsDirected { get; init; }

    public required int VertexCount { get; init; }

    public required int EdgeCount { get; init; }

    public required IReadOnlyList<DataKeyPayload> DataKeys { get; init; }

    public required ImmutableSortedDictionary<string, string> GraphData { get; init; }
}

/// <summary>A GraphML data key, as <c>graph inspect</c> lists it.</summary>
internal sealed record DataKeyPayload(string Id, string Target, string AttributeName, string AttributeType);

/// <summary>The payload of <c>graph run shortest-path</c>.</summary>
internal sealed record ShortestPathPayload : VerifiablePayload<ShortestPathCertificate>
{
    public required string Algorithm { get; init; }

    public required string Source { get; init; }

    public required string Target { get; init; }

    public required bool Reachable { get; init; }

    public double? Distance { get; init; }

    public required IReadOnlyList<string> Path { get; init; }

    public bool HasNegativeCycle { get; init; }

    public IReadOnlyList<string> NegativeCycleVertices { get; init; } = [];
}

/// <summary>The payload of <c>graph run k-shortest-paths</c>.</summary>
internal sealed record KShortestPathsPayload : CliPayload
{
    public required string Source { get; init; }

    public required string Target { get; init; }

    public required int K { get; init; }

    public required IReadOnlyList<PathPayload> Paths { get; init; }
}

/// <summary>A path with its total weight.</summary>
internal sealed record PathPayload(double Distance, IReadOnlyList<string> Path);

/// <summary>The payload of <c>graph run traversal</c>.</summary>
internal sealed record TraversalPayload : CliPayload
{
    public required string Strategy { get; init; }

    public required string Start { get; init; }

    public required bool Reverse { get; init; }

    public required IReadOnlyList<string> VisitOrder { get; init; }
}

/// <summary>The payload of <c>graph run topological-sort</c>.</summary>
internal sealed record TopologicalSortPayload : VerifiablePayload<TopologicalSortCertificate>
{
    public required bool HasCycle { get; init; }

    public required IReadOnlyList<string> Order { get; init; }

    public required IReadOnlyList<string> CycleVertices { get; init; }
}

/// <summary>The payload of <c>graph run components</c>.</summary>
internal sealed record ComponentsPayload : VerifiablePayload<ComponentsCertificate>
{
    public required string Kind { get; init; }

    public required IReadOnlyList<IReadOnlyList<string>> Components { get; init; }
}

/// <summary>The payload of <c>graph run cut-vertices</c>.</summary>
internal sealed record CutVerticesPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required IReadOnlyList<string> Vertices { get; init; }
}

/// <summary>The payload of <c>graph run bridges</c>.</summary>
internal sealed record BridgesPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required IReadOnlyList<EdgePayload> Bridges { get; init; }
}

/// <summary>The payload of <c>graph run maximal-matching</c>.</summary>
internal sealed record MaximalMatchingPayload : VerifiablePayload<MatchingCertificate>
{
    public required bool InputDirected { get; init; }

    public required string Algorithm { get; init; }

    public required IReadOnlyList<EdgePayload> Edges { get; init; }
}

/// <summary>
/// An edge by its end vertices, as the payloads of 1.0.0 write it. Fields added later refer to an edge with an
/// <see cref="EdgeReference"/>, which keeps parallel edges apart.
/// </summary>
internal sealed record EdgePayload(string Source, string Target);

/// <summary>An edge of a transitive closure or reduction, marked when the input graph does not have it.</summary>
internal sealed record ClosureEdgePayload(string Source, string Target)
{
    /// <summary>Whether the closure added the edge; written only when it did.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Added { get; init; }
}

/// <summary>The payload of <c>graph run coloring</c>.</summary>
internal sealed record ColoringPayload : VerifiablePayload<ColoringCertificate>
{
    public required bool InputDirected { get; init; }

    public required int ColorCount { get; init; }

    public required ImmutableSortedDictionary<string, int> Colors { get; init; }
}

/// <summary>The payload of <c>graph run resilience</c>.</summary>
internal sealed record ResiliencePayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required bool IsConnected { get; init; }

    public required int EdgeConnectivity { get; init; }

    public required int VertexConnectivity { get; init; }
}

/// <summary>The payload of <c>graph run pagerank</c>.</summary>
internal sealed record PageRankPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required bool Converged { get; init; }

    public required int IterationCount { get; init; }

    public required ImmutableSortedDictionary<string, double> Scores { get; init; }
}

/// <summary>The payload of <c>graph run communities</c>.</summary>
internal sealed record CommunitiesPayload : CliPayload
{
    public required string Algorithm { get; init; }

    public required bool InputDirected { get; init; }

    public required double Modularity { get; init; }

    public required IReadOnlyList<IReadOnlyList<string>> Communities { get; init; }
}

/// <summary>The payload of <c>graph run centrality</c>.</summary>
internal sealed record CentralityPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required ImmutableSortedDictionary<string, double> Closeness { get; init; }

    public required ImmutableSortedDictionary<string, double> Betweenness { get; init; }
}

/// <summary>The payload of <c>graph run isomorphism</c>.</summary>
internal sealed record IsomorphismPayload : VerifiablePayload<IsomorphismCertificate>
{
    public required bool InputDirected { get; init; }

    public required bool IsIsomorphic { get; init; }

    public required ImmutableSortedDictionary<string, string> Mapping { get; init; }
}

/// <summary>The payload of <c>graph run bipartite</c>.</summary>
internal sealed record BipartitePayload : VerifiablePayload<BipartiteCertificate>
{
    public required bool InputDirected { get; init; }

    public required bool IsBipartite { get; init; }

    /// <summary>One side, holding the first vertex of each component; empty when the graph is not bipartite.</summary>
    public required IReadOnlyList<string> Left { get; init; }

    /// <summary>The other side; empty when the graph is not bipartite.</summary>
    public required IReadOnlyList<string> Right { get; init; }

    /// <summary>The vertices of one cycle of odd length, in order; empty when the graph is bipartite.</summary>
    public required IReadOnlyList<string> OddCycle { get; init; }
}

/// <summary>The payload of <c>graph run cliques</c>.</summary>
internal sealed record CliquesPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required bool Maximum { get; init; }

    public required IReadOnlyList<IReadOnlyList<string>> Cliques { get; init; }
}

/// <summary>The payload of <c>graph run vertex-cover</c>.</summary>
internal sealed record VertexCoverPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required IReadOnlyList<string> Vertices { get; init; }
}

/// <summary>The payload of <c>graph run tour</c>.</summary>
internal sealed record TourPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required IReadOnlyList<string> Order { get; init; }

    public required IReadOnlyList<string> Walk { get; init; }

    public required double Cost { get; init; }
}

/// <summary>The payload of <c>graph run bisection</c>.</summary>
internal sealed record BisectionPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required IReadOnlyList<string> First { get; init; }

    public required IReadOnlyList<string> Second { get; init; }

    public required double CutWeight { get; init; }
}

/// <summary>The payload of <c>graph run eulerian</c>.</summary>
internal sealed record EulerianPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required bool HasEulerianPath { get; init; }

    public required bool HasEulerianCircuit { get; init; }

    public required IReadOnlyList<string> Path { get; init; }
}

/// <summary>The payload of <c>graph run condensation</c>.</summary>
internal sealed record CondensationPayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required IReadOnlyList<IReadOnlyList<string>> Components { get; init; }

    public required IReadOnlyList<ComponentEdgePayload> Edges { get; init; }
}

/// <summary>An edge between two components of a condensation, by component index, with the number of edges it stands for.</summary>
internal sealed record ComponentEdgePayload(int Source, int Target, int EdgeCount);

/// <summary>The payload of <c>graph run transitive-closure</c>.</summary>
internal sealed record TransitiveClosurePayload : CliPayload
{
    public required bool InputDirected { get; init; }

    public required IReadOnlyList<ClosureEdgePayload> Edges { get; init; }
}

/// <summary>The payload of <c>graph run transitive-reduction</c>.</summary>
internal sealed record TransitiveReductionPayload : CliPayload
{
    public required IReadOnlyList<EdgePayload> Kept { get; init; }

    public required IReadOnlyList<EdgePayload> Removed { get; init; }
}

/// <summary>The payload of <c>graph run lowest-common-ancestor</c>.</summary>
internal sealed record LowestCommonAncestorPayload : CliPayload
{
    public required string Root { get; init; }

    public required string First { get; init; }

    public required string Second { get; init; }

    public required string? Ancestor { get; init; }
}

/// <summary>The payload of <c>graph run random-walk</c>.</summary>
internal sealed record RandomWalkPayload : CliPayload
{
    public required string Start { get; init; }

    public required int Steps { get; init; }

    public required IReadOnlyList<string> Vertices { get; init; }
}

/// <summary>The payload of <c>graph generate</c> and <c>graph convert</c>: the graph as text in a format.</summary>
internal sealed record GraphTextPayload : CliPayload
{
    /// <summary>The format of <see cref="Text"/>: <c>dot</c>, <c>graphml</c>, <c>gml</c>, <c>json</c> or <c>edge-list</c>.</summary>
    public required string Format { get; init; }

    public required string Text { get; init; }

    public required int VertexCount { get; init; }

    public required int EdgeCount { get; init; }

    /// <summary>The full path of the file the text was written to, or <see langword="null"/> when none was.</summary>
    public required string? OutputPath { get; init; }
}

/// <summary>The payload of <c>graph render</c>.</summary>
internal sealed record RenderPayload : CliPayload
{
    /// <summary>The format of the written file: <c>dot</c>, <c>svg</c> or <c>png</c>.</summary>
    public required string Format { get; init; }

    /// <summary>The layout engine: <c>graphviz</c> or <c>msagl</c>.</summary>
    public required string Layout { get; init; }

    /// <summary>The full path of the written file.</summary>
    public required string OutputPath { get; init; }
}

/// <summary>The payload of <c>graph view</c>: the written page, or the address of a live view.</summary>
internal sealed record ViewPayload : CliPayload
{
    /// <summary>The full path of the written page, or <see langword="null"/> for a live view.</summary>
    public required string? OutputPath { get; init; }

    /// <summary>The address a live view is served at, or <see langword="null"/> for a written page.</summary>
    public required string? Url { get; init; }
}

/// <summary>The payload of <c>graph schema</c>: the names that have a schema, or one schema with its name.</summary>
internal sealed record SchemaPayload : CliPayload
{
    /// <summary>With <c>--list</c>, every name that has a schema; otherwise not written.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Commands { get; init; }

    /// <summary>The command whose schema <see cref="Schema"/> is; not written with <c>--list</c>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; init; }

    /// <summary>The JSON schema of the payload of <see cref="Name"/>; not written with <c>--list</c>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonObject? Schema { get; init; }
}

/// <summary>
/// The payload of <c>graph import dotnet</c>: the project reference graph as text, its size, and what was not
/// evaluated.
/// </summary>
internal sealed record ImportDotnetPayload : CliPayload
{
    /// <summary>The format of <see cref="Text"/>: <c>dot</c>, <c>graphml</c>, <c>gml</c>, <c>json</c> or <c>edge-list</c>.</summary>
    public required string Format { get; init; }

    public required string Text { get; init; }

    public required int VertexCount { get; init; }

    public required int EdgeCount { get; init; }

    /// <summary>The number of project vertices, missing projects included.</summary>
    public required int ProjectCount { get; init; }

    /// <summary>The number of package vertices; 0 without <c>--packages</c>.</summary>
    public required int PackageCount { get; init; }

    /// <summary>The full path of the file the text was written to, or <see langword="null"/> when none was.</summary>
    public required string? OutputPath { get; init; }

    /// <summary>The conditions, imports, properties and projects that were not read or resolved, in the order found.</summary>
    public required IReadOnlyList<Import.ImportWarning> Warnings { get; init; }
}
