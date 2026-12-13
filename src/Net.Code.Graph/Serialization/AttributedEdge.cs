using System.Globalization;

namespace Net.Code.Graph.Serialization;

/// <summary>
/// An edge read from a file, with the attributes the file gave it.
/// </summary>
public sealed class AttributedEdge : IEdge<string>
{
    /// <summary>Creates an edge with attributes.</summary>
    /// <param name="source">The source vertex id.</param>
    /// <param name="target">The target vertex id.</param>
    /// <param name="attributes">The attributes of the edge; copied.</param>
    public AttributedEdge(string source, string target, IReadOnlyDictionary<string, string>? attributes = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        Source = source;
        Target = target;
        Attributes = GraphReader.CopyAttributes(attributes);
    }

    /// <summary>Gets the id of the source vertex.</summary>
    public string Source { get; }

    /// <summary>Gets the id of the target vertex.</summary>
    public string Target { get; }

    /// <summary>Gets the attributes of the edge, by name, such as <c>weight</c> or <c>label</c>.</summary>
    public IReadOnlyDictionary<string, string> Attributes { get; }

    /// <summary>
    /// Reads an attribute as a finite number, written in the invariant culture (with a dot as decimal separator).
    /// </summary>
    /// <param name="name">The attribute name.</param>
    /// <param name="value">The number, when the attribute exists and is a finite number.</param>
    /// <returns><see langword="true"/> when the attribute exists and is a finite number.</returns>
    public bool TryGetNumber(string name, out double value)
    {
        ArgumentNullException.ThrowIfNull(name);
        value = 0;
        return Attributes.TryGetValue(name, out var raw) &&
            double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
            double.IsFinite(value);
    }

    /// <summary>Returns <c>(Source, Target)</c>.</summary>
    /// <returns>The edge as text.</returns>
    public override string ToString() => $"({Source}, {Target})";
}
