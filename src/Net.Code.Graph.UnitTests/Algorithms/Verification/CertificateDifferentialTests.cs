using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

/// <summary>
/// Every checker accepts the result of every algorithm that produces its result type, on 500 seeded random
/// multigraphs (parallel edges, self-loops, isolated vertices, ties), for value-type and class vertices.
/// </summary>
/// <remarks>
/// A* runs with a zero heuristic: with an informative heuristic it settles vertices out of distance order, and the
/// early-stop check cannot prove such a result (see <see cref="ShortestPathVerificationTests"/>).
/// </remarks>
public sealed class CertificateDifferentialTests
{
    private const int Seeds = 500;

    public static List<int> SeedData()
    {
        var data = new List<int>();
        for (var seed = 0; seed < Seeds; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Int_vertices_verify(int seed) => await AssertAllVerify(seed, VertexKinds.Int);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Class_vertices_with_comparer_verify(int seed) => await AssertAllVerify(seed, VertexKinds.Class);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Assignments_verify(int seed)
    {
        var random = new Random(seed);
        var costs = new int[random.Next(0, 8), random.Next(0, 8)];
        for (var i = 0; i < costs.GetLength(0); i++)
        {
            for (var j = 0; j < costs.GetLength(1); j++)
            {
                costs[i, j] = random.Next(-9, 10);
            }
        }

        await Expect(CertificateClaim.Optimal, Assignment.Hungarian(costs).Verify(costs));
    }

    private static async Task AssertAllVerify<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var random = new Random(seed);
        var shape = GraphShape.Create(seed);
        var directed = shape.ToDirected(kind);
        var undirected = shape.ToUndirected(kind);
        var vertices = directed.Vertices.ToArray();
        var source = vertices[random.Next(vertices.Length)];
        var goal = vertices[random.Next(vertices.Length)];
        static int Weight(WEdge<TVertex> edge) => edge.Weight;
        static int Signed(WEdge<TVertex> edge) => edge.Weight - 1;
        static double Real(WEdge<TVertex> edge) => (edge.Weight * 0.3) + 0.1;

        await ShortestPaths(directed, undirected, source, goal);

        var bellmanFord = directed.BellmanFord(source, Signed);
        await Expect(bellmanFord.HasNegativeCycle ? CertificateClaim.Witnessed : CertificateClaim.Optimal, bellmanFord.Verify(directed, Signed));
        var floydWarshall = directed.FloydWarshall(Signed);
        await Expect(floydWarshall.HasNegativeCycle ? CertificateClaim.Witnessed : CertificateClaim.Optimal, floydWarshall.Verify(directed, Signed));
        await Expect(CertificateClaim.Optimal, directed.FloydWarshall(Real).Verify(directed, Real));
        await Expect(CertificateClaim.Optimal, directed.Johnson(Weight).Verify(directed, Weight));
        if (!floydWarshall.HasNegativeCycle)
        {
            await Expect(CertificateClaim.Optimal, directed.Johnson(Signed).Verify(directed, Signed));
        }

        var position = vertices.Select((vertex, index) => (vertex, index)).ToDictionary(pair => pair.vertex, pair => pair.index, kind.Comparer);
        var dag = Graph.CreateDirected<TVertex, WEdge<TVertex>>(
            directed.Edges.Where(edge => position[edge.Source] < position[edge.Target]), kind.ExplicitComparer);
        if (dag.VertexCount > 0)
        {
            var dagSource = dag.Vertices.First();
            await Expect(CertificateClaim.Optimal, dag.DagShortestPaths(dagSource, Signed).Verify(dag, Signed));
        }

        var order = directed.TopologicalSort();
        await Expect(order.HasCycle ? CertificateClaim.Witnessed : CertificateClaim.Optimal, order.Verify(directed));
        await Expect(CertificateClaim.Optimal, directed.WeaklyConnectedComponents().Verify(directed, ComponentKind.Weak));
        await Expect(CertificateClaim.Optimal, directed.StronglyConnectedComponents().Verify(directed, ComponentKind.Strong));
        await Expect(CertificateClaim.Optimal, undirected.ConnectedComponents().Verify(undirected));

        if (vertices.Length > 1)
        {
            var sink = vertices.Where(v => !kind.Comparer.Equals(v, source)).ElementAt(random.Next(vertices.Length - 1));
            await Expect(CertificateClaim.Optimal, directed.EdmondsKarpMaxFlow(source, sink, Real).Verify(directed, Real));
        }

        await Expect(CertificateClaim.Optimal, undirected.KruskalMinimumSpanningForest(Signed).Verify(undirected, Signed));
        await Expect(CertificateClaim.Optimal, undirected.PrimMinimumSpanningForest(Real).Verify(undirected, Real));
        await Expect(CertificateClaim.Feasible, undirected.GreedyMaximalMatching().Verify(undirected));
        var bipartition = undirected.Bipartition();
        await Expect(bipartition.IsBipartite ? CertificateClaim.Optimal : CertificateClaim.Witnessed, bipartition.Verify(undirected));
        var loopless = shape.WithoutSelfLoops().ToUndirected(kind);
        await Expect(CertificateClaim.Feasible, loopless.GreedyColoring().Verify(loopless));

        var (bipartiteShape, leftCount) = GraphShape.Bipartite(seed);
        var bipartite = bipartiteShape.WithoutSelfLoops().ToUndirected(kind);
        var left = new HashSet<TVertex>(Enumerable.Range(0, leftCount).Select(id => kind.Map(id, new Random(seed))), kind.Comparer);
        if (bipartite.Edges.All(edge => left.Contains(edge.Source) != left.Contains(edge.Target)))
        {
            await Expect(CertificateClaim.Optimal, bipartite.HopcroftKarpMaximumBipartiteMatching(left.Contains).Verify(bipartite));
        }

        await Isomorphisms(shape, kind, random);
    }

    private static async Task ShortestPaths<TVertex>(
        DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> directed, UndirectedGraph<TVertex, WEdge<TVertex>> undirected, TVertex source, TVertex goal)
        where TVertex : notnull
    {
        static int Weight(WEdge<TVertex> edge) => edge.Weight;
        static double Real(WEdge<TVertex> edge) => (edge.Weight * 0.3) + 0.1;
        static int Unit(WEdge<TVertex> edge) => 1;

        await Expect(CertificateClaim.Optimal, directed.ShortestPaths(source).Verify(directed, Unit));
        await Expect(CertificateClaim.Optimal, undirected.ShortestPaths(source).Verify(undirected, Unit));
        await Expect(CertificateClaim.Optimal, directed.Dijkstra(source, Weight).Verify(directed, Weight));
        await Expect(CertificateClaim.Optimal, undirected.Dijkstra(source, Real).Verify(undirected, Real));
        await Expect(CertificateClaim.Optimal, directed.ShortestPaths(source, Real).Verify(directed, Real));
        await Expect(CertificateClaim.Optimal, directed.AStar(source, goal, Weight, _ => 0).Verify(directed, Weight));
        await Expect(CertificateClaim.Optimal, undirected.AStar(source, goal, Real, _ => 0d).Verify(undirected, Real));
    }

    private static async Task Isomorphisms<TVertex>(GraphShape shape, VertexKind<TVertex> kind, Random random)
        where TVertex : notnull
    {
        var permutation = Enumerable.Range(0, shape.VertexCount).ToArray();
        random.Shuffle(permutation);
        var relabelled = shape with
        {
            Edges = [.. shape.Edges.Reverse().Select(edge => (permutation[edge.Source], permutation[edge.Target], edge.Weight))],
            IsolatedFirst = [.. shape.IsolatedFirst.Select(id => permutation[id])],
        };

        var directed = shape.ToDirected(kind);
        var directedImage = relabelled.ToDirected(kind);
        await Expect(CertificateClaim.Witnessed, directed.FindIsomorphism(directedImage).Verify(directed, directedImage));

        var undirected = shape.ToUndirected(kind);
        var undirectedImage = relabelled.ToUndirected(kind);
        await Expect(CertificateClaim.Witnessed, undirected.FindIsomorphism(undirectedImage).Verify(undirected, undirectedImage));

        if (shape.Edges.Length > 0)
        {
            var smaller = (shape with { Edges = shape.Edges[1..] }).ToUndirected(kind);
            var verification = undirected.FindIsomorphism(smaller).Verify(undirected, smaller);
            await Assert.That(verification.IsValid).IsFalse();
            await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Unverifiable);
        }
    }

    private static async Task Expect<TVertex, TEdge>(CertificateClaim claim, VerificationResult<TVertex, TEdge> verification)
    {
        await Assert.That(verification.IsValid).IsTrue();
        await Assert.That(verification.Claim).IsEqualTo(claim);
    }
}
