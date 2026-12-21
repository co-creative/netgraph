using Net.Code.Graph.Core;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

[NotInParallel]
public sealed class AllPairsParallelTests
{
    public static List<int> Seeds() => [.. Enumerable.Range(0, 60)];

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Parallel_all_pairs_equals_sequential_all_pairs(int seed)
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

        await Assert.That(parallel.Floyd).IsEqualTo(sequential.Floyd);
        await Assert.That(parallel.Johnson).IsEqualTo(sequential.Johnson);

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

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Parallel_all_pairs_with_int_costs_equals_sequential_on_negative_cycles_and_overflow(int seed)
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

        await Assert.That(Run(0)).IsEqualTo(Run(int.MaxValue));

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

    [Test]
    [Arguments(0)]
    [Arguments(int.MaxValue)]
    public async Task All_pairs_honours_a_cancelled_token(int threshold)
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3)]);
        using var source = new CancellationTokenSource();
        source.Cancel();
        var saved = (Parallelism.FloydWarshallVertexThreshold, Parallelism.JohnsonVertexThreshold);
        Parallelism.FloydWarshallVertexThreshold = Parallelism.JohnsonVertexThreshold = threshold;
        try
        {
            await Assert.That(() => graph.FloydWarshall(_ => 1, source.Token)).Throws<OperationCanceledException>();
            await Assert.That(() => graph.Johnson(_ => 1, source.Token)).Throws<OperationCanceledException>();
        }
        finally
        {
            (Parallelism.FloydWarshallVertexThreshold, Parallelism.JohnsonVertexThreshold) = saved;
        }
    }
}
