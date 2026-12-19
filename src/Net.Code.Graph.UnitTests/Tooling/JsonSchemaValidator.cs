using System.Text.Json;
using System.Text.Json.Nodes;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>
/// Validates JSON against the subset of JSON Schema (draft 2020-12) that <c>JsonSchemaExporter</c> writes for the
/// payloads of the <c>graph</c> tool. A keyword outside that subset is reported as a problem rather than ignored, so the
/// validator can't pass a schema it doesn't understand.
/// </summary>
internal static class JsonSchemaValidator
{
    private static readonly HashSet<string> Annotations = new(StringComparer.Ordinal) { "$schema", "$id", "title", "description", "default" };

    public static IReadOnlyList<string> Validate(JsonObject schema, JsonNode? instance)
    {
        var problems = new List<string>();
        Validate(schema, schema, instance, "$", problems);
        return problems;
    }

    private static void Validate(JsonObject root, JsonNode? schema, JsonNode? instance, string path, List<string> problems)
    {
        if (schema is JsonValue boolean && boolean.TryGetValue<bool>(out var allowed))
        {
            if (!allowed)
            {
                problems.Add($"{path}: no value is allowed.");
            }

            return;
        }

        if (schema is not JsonObject keywords)
        {
            problems.Add($"{path}: the schema is neither an object nor a boolean.");
            return;
        }

        foreach (var (keyword, value) in keywords)
        {
            switch (keyword)
            {
                case "type":
                    var types = value is JsonArray array ? array.Select(type => type!.GetValue<string>()).ToArray() : [value!.GetValue<string>()];
                    if (!types.Any(type => HasType(instance, type)))
                    {
                        problems.Add($"{path}: {Kind(instance)} is not {string.Join(" or ", types)}.");
                    }

                    break;

                case "const":
                    if (!JsonNode.DeepEquals(value, instance))
                    {
                        problems.Add($"{path}: {instance?.ToJsonString() ?? "null"} is not {value!.ToJsonString()}.");
                    }

                    break;

                case "enum":
                    if (!value!.AsArray().Any(option => JsonNode.DeepEquals(option, instance)))
                    {
                        problems.Add($"{path}: {instance?.ToJsonString() ?? "null"} is not one of {value.ToJsonString()}.");
                    }

                    break;

                case "required" when instance is JsonObject required:
                    problems.AddRange(value!.AsArray()
                        .Select(name => name!.GetValue<string>())
                        .Where(name => !required.ContainsKey(name))
                        .Select(name => $"{path}: '{name}' is missing."));
                    break;

                case "properties" when instance is JsonObject properties:
                    foreach (var (name, propertySchema) in value!.AsObject())
                    {
                        if (properties.TryGetPropertyValue(name, out var property))
                        {
                            Validate(root, propertySchema, property, $"{path}.{name}", problems);
                        }
                    }

                    break;

                case "additionalProperties" when instance is JsonObject map:
                    var declared = keywords["properties"]?.AsObject();
                    foreach (var (name, property) in map.Where(pair => declared is null || !declared.ContainsKey(pair.Key)))
                    {
                        Validate(root, value, property, $"{path}.{name}", problems);
                    }

                    break;

                case "items" when instance is JsonArray items:
                    for (var i = 0; i < items.Count; i++)
                    {
                        Validate(root, value, items[i], $"{path}[{i}]", problems);
                    }

                    break;

                case "anyOf":
                    if (!value!.AsArray().Any(option => Validate(root, option!.AsObject(), instance).Count == 0))
                    {
                        problems.Add($"{path}: matches no option of anyOf.");
                    }

                    break;

                case "$ref":
                    Validate(root, Resolve(root, value!.GetValue<string>()), instance, path, problems);
                    break;

                case "required" or "properties" or "additionalProperties" or "items":
                    break;

                default:
                    if (!Annotations.Contains(keyword))
                    {
                        problems.Add($"{path}: the validator does not know the keyword '{keyword}'.");
                    }

                    break;
            }
        }
    }

    private static IReadOnlyList<string> Validate(JsonObject root, JsonObject schema, JsonNode? instance)
    {
        var problems = new List<string>();
        Validate(root, schema, instance, "$", problems);
        return problems;
    }

    /// <summary>Follows a JSON pointer reference within the same schema, such as <c>#/properties/path</c>.</summary>
    private static JsonNode? Resolve(JsonObject root, string reference)
    {
        if (!reference.StartsWith('#'))
        {
            throw new NotSupportedException($"Only references within the schema are supported: {reference}");
        }

        JsonNode? node = root;
        foreach (var segment in reference.TrimStart('#').Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            var name = segment.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
            node = node is JsonArray array ? array[int.Parse(name, System.Globalization.CultureInfo.InvariantCulture)] : node![name];
        }

        return node;
    }

    private static bool HasType(JsonNode? instance, string type) => type switch
    {
        "null" => instance is null,
        "object" => instance is JsonObject,
        "array" => instance is JsonArray,
        "string" => instance is JsonValue { } value && value.GetValueKind() == JsonValueKind.String,
        "boolean" => instance is JsonValue { } value && value.GetValueKind() is JsonValueKind.True or JsonValueKind.False,
        "number" => instance is JsonValue { } value && value.GetValueKind() == JsonValueKind.Number,
        "integer" => instance is JsonValue { } value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue<long>(out _),
        _ => throw new NotSupportedException($"Unknown JSON type '{type}'."),
    };

    private static string Kind(JsonNode? instance) => instance is null ? "null" : instance.GetValueKind().ToString().ToLowerInvariant();
}
