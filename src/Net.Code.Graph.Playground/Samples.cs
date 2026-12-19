using System.Reflection;

namespace Net.Code.Graph.Playground;

/// <summary>
/// The sample graphs of the graph theory introduction (<c>docs/graph-theory/dot</c>): DOT files, a JSON Graph Format
/// file and a CSV edge list, embedded so the playground opens with them.
/// </summary>
internal static class Samples
{
    private const string Prefix = "samples/";

    /// <summary>The sample to open first.</summary>
    public const string Default = "city-routes";

    /// <summary>The embedded resource of each sample, by sample name.</summary>
    private static readonly Dictionary<string, string> Resources =
        typeof(Samples).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
            .ToDictionary(name => Path.GetFileNameWithoutExtension(name[Prefix.Length..]), StringComparer.Ordinal);

    /// <summary>Sample names, without folder or extension, in alphabetical order.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. Resources.Keys.Order(StringComparer.Ordinal)];

    /// <summary>Reads a sample's text.</summary>
    /// <param name="name">The sample name, as listed in <see cref="Names"/>.</param>
    /// <returns>The text of the sample file.</returns>
    /// <exception cref="ArgumentException">There is no sample with this name.</exception>
    public static string Read(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        using var stream = (Resources.TryGetValue(name, out var resource) ? typeof(Samples).Assembly.GetManifestResourceStream(resource) : null)
            ?? throw new ArgumentException($"There is no sample named '{name}'.", nameof(name));
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
