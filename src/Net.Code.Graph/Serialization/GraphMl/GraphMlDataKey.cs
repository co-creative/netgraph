namespace Net.Code.Graph.Serialization.GraphMl;

/// <summary>
/// Defines a GraphML data key declaration.
/// </summary>
public sealed class GraphMlDataKey
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GraphMlDataKey"/> class.
    /// </summary>
    /// <param name="id">GraphML key id.</param>
    /// <param name="target">Element target the key applies to.</param>
    /// <param name="attributeName">Logical attribute name.</param>
    /// <param name="attributeType">GraphML attribute type. Defaults to <c>string</c>.</param>
    public GraphMlDataKey(
        string id,
        GraphMlDataKeyTarget target,
        string attributeName,
        string attributeType = "string")
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("GraphML key id must be non-empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(attributeName))
        {
            throw new ArgumentException("GraphML key attribute name must be non-empty.", nameof(attributeName));
        }

        if (string.IsNullOrWhiteSpace(attributeType))
        {
            throw new ArgumentException("GraphML key attribute type must be non-empty.", nameof(attributeType));
        }

        Id = id;
        Target = target;
        AttributeName = attributeName;
        AttributeType = attributeType;
    }

    /// <summary>
    /// Gets the GraphML key id.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the target scope of this key.
    /// </summary>
    public GraphMlDataKeyTarget Target { get; }

    /// <summary>
    /// Gets the logical attribute name for this key.
    /// </summary>
    public string AttributeName { get; }

    /// <summary>
    /// Gets the GraphML attribute type.
    /// </summary>
    public string AttributeType { get; }
}
