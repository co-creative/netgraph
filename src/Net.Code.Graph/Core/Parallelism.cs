namespace Net.Code.Graph.Core;

/// <summary>
/// Sizes above which algorithms split independent work over threads. Each threshold comes from a BenchmarkDotNet
/// measurement reported in docs/PERFORMANCE.md; results never depend on whether the work ran in parallel.
/// </summary>
internal static class Parallelism
{
    /// <summary>
    /// Floyd-Warshall rows and Johnson sources run in parallel from this many vertices on. Settable so that tests can
    /// compare the parallel path with the sequential one on small graphs.
    /// </summary>
    internal static int AllPairsVertexThreshold { get; set; } = 96;

    /// <summary>Whether work of <paramref name="size"/> should run in parallel.</summary>
    internal static bool UseParallel(int size, int threshold) => size >= threshold && Environment.ProcessorCount > 1;
}
