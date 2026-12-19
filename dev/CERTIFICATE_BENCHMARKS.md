# Certificate checks: checker time against algorithm time

Recorded for the OpenSpec change `add-result-certificates` (task 6.3). This is an internal measurement, not a claim:
nothing on the user-facing site quotes it.

## Setup

- Benchmarks: `src/Net.Code.Graph.Benchmarks/VerificationBenchmarks.cs`; run with
  `dotnet run -c Release --project src/Net.Code.Graph.Benchmarks -- --filter *VerificationBenchmarks*`.
- Job: the project's default, in-process emit toolchain, 3 warmup and 8 measured iterations. That is a short job, so
  the error columns are wide on some rows; ratios are good to about ±15 %.
- Machine: Intel Core Ultra 7 268V, 8 cores, Windows 11 (10.0.26300), .NET 11.0.1, BenchmarkDotNet 0.15.8,
  2026-12-19. Two other agents were building and testing in other worktrees on the same machine during the run.
- Each class times the algorithm (baseline) and `Verify` on its precomputed result, on the same graph. Every checker
  accepted its result on these graphs (checked separately).

## Results

| Algorithm | Graph | Algorithm | `Verify` | Ratio | Allocated (algorithm / `Verify`) |
|---|---|---:|---:|---:|---|
| Dijkstra, single source | sparse random, 100,000 vertices, degree 4 | 38.7 ms | 59.0 ms | 1.54 | 3.7 MB / 55.5 MB |
| Topological sort | random DAG, 100,000 vertices, degree 4 | 3.67 ms | 18.9 ms | 5.17 | 1.2 MB / 19.4 MB |
| Strongly connected components | sparse random, 100,000 vertices, degree 4 | 7.64 ms | 34.9 ms | 4.58 | 3.2 MB / 28.1 MB |
| Kruskal minimum spanning forest | sparse random undirected, 100,000 vertices | 79.7 ms | 167.8 ms | 2.11 | 7.3 MB / 72.6 MB |
| Edmonds-Karp maximum flow | 100 × 100 grid | 1.81 ms | 1.59 ms | 0.88 | 3.6 MB / 2.5 MB |
| Hopcroft-Karp matching (with König cover check) | random bipartite, 2 × 50,000 vertices, degree 3 | 25.9 ms | 17.4 ms | 0.68 | 9.8 MB / 21.2 MB |
| Greedy coloring | sparse random undirected, 100,000 vertices | 5.43 ms | 18.3 ms | 3.39 | 2.8 MB / 20.4 MB |
| Bipartition | random bipartite, 2 × 50,000 vertices, degree 3 | 3.76 ms | 9.70 ms | 2.58 | 2.5 MB / 11.8 MB |

## Reading

The checkers run in the same complexity class as the algorithms but cost 1.5 to 5 times as much on the linear-time
algorithms. That is the price of the design decision to keep them independent of the id-indexed cores: they work on
the public graph interfaces with hash lookups and dictionaries instead of the algorithms' arrays, which also shows in
the allocations (up to 17 times). For the expensive algorithms (maximum flow, Hopcroft-Karp) the check is cheaper
than the algorithm. Verification is opt-in, so none of this affects callers who don't call `Verify`. If it ever
matters, the topological-sort, component and shortest-path checkers are the first candidates for array-based
lookups; that would not touch their independence from the algorithm cores.
