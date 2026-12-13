namespace Net.Code.Graph.Core;

/// <summary>
/// Sizes above which algorithms split independent work over threads. Each threshold comes from a BenchmarkDotNet
/// measurement reported in docs/PERFORMANCE.md; results never depend on whether the work ran in parallel.
/// </summary>
internal static class Parallelism
{
    /// <summary>
    /// Floyd-Warshall relaxes the rows of a round in parallel from this many vertices on: measured break-even between
    /// 64 and 128 vertices (docs/benchmarks/2026-12-13/AllPairsBenchmarks.md). Settable so that tests can compare both paths.
    /// </summary>
    internal static int FloydWarshallVertexThreshold { get; set; } = 128;

    /// <summary>
    /// Johnson runs the searches from different sources in parallel from this many vertices on: measured faster from
    /// 32 vertices (docs/benchmarks/2026-12-13/AllPairsBenchmarks.md). Settable so that tests can compare both paths.
    /// </summary>
    internal static int JohnsonVertexThreshold { get; set; } = 32;

    /// <summary>Whether work of <paramref name="size"/> should run in parallel.</summary>
    internal static bool UseParallel(int size, int threshold) => size >= threshold && Environment.ProcessorCount > 1;
}
