using System.CommandLine;
using System.Globalization;
using System.Text.Json;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>
/// The commands of the <c>graph</c> tool with their options, arguments and defaults, in a form that does not depend on
/// the command-line parser. <c>CliSurface.1.0.0.json</c> holds this form of the 1.0.0 tool, taken from its Cocona build.
/// </summary>
internal sealed record CliSurface(IReadOnlyList<CliSurfaceCommand> Commands)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly string[] BuiltInOptions = ["--help", "--version"];

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions).ReplaceLineEndings("\n") + "\n";

    public static CliSurface FromJson(string json) =>
        JsonSerializer.Deserialize<CliSurface>(json, JsonOptions)
        ?? throw new InvalidDataException("The surface file is empty.");

    public static CliSurface FromCommandLine(RootCommand root)
    {
        var commands = new List<CliSurfaceCommand>();
        Add(root, prefix: null, commands);
        return new CliSurface([.. commands.OrderBy(command => command.Path, StringComparer.Ordinal)]);
    }

    /// <summary>
    /// Lists what <paramref name="current"/> breaks of <paramref name="baseline"/>: a command, option, alias or argument
    /// that is missing or has another type, default or description, and a new required option or argument on an existing
    /// command. New commands, and new optional options and arguments, are additions and break nothing.
    /// </summary>
    public static IReadOnlyList<string> BreakingChanges(CliSurface baseline, CliSurface current)
    {
        var problems = new List<string>();
        var commands = current.Commands.ToDictionary(command => command.Path, StringComparer.Ordinal);
        foreach (var expected in baseline.Commands)
        {
            if (!commands.TryGetValue(expected.Path, out var actual))
            {
                problems.Add($"'{expected.Path}' is missing.");
                continue;
            }

            if (expected.Description != actual.Description)
            {
                problems.Add($"'{expected.Path}' has description '{actual.Description}' instead of '{expected.Description}'.");
            }

            problems.AddRange(expected.Aliases.Except(actual.Aliases, StringComparer.Ordinal)
                .Select(alias => $"'{expected.Path}' lost its alias '{alias}'."));

            for (var i = 0; i < Math.Max(expected.Arguments.Count, actual.Arguments.Count); i++)
            {
                if (i >= actual.Arguments.Count)
                {
                    problems.Add($"'{expected.Path}' lost its argument '{expected.Arguments[i].Name}'.");
                }
                else if (i >= expected.Arguments.Count)
                {
                    if (actual.Arguments[i].Required)
                    {
                        problems.Add($"'{expected.Path}' has a new required argument '{actual.Arguments[i].Name}'.");
                    }
                }
                else if (expected.Arguments[i] != actual.Arguments[i])
                {
                    problems.Add($"'{expected.Path}' has argument {actual.Arguments[i]} instead of {expected.Arguments[i]}.");
                }
            }

            var options = actual.Options.ToDictionary(option => option.Name, StringComparer.Ordinal);
            foreach (var option in expected.Options)
            {
                if (!options.TryGetValue(option.Name, out var found))
                {
                    problems.Add($"'{expected.Path}' lost its option '{option.Name}'.");
                    continue;
                }

                if (option.Type != found.Type || option.Required != found.Required || option.Default != found.Default ||
                    (option.Description is not null && option.Description != found.Description) ||
                    option.Aliases.Except(found.Aliases, StringComparer.Ordinal).Any())
                {
                    problems.Add($"'{expected.Path}' has option {Describe(found)} instead of {Describe(option)}.");
                }
            }

            problems.AddRange(actual.Options
                .Where(option => option.Required && expected.Options.All(known => known.Name != option.Name))
                .Select(option => $"'{expected.Path}' has a new required option '{option.Name}'."));
        }

        return problems;
    }

    private static string Describe(CliSurfaceOption option) =>
        $"'{option.Name}' ({option.Type}, {(option.Required ? "required" : $"default '{option.Default}'")}, aliases [{string.Join(", ", option.Aliases)}], description '{option.Description}')";

    private static void Add(Command parent, string? prefix, List<CliSurfaceCommand> commands)
    {
        foreach (var command in parent.Subcommands.Where(command => !command.Hidden))
        {
            var path = prefix is null ? command.Name : $"{prefix} {command.Name}";
            commands.Add(new CliSurfaceCommand(
                path,
                Text(command.Description),
                [.. command.Aliases.Order(StringComparer.Ordinal)],
                [.. command.Arguments.Select(argument =>
                {
                    var required = argument.Arity.MinimumNumberOfValues > 0;
                    return new CliSurfaceArgument(
                        argument.Name,
                        TypeName(argument.ValueType),
                        required,
                        argument.HasDefaultValue ? FormatDefault(argument.GetDefaultValue()) : required ? null : FormatDefault(DefaultOf(argument.ValueType)),
                        Text(argument.Description));
                })],
                [.. command.Options
                    .Where(option => !option.Hidden && !BuiltInOptions.Contains(option.Name, StringComparer.Ordinal))
                    .Select(option => new CliSurfaceOption(
                        option.Name,
                        [.. option.Aliases.Order(StringComparer.Ordinal)],
                        TypeName(option.ValueType),
                        option.Required,
                        option.HasDefaultValue ? FormatDefault(option.GetDefaultValue()) : option.Required ? null : FormatDefault(DefaultOf(option.ValueType)),
                        Text(option.Description)))
                    .OrderBy(option => option.Name, StringComparer.Ordinal)]));

            Add(command, path, commands);
        }
    }

    /// <summary>The value an option or argument without a default takes when it is left out.</summary>
    private static object? DefaultOf(Type type) =>
        type.IsValueType && Nullable.GetUnderlyingType(type) is null ? Activator.CreateInstance(type) : null;

    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static string TypeName(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return TypeName(underlying) + "?";
        }

        return type == typeof(string) ? "string"
            : type == typeof(bool) ? "bool"
            : type == typeof(int) ? "int"
            : type == typeof(double) ? "double"
            : type.Name;
    }

    private static string? FormatDefault(object? value) => value switch
    {
        null => null,
        bool flag => flag ? "true" : "false",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString()
    };
}

/// <summary>A command, or a group of commands, by its path below the root, such as <c>run shortest-path</c>.</summary>
internal sealed record CliSurfaceCommand(
    string Path,
    string? Description,
    IReadOnlyList<string> Aliases,
    IReadOnlyList<CliSurfaceArgument> Arguments,
    IReadOnlyList<CliSurfaceOption> Options);

/// <summary>A positional argument, in the order the command takes them.</summary>
internal sealed record CliSurfaceArgument(string Name, string Type, bool Required, string? Default, string? Description);

/// <summary>A named option; <see cref="Default"/> is the value it has when it is left out.</summary>
internal sealed record CliSurfaceOption(
    string Name,
    IReadOnlyList<string> Aliases,
    string Type,
    bool Required,
    string? Default,
    string? Description);
