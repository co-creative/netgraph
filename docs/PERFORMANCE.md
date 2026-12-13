# Performance

This page reports measured performance of `Net.Code.Graph` against QuikGraph 2.5.0, an established .NET graph library. Every number here comes from the BenchmarkDotNet reports in [`benchmarks/2026-12-13/`](benchmarks/2026-12-13/). The benchmark code is in `src/Net.Code.Graph.Benchmarks`.

## Setup

The runs used BenchmarkDotNet 0.15.8 on .NET 11.0.1 (x64 RyuJIT), Windows 11, Intel Core Ultra 7 268V, with 3 warm-up and 8 measured iterations in process. The graphs are a random sparse directed graph of 100,000 vertices and 400,000 edges, where every vertex has one edge to its successor on a ring (keeping the graph strongly connected) and three edges to random vertices, a random directed acyclic graph (DAG) of the same size, and a 300 × 300 grid with cell weights from 1 to 9. All inputs are generated from fixed seeds, and both libraries receive the same edge objects. Reproduce the runs with:

```bash
dotnet run -c Release --project src/Net.Code.Graph.Benchmarks -- --filter '*'
```

## Results

The "warm" rows run the algorithm on a graph that was already built. For `Net.Code.Graph` this means the adjacency snapshot is cached, which is the normal situation when an application queries the same graph repeatedly. The cold-start rows build the graph from the edge list and run one query inside the measured time, so they include everything a one-off caller pays.

| Scenario (100,000 vertices unless stated) | QuikGraph | Net.Code.Graph | Speed-up | Memory vs QuikGraph |
|---|---:|---:|---:|---:|
| Build graph from 400,000 edges | 31.0 ms | 16.8 ms | 1.8× | 1.47× |
| Breadth-first search (BFS), warm | 19.9 ms | 1.51 ms | 13× | 0.08× |
| Depth-first search (DFS), warm | 22.8 ms | 2.12 ms | 11× | 0.11× |
| Dijkstra, single source, warm | 177 ms | 21.7 ms | 8.1× | 0.09× |
| Strongly connected components, warm | 46.3 ms | 4.75 ms | 9.8× | 0.09× |
| Topological sort of a DAG, warm | 15.4 ms | 2.06 ms | 7.5× | 0.11× |
| Grid 300 × 300 Dijkstra, warm | 58.2 ms | 10.1 ms | 5.8× | 0.04× |
| Grid 300 × 300 A*, warm | 71.9 ms | 9.6 ms | 7.5× | 0.04× |
| Build + Dijkstra, cold | 224 ms | 38.6 ms | 5.8× | 0.70× |
| Build + BFS, cold | 65.0 ms | 18.1 ms | 3.6× | 1.16× |
| Kruskal minimum spanning forest | 115 ms | 39.8 ms | 2.9× | 0.20× |
| Prim minimum spanning forest | 241 ms | 62.5 ms | 3.9× | 0.28× |

All figures come from the machine described under Setup; rerun the suite on your own hardware before relying on a ratio.

`Search`, the implicit-search module, solves the same grid without building a graph at all. The time depends on how the neighbor function hands over its results:

| Implicit grid search, 300 × 300 | Mean | Allocated |
|---|---:|---:|
| Neighbors as `IEnumerable`, hashed node table | 16.6 ms | 15.8 MB |
| Neighbors written into a span, hashed node table | 12.8 ms | 10.3 MB |
| Neighbors written into a span, dense index | 8.7 ms | 1.6 MB |

The simplest form, at 16.6 ms, is 3.5 times as fast as QuikGraph's Dijkstra on the grid graph it has already built (58.2 ms).

## Parallel algorithms

Betweenness and closeness centrality, PageRank, and the distance measurements (`DistanceMetrics`, `Radius`, `Diameter`) split their work over the processors once a graph reaches a measured size, on a machine with more than one processor. The results do not depend on it: every floating-point sum receives the same terms in the same order as on one processor, so the values are equal to the last bit whatever the number of processors. Centrality runs its per-source searches in batches, each into its own row, and then adds the rows to the totals in source order; PageRank gathers each vertex's incoming shares in ascending source order, the order in which a sequential pass adds them.

The thresholds come from the reports in [`benchmarks/2026-12-13/families/parallel/`](benchmarks/2026-12-13/families/parallel/), which run the sequential and the parallel path on the same sparse random graphs, with four edges per vertex, on the machine described under Setup (8 cores):

| Algorithm | Threshold | Below it | At or above it |
|---|---|---:|---:|
| `DistanceMetrics`, `Radius`, `Diameter` | 32 vertices | 16 vertices: parallel 0.90× of sequential | 32 vertices: 0.32×; 512 vertices: 0.16× |
| `CentralityMetrics` | 64 vertices | 32 vertices: parallel 2.27× of sequential | 64 vertices: 0.60×; 512 vertices: 0.24× |
| `PageRank` | 40,000 vertices plus edges | 20,000: parallel 1.40× of sequential | 40,000: 0.85×; 320,000: 0.54× |

At 16 vertices the parallel distance measurements saved about one microsecond in eleven, so the threshold sits at 32 vertices, the first size where the saving is large.

## Earlier reports

The reports in [`benchmarks/baseline/`](benchmarks/baseline/) were measured on the same machine with the earlier implementation, in which every graph was a dictionary of edge lists. They are kept for comparison.

## Where the time goes

The implementation uses the techniques below, recorded in a [decision record](../dev/decisions/0003-id-indexed-core-and-generic-costs.md); no benchmark isolates the effect of each one. Vertices get dense integer ids, so algorithms index arrays instead of hashing vertices. Algorithms run on a compressed-sparse-row snapshot of the adjacency, which keeps neighbors contiguous in memory. Weight selectors and heuristics are passed as generic struct parameters, so the just-in-time compiler specializes each search loop. The priority queue is a 4-ary heap with lazy deletion. No algorithm recurses.

## Known gaps

Building a graph allocates 37.75 MB against QuikGraph's 25.61 MB. A breakdown run, in [`BuildBenchmarks-breakdown.md`](benchmarks/2026-12-13/BuildBenchmarks-breakdown.md), splits that figure into three parts. Use that report for memory only: the machine was busy during the run, so its timings are not comparable with the table above.

| Part | Allocated | Cause |
|---|---:|---|
| Storage | 13.9 MB | Room for 100,000 vertices and 400,000 edges. |
| Growth | 5.5 MB | The vertex dictionary and arrays grow by doubling, because `Graph.CreateDirected` knows the edge count in advance but not the vertex count. |
| Argument checks | 18.3 MB | 48 bytes per edge: `AddEdge` checks `edge`, `edge.Source` and `edge.Target` with `ArgumentNullException.ThrowIfNull(object)`, which boxes value types. |

Removing the boxing and sizing the vertex storage from the input are open items; no saving is claimed until a benchmark shows it.

Flow, matching, coloring, ranking, resilience, measurements and undirected structure analysis still use the previous dictionary-based implementations and are not benchmarked yet. They will move to the core one family at a time; see [What's next](ROADMAP.md).

