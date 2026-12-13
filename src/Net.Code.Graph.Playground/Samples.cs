using System.Reflection;

namespace Net.Code.Graph.Playground;

/// <summary>
/// The DOT files of the graph theory introduction (<c>docs/graph-theory/dot</c>), embedded so the playground opens with them.
/// </summary>
internal static class Samples
{
    private const string Prefix = "samples/";

    /// <summary>The sample to open first.</summary>
    public const string Default = "city-routes";

    /// <summary>Sample names, without folder or extension, in alphabetical order.</summary>
    public static IReadOnlyList<string> Names { get; } =
        [.. typeof(Samples).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
            .Select(name => Path.GetFileNameWithoutExtension(name[Prefix.Length..]))
            .Order(StringComparer.Ordinal)];

    /// <summary>Reads a sample's text.</summary>
    public static string Read(string name)
    {
        using var stream = typeof(Samples).Assembly.GetManifestResourceStream($"{Prefix}{name}.dot")
            ?? throw new ArgumentException($"There is no sample named '{name}'.", nameof(name));
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
