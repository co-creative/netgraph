using System.Text.Json;
using System.Text.Json.Serialization;

namespace Net.Code.Graph.Visualization;

/// <summary>The data embedded in the page. Vertices and edges are referred to by index.</summary>
internal sealed record ViewModel(
    string Title,
    string Renderer,
    bool Directed,
    bool Weighted,
    string[] Labels,
    int[] EdgeSource,
    int[] EdgeTarget,
    double[]? EdgeWeight,
    Analysis Analysis,
    Routes Routes,
    OverlayModel[]? Overlays);

/// <summary>
/// A <see cref="GraphOverlay{TVertex, TEdge}"/> by vertex and edge index: <c>Kind</c> and the claim are lower case,
/// and labels are two parallel arrays, so vertices need no string keys.
/// </summary>
internal sealed record OverlayModel(
    string Name,
    string Kind,
    int[] Vertices,
    int[] Edges,
    int[][]? Groups,
    int[]? LabelVertices,
    string[]? LabelTexts,
    OverlayVerificationModel? Verification);

internal sealed record OverlayVerificationModel(bool Valid, string Claim, OverlayViolationModel[] Violations);

internal sealed record OverlayViolationModel(string Message, int[] Vertices, int[] Edges);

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
/// vertex (-1 for the source and unreached vertices) and its 32-bit float distance (NaN when unreached). A live page has
/// no precomputed trees (<c>Live</c> is set) and asks the server that serves it for one source at a time, which answers
/// with the same record for a single row.
/// </summary>
internal sealed record Routes(bool Available, string? Reason, string? Parents, string? Distances, bool Live = false);

internal static class ViewModelJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
