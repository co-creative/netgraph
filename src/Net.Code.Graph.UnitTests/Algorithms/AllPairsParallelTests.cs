using Net.Code.Graph.Core;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

[Collection(ParallelismCollection.Name)]
public sealed class AllPairsParallelTests
{
    public static TheoryData<int> Seeds() => [.. Enumerable.Range(0, 60)];

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Parallel_all_pairs_equals_sequential_all_pairs(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 40);
        var random = new Random(seed);
        var graph = Graph.CreateDirected<int, WEdge<int>>(
            shape.Edges.Select(e => new WEdge<int>(e.Source, e.Target, random.Next(-1, 6))));
        foreach (var v in Enumerable.Range(0, shape.VertexCount))
        {
            graph.AddVertex(v);
        }

        var sequential = Run(int.MaxValue);
        var parallel = Run(0);

        Assert.Equal(sequential.Floyd, parallel.Floyd);
        Assert.Equal(sequential.Johnson, parallel.Johnson);

        (string Floyd, string Johnson) Run(int threshold)
        {
            var saved = (Parallelism.FloydWarshallVertexThreshold, Parallelism.JohnsonVertexThreshold);
            Parallelism.FloydWarshallVertexThreshold = Parallelism.JohnsonVertexThreshold = threshold;
            try
            {
                var floyd = graph.FloydWarshall(e => (double)e.Weight + 0.1);
                string johnson;
                try
                {
                    johnson = Describe(graph.Johnson(e => (double)e.Weight + 0.1));
                }
                catch (InvalidOperationException exception)
                {
                    johnson = exception.Message;
                }

                return (Describe(floyd), johnson);
            }
            finally
            {
                (Parallelism.FloydWarshallVertexThreshold, Parallelism.JohnsonVertexThreshold) = saved;
            }
        }

        string Describe(Net.Code.Graph.Algorithms.ShortestPaths.AllPairsShortestPathResult<int, WEdge<int>, double> result)
        {
            var text = new System.Text.StringBuilder($"{result.HasNegativeCycle};");
            foreach (var s in graph.Vertices)
            {
                foreach (var t in graph.Vertices)
                {
                    text.Append(result.TryGetDistance(s, t, out var d) ? BitConverter.DoubleToInt64Bits(d).ToString(System.Globalization.CultureInfo.InvariantCulture) : "-").Append(',');
                    if (!result.HasNegativeCycle)
                    {
                        text.Append(result.PathBetween(s, t)?.ToString()).Append(';');
                    }
                }
            }

            return text.ToString();
        }
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Parallel_all_pairs_with_int_costs_equals_sequential_on_negative_cycles_and_overflow(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 12);
        var random = new Random(seed);
        var graph = Graph.CreateDirected<int, WEdge<int>>(
            shape.Edges.Select(e => new WEdge<int>(e.Source, e.Target, random.Next(3) switch
            {
                0 => int.MaxValue / 2,
                1 => -(int.MaxValue / 2),
                _ => random.Next(-3, 4),
            })));

        Assert.Equal(Run(int.MaxValue), Run(0));

        string Run(int threshold)
        {
            var saved = (Parallelism.FloydWarshallVertexThreshold, Parallelism.JohnsonVertexThreshold);
            Parallelism.FloydWarshallVertexThreshold = Parallelism.JohnsonVertexThreshold = threshold;
            try
            {
                return Outcome(() => graph.FloydWarshall(e => e.Weight)) + "|" + Outcome(() => graph.Johnson(e => e.Weight));
            }
            finally
            {
                (Parallelism.FloydWarshallVertexThreshold, Parallelism.JohnsonVertexThreshold) = saved;
            }
        }

        string Outcome(Func<Net.Code.Graph.Algorithms.ShortestPaths.AllPairsShortestPathResult<int, WEdge<int>, int>> run)
        {
            try
            {
                var result = run();
                if (result.HasNegativeCycle)
                {
                    return "negative cycle";
                }

                var text = new System.Text.StringBuilder();
                foreach (var s in graph.Vertices)
                {
                    foreach (var t in graph.Vertices)
                    {
                        text.Append(result.TryGetDistance(s, t, out var d) ? d.ToString(System.Globalization.CultureInfo.InvariantCulture) : "-").Append(',');
                    }
                }

                return text.ToString();
            }
            catch (Exception exception)
            {
                return exception.GetType().Name;
            }
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(int.MaxValue)]
    public void All_pairs_honours_a_cancelled_token(int threshold)
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3)]);
        using var source = new CancellationTokenSource();
        source.Cancel();
        var saved = (Parallelism.FloydWarshallVertexThreshold, Parallelism.JohnsonVertexThreshold);
        Parallelism.FloydWarshallVertexThreshold = Parallelism.JohnsonVertexThreshold = threshold;
        try
        {
            Assert.ThrowsAny<OperationCanceledException>(() => graph.FloydWarshall(_ => 1, source.Token));
            Assert.ThrowsAny<OperationCanceledException>(() => graph.Johnson(_ => 1, source.Token));
        }
        finally
        {
            (Parallelism.FloydWarshallVertexThreshold, Parallelism.JohnsonVertexThreshold) = saved;
        }
    }
}

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ParallelismCollection
{
    public const string Name = "Parallelism thresholds";
}
