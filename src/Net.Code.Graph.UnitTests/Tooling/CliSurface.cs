using System.Globalization;
using System.Text.Json;
using Cocona.Command;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>
/// The commands of the <c>graph</c> tool with their options, arguments and defaults, in a form that does not depend on
/// the command-line parser, so the surface of one parser can be compared with that of another.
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

    public static CliSurface FromCocona(CommandCollection root)
    {
        var commands = new List<CliSurfaceCommand>();
        AddCocona(root, prefix: null, commands);
        return new CliSurface([.. commands.OrderBy(command => command.Path, StringComparer.Ordinal)]);
    }

    private static void AddCocona(CommandCollection collection, string? prefix, List<CliSurfaceCommand> commands)
    {
        // Cocona adds a hidden primary command to each group that prints its help; it is not part of the surface.
        foreach (var command in collection.All.Where(command => !command.IsHidden && !command.IsPrimaryCommand))
        {
            var path = prefix is null ? command.Name : $"{prefix} {command.Name}";
            commands.Add(new CliSurfaceCommand(
                path,
                Text(command.Description),
                [.. command.Aliases.Order(StringComparer.Ordinal)],
                [.. command.Arguments
                    .OrderBy(argument => argument.Order)
                    .Select(argument => new CliSurfaceArgument(
                        argument.Name,
                        TypeName(argument.ArgumentType),
                        argument.IsRequired,
                        argument.DefaultValue.HasValue ? FormatDefault(argument.DefaultValue.Value) : null,
                        Text(argument.Description)))],
                [.. command.Options
                    .Where(option => !option.IsHidden && !BuiltInOptions.Contains("--" + option.Name, StringComparer.Ordinal))
                    .Select(option => new CliSurfaceOption(
                        "--" + option.Name,
                        [.. option.ShortName.Select(name => "-" + name).Order(StringComparer.Ordinal)],
                        TypeName(option.OptionType),
                        option.IsRequired,
                        option.DefaultValue.HasValue ? FormatDefault(option.DefaultValue.Value) : null,
                        Text(option.Description)))
                    .OrderBy(option => option.Name, StringComparer.Ordinal)]));

            if (command.SubCommands is not null)
            {
                AddCocona(command.SubCommands, path, commands);
            }
        }
    }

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
