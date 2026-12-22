using System.Text.Json.Serialization;

namespace Net.Code.Graph.Tool.Json;

/// <summary>
/// The source-generated serializer of every <c>--json</c> payload: camelCase names, indented, with <see langword="null"/>
/// written. The committed JSON schemas are generated from these types.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true)]
[JsonSerializable(typeof(InspectPayload))]
[JsonSerializable(typeof(ShortestPathPayload))]
[JsonSerializable(typeof(KShortestPathsPayload))]
[JsonSerializable(typeof(TraversalPayload))]
[JsonSerializable(typeof(TopologicalSortPayload))]
[JsonSerializable(typeof(ComponentsPayload))]
[JsonSerializable(typeof(CutVerticesPayload))]
[JsonSerializable(typeof(BridgesPayload))]
[JsonSerializable(typeof(MaximalMatchingPayload))]
[JsonSerializable(typeof(ColoringPayload))]
[JsonSerializable(typeof(ResiliencePayload))]
[JsonSerializable(typeof(PageRankPayload))]
[JsonSerializable(typeof(CommunitiesPayload))]
[JsonSerializable(typeof(CentralityPayload))]
[JsonSerializable(typeof(IsomorphismPayload))]
[JsonSerializable(typeof(BipartitePayload))]
[JsonSerializable(typeof(CliquesPayload))]
[JsonSerializable(typeof(VertexCoverPayload))]
[JsonSerializable(typeof(TourPayload))]
[JsonSerializable(typeof(BisectionPayload))]
[JsonSerializable(typeof(EulerianPayload))]
[JsonSerializable(typeof(CondensationPayload))]
[JsonSerializable(typeof(TransitiveClosurePayload))]
[JsonSerializable(typeof(TransitiveReductionPayload))]
[JsonSerializable(typeof(LowestCommonAncestorPayload))]
[JsonSerializable(typeof(RandomWalkPayload))]
[JsonSerializable(typeof(MaxFlowPayload))]
[JsonSerializable(typeof(SpanningTreePayload))]
[JsonSerializable(typeof(BipartiteMatchingPayload))]
[JsonSerializable(typeof(AllPairsPayload))]
[JsonSerializable(typeof(AssignmentPayload))]
[JsonSerializable(typeof(MinimumColoringPayload))]
[JsonSerializable(typeof(HamiltonianCyclePayload))]
[JsonSerializable(typeof(OptimalTourPayload))]
[JsonSerializable(typeof(TrailCoverPayload))]
[JsonSerializable(typeof(MergePathsPayload))]
[JsonSerializable(typeof(RandomTreePayload))]
[JsonSerializable(typeof(EdgeReference))]
[JsonSerializable(typeof(GraphTextPayload))]
[JsonSerializable(typeof(ImportDotnetPayload))]
[JsonSerializable(typeof(RenderPayload))]
[JsonSerializable(typeof(ViewPayload))]
[JsonSerializable(typeof(SchemaPayload))]
[JsonSerializable(typeof(QuestionsPayload))]
[JsonSerializable(typeof(SolvePayload))]
[JsonSerializable(typeof(VerifyPayload))]
[JsonSerializable(typeof(ErrorPayload))]
internal sealed partial class GraphCliJsonContext : JsonSerializerContext;
