using System.Globalization;
using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Formats;

/// <summary>
/// An edge read from a file, with the attributes the file gave it.
/// </summary>
internal sealed class AttributedEdge(
    string source,
    string target,
    IReadOnlyDictionary<string, string> data) : IEdge<string>
{
    public string Source { get; } = source;

    public string Target { get; } = target;

    public IReadOnlyDictionary<string, string> Data { get; } = data;

    /// <summary>
    /// Reads an attribute as a finite number, in the invariant culture.
    /// </summary>
    public bool TryGetNumber(string key, out double value)
    {
        value = 0;
        return Data.TryGetValue(key, out var raw) &&
            double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
            double.IsFinite(value);
    }
}
