
namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Edge with an explicit weight, used by the differential tests. <see cref="Id"/> tells parallel edges with the same
/// weight apart, so that comparing edge sequences also checks which of them was chosen.
/// </summary>
internal readonly record struct WEdge<TVertex>(TVertex Source, TVertex Target, int Weight, int Id = 0) : IEdge<TVertex>;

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

    /// <summary>
    /// A larger random multigraph with exactly <paramref name="vertexCount"/> vertices and about
    /// <paramref name="averageDegree"/> edges per vertex, including parallel edges, self-loops and isolated vertices.
    /// </summary>
    public static GraphShape Sized(int seed, int vertexCount, int averageDegree, int maxWeight = 50)
    {
        var random = new Random(seed);
        var edges = new (int, int, int)[vertexCount * averageDegree];
        for (var i = 0; i < edges.Length; i++)
        {
            // A tenth of the vertices get no edge of their own; a few edges are self-loops.
            var source = random.Next(vertexCount - (vertexCount / 10));
            var target = random.Next(20) == 0 ? source : random.Next(vertexCount - (vertexCount / 10));
            edges[i] = (source, target, random.Next(0, maxWeight + 1));
        }

        return new GraphShape(seed, vertexCount, edges, [vertexCount - 1]);
    }

    /// <summary>
    /// A connected multigraph: a random spanning tree plus extra edges, some of them parallel edges and self-loops.
    /// </summary>
    public static GraphShape Connected(int seed, int maxVertices = 14)
    {
        var random = new Random(seed);
        var vertexCount = random.Next(1, maxVertices + 1);
        var edges = new List<(int, int, int)>();
        for (var v = 1; v < vertexCount; v++)
        {
            edges.Add((random.Next(v), v, random.Next(0, 5)));
        }

        var extra = random.Next(0, vertexCount * 2);
        for (var i = 0; i < extra; i++)
        {
            var source = random.Next(vertexCount);
            var target = random.Next(12) == 0 ? source : random.Next(vertexCount);
            edges.Add((source, target, random.Next(0, 5)));
        }

        random.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(edges));
        return new GraphShape(seed, vertexCount, [.. edges], []);
    }

    /// <summary>
    /// A bipartite multigraph: vertices <c>0..LeftCount-1</c> on the left, the rest on the right. One shape in ten also
    /// has an edge inside a partition.
    /// </summary>
    public static (GraphShape Shape, int LeftCount) Bipartite(int seed, int maxSide = 12)
    {
        var random = new Random(seed);
        var left = random.Next(0, maxSide + 1);
        var right = random.Next(0, maxSide + 1);
        var vertexCount = Math.Max(1, left + right);
        var edges = new List<(int, int, int)>();
        if (left > 0 && right > 0)
        {
            var count = random.Next(0, left * right * 2);
            for (var i = 0; i < count; i++)
            {
                var l = random.Next(left);
                var r = left + random.Next(right);
                edges.Add(random.Next(2) == 0 ? (l, r, 1) : (r, l, 1));
            }
        }

        if (random.Next(10) == 0)
        {
            var v = random.Next(vertexCount);
            edges.Insert(random.Next(edges.Count + 1), (v, random.Next(3) == 0 ? v : random.Next(vertexCount), 1));
        }

        var isolated = Enumerable.Range(0, random.Next(0, 3)).Select(_ => random.Next(vertexCount)).ToArray();
        return (new GraphShape(seed, vertexCount, [.. edges], isolated), left);
    }

    /// <summary>
    /// Closed random walks, so most shapes have an Eulerian circuit; some lose one edge (an Eulerian path), some get a
    /// second, separate walk (disconnected) and some an extra edge (no traversal).
    /// </summary>
    public static GraphShape Eulerian(int seed, int maxVertices = 16)
    {
        var random = new Random(seed);
        var vertexCount = random.Next(1, maxVertices + 1);
        var edges = new List<(int, int, int)>();
        AddClosedWalk(0);
        switch (random.Next(5))
        {
            case 0 when edges.Count > 0:
                edges.RemoveAt(random.Next(edges.Count));
                break;
            case 1:
                AddClosedWalk(random.Next(vertexCount));
                break;
            case 2:
                edges.Add((random.Next(vertexCount), random.Next(vertexCount), 0));
                break;
        }

        var isolated = Enumerable.Range(0, random.Next(0, 3)).Select(_ => random.Next(vertexCount)).ToArray();
        return new GraphShape(seed, vertexCount, [.. edges], isolated);

        void AddClosedWalk(int start)
        {
            var length = random.Next(0, vertexCount * 3);
            var current = start;
            for (var i = 0; i < length; i++)
            {
                var next = random.Next(8) == 0 ? current : random.Next(vertexCount);
                edges.Add(random.Next(2) == 0 ? (current, next, 0) : (next, current, 0));
                current = next;
            }

            if (current != start)
            {
                edges.Add((current, start, 0));
            }
        }
    }

    /// <summary>The same shape without self-loops.</summary>
    public GraphShape WithoutSelfLoops() => this with { Edges = [.. Edges.Where(edge => edge.Source != edge.Target)] };

    /// <summary>Builds a directed graph: the isolated-first vertices, then the edges, then any remaining vertex.</summary>
    public DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> ToDirected<TVertex>(VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var graph = Graph.CreateDirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
        Fill(kind, graph.AddVertex, graph.AddEdge);
        return graph;
    }

    /// <summary>Builds an undirected graph: the isolated-first vertices, then the edges, then any remaining vertex.</summary>
    public UndirectedGraph<TVertex, WEdge<TVertex>> ToUndirected<TVertex>(VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var graph = Graph.CreateUndirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
        Fill(kind, graph.AddVertex, graph.AddEdge);
        return graph;
    }

    private void Fill<TVertex>(VertexKind<TVertex> kind, Func<TVertex, bool> addVertex, Func<WEdge<TVertex>, bool> addEdge)
        where TVertex : notnull
    {
        var random = new Random(Seed);
        foreach (var id in IsolatedFirst)
        {
            addVertex(kind.Map(id, random));
        }

        for (var i = 0; i < Edges.Length; i++)
        {
            var (source, target, weight) = Edges[i];
            addEdge(new WEdge<TVertex>(kind.Map(source, random), kind.Map(target, random), weight, i));
        }

        for (var id = 0; id < VertexCount; id++)
        {
            addVertex(kind.Map(id, random));
        }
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

/// <summary>Compares a frozen oracle with the library: the same value, or the same exception.</summary>
internal static class Outcome
{
    /// <summary>
    /// Runs both functions. When the oracle throws, the library must throw the same exception type with the same message
    /// (which includes the parameter name); otherwise <paramref name="assertEqual"/> compares the two values.
    /// </summary>
    public static async Task AssertSame<TExpected, TActual>(Func<TExpected> expected, Func<TActual> actual, Func<TExpected, TActual, Task> assertEqual)
    {
        TExpected value;
        try
        {
            value = expected();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            Exception? actualError = null;
            try
            {
                actual();
            }
            catch (Exception caught)
            {
                actualError = caught;
            }

            await Assert.That(actualError).IsNotNull();
            await Assert.That(actualError!.GetType()).IsEqualTo(error.GetType());
            await Assert.That(actualError.Message).IsEqualTo(error.Message);
            return;
        }

        await assertEqual(value, actual());
    }

    /// <summary>Compares two values with their default equality, as xUnit's <c>Assert.Equal</c> did.</summary>
    public static async Task Equal<T>(T expected, T actual) => await Assert.That(actual).IsEqualTo(expected);
}
