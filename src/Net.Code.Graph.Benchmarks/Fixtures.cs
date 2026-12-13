namespace Net.Code.Graph.Benchmarks;

/// <summary>
/// Weighted edge shared by both libraries, so neither side pays for a weight lookup the other avoids.
/// </summary>
public readonly record struct WeightedEdge(int Source, int Target, double Weight) :
    Net.Code.Graph.IEdge<int>,
    QuikGraph.IEdge<int>;

/// <summary>
/// Deterministic graph fixtures. Every generator is seeded, so all runs see the same graph.
/// </summary>
public static class Fixtures
{
    /// <summary>
    /// A 4-connected <paramref name="side"/> x <paramref name="side"/> grid with small integer weights (1..9),
    /// both directions present. Vertex id is <c>y * side + x</c>.
    /// </summary>
    public static WeightedEdge[] Grid(int side)
    {
        var edges = new List<WeightedEdge>(side * side * 4);
        for (var y = 0; y < side; y++)
        {
            for (var x = 0; x < side; x++)
            {
                var v = (y * side) + x;
                if (x + 1 < side)
                {
                    edges.Add(new(v, v + 1, CellWeight(x + 1, y)));
                    edges.Add(new(v + 1, v, CellWeight(x, y)));
                }

                if (y + 1 < side)
                {
                    edges.Add(new(v, v + side, CellWeight(x, y + 1)));
                    edges.Add(new(v + side, v, CellWeight(x, y)));
                }
            }
        }

        return [.. edges];
    }

    /// <summary>Cost to enter cell (x, y).</summary>
    public static double CellWeight(int x, int y) => (((x * 7) + (y * 13)) % 9) + 1;

    /// <summary>
    /// A sparse random directed graph with <paramref name="vertexCount"/> vertices and about
    /// <paramref name="averageDegree"/> out-edges per vertex, weights in [1, 100).
    /// A ring 0 -> 1 -> ... -> n-1 -> 0 guarantees strong connectivity.
    /// </summary>
    public static WeightedEdge[] SparseRandom(int vertexCount, int averageDegree, int seed = 42)
    {
        var random = new Random(seed);
        var edges = new WeightedEdge[vertexCount * averageDegree];
        var i = 0;
        for (var v = 0; v < vertexCount; v++)
        {
            edges[i++] = new(v, (v + 1) % vertexCount, 1 + (random.NextDouble() * 99));
            for (var k = 1; k < averageDegree; k++)
            {
                edges[i++] = new(v, random.Next(vertexCount), 1 + (random.NextDouble() * 99));
            }
        }

        return edges;
    }

    /// <summary>A random DAG: every edge goes from a lower to a higher id.</summary>
    public static WeightedEdge[] RandomDag(int vertexCount, int averageDegree, int seed = 7)
    {
        var random = new Random(seed);
        var edges = new List<WeightedEdge>(vertexCount * averageDegree);
        for (var v = 0; v < vertexCount - 1; v++)
        {
            for (var k = 0; k < averageDegree; k++)
            {
                edges.Add(new(v, random.Next(v + 1, vertexCount), 1 + (random.NextDouble() * 99)));
            }
        }

        return [.. edges];
    }

    /// <summary>
    /// A random bipartite graph: left vertices <c>0..side-1</c>, right vertices <c>side..2*side-1</c>, and
    /// <paramref name="degree"/> edges from every left vertex to random right vertices.
    /// </summary>
    public static WeightedEdge[] Bipartite(int side, int degree, int seed = 11)
    {
        var random = new Random(seed);
        var edges = new WeightedEdge[side * degree];
        var i = 0;
        for (var left = 0; left < side; left++)
        {
            for (var k = 0; k < degree; k++)
            {
                edges[i++] = new(left, side + random.Next(side), 1);
            }
        }

        return edges;
    }

    /// <summary>
    /// The union of <paramref name="cycles"/> random Hamiltonian cycles over <paramref name="vertexCount"/> vertices:
    /// every vertex has an even degree and the graph is connected, so it has an Eulerian circuit.
    /// </summary>
    public static WeightedEdge[] EulerianCycles(int vertexCount, int cycles, int seed = 13)
    {
        var random = new Random(seed);
        var edges = new List<WeightedEdge>(vertexCount * cycles);
        var order = Enumerable.Range(0, vertexCount).ToArray();
        for (var c = 0; c < cycles; c++)
        {
            random.Shuffle(order);
            for (var i = 0; i < vertexCount; i++)
            {
                edges.Add(new(order[i], order[(i + 1) % vertexCount], 1));
            }
        }

        return [.. edges];
    }

    /// <summary><see cref="SparseRandom"/> without self-loops, for algorithms that reject them.</summary>
    public static WeightedEdge[] SparseRandomWithoutLoops(int vertexCount, int averageDegree, int seed = 42) =>
        [.. SparseRandom(vertexCount, averageDegree, seed).Where(edge => edge.Source != edge.Target)];
}
