using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.Emit;

// BenchmarkDotNet 0.15 cannot yet resolve a net11.0 SDK for out-of-process runs, so benchmarks run in-process.
// Short but statistically sound defaults; pass BenchmarkDotNet arguments (for example --filter *Dijkstra*) to narrow.
var config = DefaultConfig.Instance
    .AddJob(Job.Default
        .WithToolchain(InProcessEmitToolchain.Instance)
        .WithWarmupCount(3)
        .WithIterationCount(8));

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config);
