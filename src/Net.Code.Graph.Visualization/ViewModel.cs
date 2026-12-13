using System.Text.Json;
using System.Text.Json.Serialization;

namespace Net.Code.Graph.Visualization;

/// <summary>The data embedded in the page. Vertices and edges are referred to by index.</summary>
internal sealed record ViewModel(
    string Title,
    bool Directed,
    bool Weighted,
    string[] Labels,
    int[] EdgeSource,
    int[] EdgeTarget,
    double[]? EdgeWeight,
    Analysis Analysis,
    Routes Routes);

internal sealed record Analysis(
    int[] Components,
    int ComponentCount,
    int[]? Strong,
    double[] PageRank,
    int[] CutVertices,
    int[] Bridges,
    int[]? Layers,
    int[] SpanningTree,
    double SpanningTreeWeight,
    int[]? Colors,
    int ColorCount,
    int[] Communities,
    int CommunityCount,
    double Modularity);

/// <summary>
/// Shortest-path trees for every source, as base64 little-endian arrays of V × V entries: the parent edge of each
/// vertex (-1 for the source and unreached vertices) and its 32-bit float distance (NaN when unreached).
/// </summary>
internal sealed record Routes(bool Available, string? Reason, string? Parents, string? Distances);

internal static class ViewModelJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
