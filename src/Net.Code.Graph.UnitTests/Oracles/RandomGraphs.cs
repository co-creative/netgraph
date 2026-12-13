using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>Edge with an explicit weight, used by the differential tests.</summary>
internal readonly record struct WEdge<TVertex>(TVertex Source, TVertex Target, int Weight) : IEdge<TVertex>;

/// <summary>Reference-type vertex without value equality; identity comes only from <see cref="NodeNameComparer"/>.</summary>
internal sealed class Node(string name)
{
    public string Name { get; } = name;

    public override string ToString() => Name;
}

/// <summary>Case-insensitive comparer over <see cref="Node.Name"/>.</summary>
internal sealed class NodeNameComparer : IEqualityComparer<Node>
{
    public static readonly NodeNameComparer Instance = new();

    public bool Equals(Node? x, Node? y) =>
        ReferenceEquals(x, y) || (x is not null && y is not null && string.Equals(x.Name, y.Name, StringComparison.OrdinalIgnoreCase));

    public int GetHashCode(Node obj) => StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Name);
}

/// <summary>Value-type vertex.</summary>
internal readonly record struct Cell(int X, int Y);

/// <summary>
/// A random multigraph shape over vertex ids 0..VertexCount-1: parallel edges, self-loops,
/// zero weights, isolated vertices and many equal-cost ties are all likely.
/// </summary>
internal sealed record GraphShape(int Seed, int VertexCount, (int Source, int Target, int Weight)[] Edges, int[] IsolatedFirst)
{
    public static GraphShape Create(int seed, int maxVertices = 24, int maxWeight = 4)
    {
        var random = new Random(seed);
        var vertexCount = random.Next(1, maxVertices + 1);
        var edgeCount = random.Next(0, vertexCount * 3);
        var edges = new (int, int, int)[edgeCount];
        for (var i = 0; i < edgeCount; i++)
        {
            var source = random.Next(vertexCount);
            var target = random.Next(10) == 0 ? source : random.Next(vertexCount);
            edges[i] = (source, target, random.Next(0, maxWeight + 1));
        }

        // A few vertices are added explicitly before any edge, so insertion order differs from edge order.
        var isolated = Enumerable.Range(0, random.Next(0, 4)).Select(_ => random.Next(vertexCount)).ToArray();
        return new GraphShape(seed, vertexCount, edges, isolated);
    }

    public override string ToString() => $"seed {Seed}: {VertexCount} vertices, {Edges.Length} edges";
}

/// <summary>Maps a <see cref="GraphShape"/> onto a concrete vertex type.</summary>
internal sealed class VertexKind<TVertex>(string name, Func<int, Random, TVertex> map, IEqualityComparer<TVertex>? comparer)
    where TVertex : notnull
{
    public string Name { get; } = name;

    public IEqualityComparer<TVertex> Comparer { get; } = comparer ?? EqualityComparer<TVertex>.Default;

    public IEqualityComparer<TVertex>? ExplicitComparer { get; } = comparer;

    /// <summary>Creates a fresh vertex instance for id <paramref name="id"/> (fresh objects exercise the comparer).</summary>
    public TVertex Map(int id, Random random) => map(id, random);

    public override string ToString() => Name;
}

internal static class VertexKinds
{
    public static readonly VertexKind<int> Int = new("int", (id, _) => id * 3, null);

    public static readonly VertexKind<string> String = new("string", (id, _) => $"v{id}", null);

    public static readonly VertexKind<Cell> Struct = new("record struct", (id, _) => new Cell(id % 5, id / 5), null);

    public static readonly VertexKind<Node> Class = new(
        "class + comparer",
        (id, random) => new Node(random.Next(2) == 0 ? $"n{id}" : $"N{id}"),
        NodeNameComparer.Instance);
}
