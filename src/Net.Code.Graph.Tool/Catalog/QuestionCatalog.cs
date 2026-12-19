using System.Text.Json;
using System.Text.Json.Serialization;

namespace Net.Code.Graph.Tool.Catalog;

/// <summary>
/// The catalogue of graph questions, <c>docs/questions.json</c>: each question with the practical problems it answers,
/// its inputs, and the <c>graph run</c> commands that can answer it. The tool and the playground embed the same file.
/// </summary>
/// <param name="Version">The version of the catalogue's format.</param>
/// <param name="Questions">The questions, in the order the file lists them.</param>
internal sealed record QuestionCatalog(int Version, IReadOnlyList<Question> Questions)
{
    /// <summary>The name the catalogue is embedded under in the tool and the playground.</summary>
    public const string ResourceName = "questions.json";

    private static readonly Lazy<QuestionCatalog> Embedded = new(() => Load(typeof(QuestionCatalog).Assembly));

    /// <summary>Gets the catalogue embedded in this assembly.</summary>
    public static QuestionCatalog Default => Embedded.Value;

    /// <summary>Finds a question by key.</summary>
    /// <returns>The question, or <see langword="null"/> when no question has the key.</returns>
    public Question? Find(string? key) => Questions.FirstOrDefault(question => question.Key == key);

    /// <summary>Finds the question the playground asks with a key, such as <c>path</c>.</summary>
    /// <returns>The question, or <see langword="null"/> when no question has the ask key.</returns>
    public Question? FindByPlaygroundAsk(string? ask) => Questions.FirstOrDefault(question => question.PlaygroundAsk == ask);

    /// <summary>Reads a catalogue from JSON text.</summary>
    /// <exception cref="FormatException">The text is not a valid catalogue.</exception>
    public static QuestionCatalog Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        QuestionCatalog? catalog;
        try
        {
            catalog = JsonSerializer.Deserialize(json, CatalogJsonContext.Default.QuestionCatalog);
        }
        catch (JsonException exception)
        {
            throw new FormatException($"The question catalogue is not valid JSON: {exception.Message}", exception);
        }

        if (catalog?.Questions is null)
        {
            throw new FormatException("The question catalogue has no 'questions' array.");
        }

        var duplicate = catalog.Questions.GroupBy(question => question.Key, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new FormatException($"The question catalogue lists '{duplicate.Key}' more than once.");
        }

        return catalog;
    }

    /// <summary>Writes the catalogue as indented JSON, in the shape of <c>docs/questions.json</c>.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, CatalogJsonContext.Default.QuestionCatalog);

    private static QuestionCatalog Load(System.Reflection.Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The assembly {assembly.GetName().Name} does not embed {ResourceName}.");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }
}

/// <summary>One graph question, such as the shortest path between two vertices.</summary>
/// <param name="Key">The unique kebab-case key, such as <c>shortest-path</c>, that <c>graph solve</c> takes.</param>
/// <param name="Title">The name of the question, such as <c>Shortest path</c>.</param>
/// <param name="Problems">The practical problems the question answers, in plain language.</param>
/// <param name="Inputs">What the question needs besides the graph, by the names of the <c>graph run</c> options.</param>
/// <param name="AppliesTo">The graphs it applies to: <c>directed</c>, <c>undirected</c> or <c>both</c>.</param>
/// <param name="Candidates">The <c>graph run</c> commands that can answer it.</param>
/// <param name="Docs">Links, relative to <c>docs/</c>, to the course chapter and the library page.</param>
/// <param name="PlaygroundAsk">The key the playground asks the question with, or <see langword="null"/>.</param>
internal sealed record Question(
    string Key,
    string Title,
    IReadOnlyList<string> Problems,
    IReadOnlyList<QuestionInput> Inputs,
    string AppliesTo,
    IReadOnlyList<Candidate> Candidates,
    IReadOnlyList<string> Docs,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? PlaygroundAsk = null)
{
    /// <summary>The values <see cref="AppliesTo"/> can have.</summary>
    public static IReadOnlyList<string> AppliesToValues { get; } = ["directed", "undirected", "both"];

    /// <summary>Finds a candidate by its algorithm name.</summary>
    /// <exception cref="InvalidOperationException">The question has no such candidate.</exception>
    public Candidate Candidate(string algorithm) =>
        Candidates.FirstOrDefault(candidate => candidate.Algorithm == algorithm)
            ?? throw new InvalidOperationException($"The question '{Key}' has no candidate '{algorithm}'.");
}

/// <summary>One input of a question, by the name of the <c>graph run</c> option without its dashes.</summary>
/// <param name="Name">The option name, such as <c>source</c> for <c>--source</c>.</param>
/// <param name="Kind">What it names: <c>vertex</c>, <c>attribute</c>, <c>number</c> or <c>seed</c>.</param>
/// <param name="Required">Whether the question needs it.</param>
/// <param name="Default">The value the <c>graph run</c> command uses when it is left out, or <see langword="null"/>.</param>
internal sealed record QuestionInput(
    string Name,
    string Kind,
    bool Required,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Default = null)
{
    /// <summary>The kinds an input can have.</summary>
    public static IReadOnlyList<string> Kinds { get; } = ["vertex", "attribute", "number", "seed"];
}

/// <summary>A <c>graph run</c> command that can answer a question, with the fixed options that select its algorithm.</summary>
/// <param name="Algorithm">The name of the algorithm, such as <c>dijkstra</c>; unique within the question.</param>
/// <param name="Command">The command, such as <c>run shortest-path</c>.</param>
/// <param name="Arguments">The fixed options, such as <c>--algorithm dijkstra</c>, one word per item.</param>
internal sealed record Candidate(string Algorithm, string Command, IReadOnlyList<string> Arguments);

/// <summary>The source-generated reader and writer of the catalogue: camelCase and indented, so it also runs trimmed.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
[JsonSerializable(typeof(QuestionCatalog))]
internal sealed partial class CatalogJsonContext : JsonSerializerContext;
