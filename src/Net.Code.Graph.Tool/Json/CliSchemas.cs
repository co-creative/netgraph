using System.CommandLine;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;

namespace Net.Code.Graph.Tool.Json;

/// <summary>
/// The JSON schema (draft 2020-12) of each command's <c>--json</c> payload, generated from the payload types. The
/// committed copies under <c>docs/schemas/v1</c> must equal what this class generates.
/// </summary>
internal static class CliSchemas
{
    /// <summary>The name of the schema of the error payload, which every command writes when it fails.</summary>
    public const string ErrorName = "error";

    private const string BaseUri = "https://co-creative.github.io/netgraph/schemas/v1/";

    private static readonly JsonSchemaExporterOptions ExporterOptions = new()
    {
        TreatNullObliviousAsNonNullable = true,
        TransformSchemaNode = ListValues,
    };

    private static readonly JsonSerializerOptions TextOptions = new() { WriteIndented = true, NewLine = "\n" };

    private static readonly Dictionary<string, Type> PayloadTypes = new(StringComparer.Ordinal)
    {
        ["inspect"] = typeof(InspectPayload),
        ["render"] = typeof(RenderPayload),
        ["view"] = typeof(ViewPayload),
        ["convert"] = typeof(GraphTextPayload),
        ["import dotnet"] = typeof(ImportDotnetPayload),
        ["schema"] = typeof(SchemaPayload),
        ["questions"] = typeof(QuestionsPayload),
        ["solve"] = typeof(SolvePayload),
        ["verify"] = typeof(VerifyPayload),
        [ErrorName] = typeof(ErrorPayload),
        ["run shortest-path"] = typeof(ShortestPathPayload),
        ["run k-shortest-paths"] = typeof(KShortestPathsPayload),
        ["run traversal"] = typeof(TraversalPayload),
        ["run topological-sort"] = typeof(TopologicalSortPayload),
        ["run components"] = typeof(ComponentsPayload),
        ["run cut-vertices"] = typeof(CutVerticesPayload),
        ["run bridges"] = typeof(BridgesPayload),
        ["run maximal-matching"] = typeof(MaximalMatchingPayload),
        ["run coloring"] = typeof(ColoringPayload),
        ["run resilience"] = typeof(ResiliencePayload),
        ["run pagerank"] = typeof(PageRankPayload),
        ["run communities"] = typeof(CommunitiesPayload),
        ["run centrality"] = typeof(CentralityPayload),
        ["run isomorphism"] = typeof(IsomorphismPayload),
        ["run bipartite"] = typeof(BipartitePayload),
        ["run condensation"] = typeof(CondensationPayload),
        ["run transitive-closure"] = typeof(TransitiveClosurePayload),
        ["run transitive-reduction"] = typeof(TransitiveReductionPayload),
        ["run eulerian"] = typeof(EulerianPayload),
        ["run cliques"] = typeof(CliquesPayload),
        ["run vertex-cover"] = typeof(VertexCoverPayload),
        ["run lowest-common-ancestor"] = typeof(LowestCommonAncestorPayload),
        ["run random-walk"] = typeof(RandomWalkPayload),
        ["run tour"] = typeof(TourPayload),
        ["run bisection"] = typeof(BisectionPayload),
        ["run max-flow"] = typeof(MaxFlowPayload),
        ["run spanning-tree"] = typeof(SpanningTreePayload),
        ["run bipartite-matching"] = typeof(BipartiteMatchingPayload),
        ["run all-pairs"] = typeof(AllPairsPayload),
        ["run assignment"] = typeof(AssignmentPayload),
        ["run minimum-coloring"] = typeof(MinimumColoringPayload),
        ["run hamiltonian-cycle"] = typeof(HamiltonianCyclePayload),
        ["run optimal-tour"] = typeof(OptimalTourPayload),
        ["run trail-cover"] = typeof(TrailCoverPayload),
        ["run merge-paths"] = typeof(MergePathsPayload),
        ["run random-tree"] = typeof(RandomTreePayload),
    };

    /// <summary>The commands that write no result: <c>mcp</c> speaks the Model Context Protocol instead.</summary>
    private static readonly HashSet<string> WithoutPayload = new(StringComparer.Ordinal) { "mcp" };

    /// <summary>
    /// The names that have a schema: every command of the tree that writes a result, by its words, and
    /// <see cref="ErrorName"/>, sorted.
    /// </summary>
    public static IReadOnlyList<string> Names(Command root)
    {
        ArgumentNullException.ThrowIfNull(root);
        return [.. Commands(root, prefix: null).Where(name => !WithoutPayload.Contains(name)).Append(ErrorName).Order(StringComparer.Ordinal)];
    }

    /// <summary>The file a schema is committed and published as, such as <c>run-shortest-path.json</c>.</summary>
    public static string FileName(string name) => name.Replace(' ', '-') + ".json";

    /// <summary>Generates the schema of a command's payload.</summary>
    /// <exception cref="ArgumentException"><paramref name="name"/> is not a command with a payload.</exception>
    public static JsonObject Generate(string name)
    {
        var type = PayloadType(name) ?? throw new ArgumentException($"No payload is known for '{name}'.", nameof(name));
        var exported = GraphCliJsonContext.Default.Options.GetJsonSchemaAsNode(type, ExporterOptions).AsObject();

        var schema = new JsonObject
        {
            ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
            ["$id"] = BaseUri + FileName(name),
            ["title"] = name == ErrorName ? "graph error payload" : $"graph {name} payload",
        };
        foreach (var (keyword, value) in exported)
        {
            schema[keyword] = value?.DeepClone();
        }

        // Every payload writes these two first, although the record can't mark them required.
        var properties = schema["properties"]!.AsObject();
        properties["schemaVersion"] = new JsonObject { ["type"] = "integer", ["const"] = CliPayload.CurrentSchemaVersion };
        var others = schema["required"]?.AsArray().Select(node => node!.GetValue<string>()) ?? [];
        schema["required"] = new JsonArray([.. new[] { "schemaVersion", "command" }.Concat(others).Select(field => (JsonNode)field)]);
        return schema;
    }

    /// <summary>A schema as indented text with <c>\n</c> line ends, as it is committed.</summary>
    public static string ToText(JsonObject schema) => schema.ToJsonString(TextOptions);

    /// <summary>
    /// Gives the string fields with a fixed set of values the list of those values: <see cref="ErrorDetail.Code"/>,
    /// <see cref="VerificationPayload.Claim"/>, <see cref="ViolationPayload.Kind"/>,
    /// <see cref="HamiltonianCyclePayload.Status"/>, and a question's
    /// <see cref="Catalog.Question.AppliesTo"/> and input <see cref="Catalog.QuestionInput.Kind"/>.
    /// </summary>
    private static JsonNode ListValues(JsonSchemaExporterContext context, JsonNode schema)
    {
        IEnumerable<string>? values = context.PropertyInfo switch
        {
            { Name: "code" } property when property.DeclaringType == typeof(ErrorDetail) =>
                Enum.GetValues<GraphCli.CliErrorCode>().Select(GraphCli.ErrorCodeName),
            { Name: "claim" } property when property.DeclaringType == typeof(VerificationPayload) => VerificationPayload.Claims,
            { Name: "kind" } property when property.DeclaringType == typeof(ViolationPayload) => VerificationPayload.Kinds,
            { Name: "kind" } property when property.DeclaringType == typeof(Catalog.QuestionInput) => Catalog.QuestionInput.Kinds,
            { Name: "status" } property when property.DeclaringType == typeof(HamiltonianCyclePayload) => HamiltonianCyclePayload.Statuses,
            { Name: "appliesTo" } property when property.DeclaringType == typeof(Catalog.Question) => Catalog.Question.AppliesToValues,
            _ => null,
        };
        if (values is not null && schema is JsonObject field)
        {
            field["enum"] = new JsonArray([.. values.Select(value => (JsonNode)value)]);
        }

        return schema;
    }

    /// <summary>The payload type of a command, such as <see cref="ShortestPathPayload"/> for <c>run shortest-path</c>; <see langword="null"/> for none.</summary>
    public static Type? PayloadType(string name) =>
        name.StartsWith("generate ", StringComparison.Ordinal) ? typeof(GraphTextPayload) : PayloadTypes.GetValueOrDefault(name);

    private static IEnumerable<string> Commands(Command command, string? prefix) =>
        command.Subcommands.Count == 0 && prefix is not null
            ? [prefix]
            : command.Subcommands.SelectMany(subcommand => Commands(subcommand, prefix is null ? subcommand.Name : $"{prefix} {subcommand.Name}"));
}
