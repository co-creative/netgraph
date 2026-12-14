# Performance

This page reports measured performance of `Net.Code.Graph` against QuikGraph 2.5.0, an established .NET graph library, and against rustworkx, igraph and NetworKit, graph libraries for Python with cores written in Rust, C and C++. Every .NET number here comes from the BenchmarkDotNet reports in [`benchmarks/2026-12-13/`](benchmarks/2026-12-13/); the Python numbers come from the timing script described under [Against libraries in other languages](#against-libraries-in-other-languages). The benchmark code is in `src/Net.Code.Graph.Benchmarks`.

## Setup

The runs used BenchmarkDotNet 0.15.8 on .NET 11.0.1 (x64 RyuJIT), Windows 11, Intel Core Ultra 7 268V, with 3 warm-up and 8 measured iterations in process. The graphs are a random sparse directed graph of 100,000 vertices and 400,000 edges, where every vertex has one edge to its successor on a ring (keeping the graph strongly connected) and three edges to random vertices, a random directed acyclic graph (DAG) of the same size, and a 300 × 300 grid with cell weights from 1 to 9. All inputs are generated from fixed seeds, and both libraries receive the same edge objects. Reproduce the runs with:

```bash
dotnet run -c Release --project src/Net.Code.Graph.Benchmarks -- --filter '*'
```

## Results

The "warm" rows run the algorithm on a graph that was already built. For `Net.Code.Graph` this means the adjacency snapshot is cached, which is the normal situation when an application queries the same graph repeatedly. The cold-start rows build the graph from the edge list and run one query inside the measured time, so they include everything a one-off caller pays.

| Scenario (100,000 vertices unless stated) | QuikGraph | Net.Code.Graph | Speed-up | Memory vs QuikGraph |
|---|---:|---:|---:|---:|
| Build graph from 400,000 edges | 33.1 ms | 12.5 ms | 2.7× | 0.76× |
| Breadth-first search (BFS), warm | 19.9 ms | 1.51 ms | 13× | 0.08× |
| Depth-first search (DFS), warm | 22.8 ms | 2.12 ms | 11× | 0.11× |
| Dijkstra, single source, warm | 177 ms | 21.7 ms | 8.1× | 0.09× |
| Strongly connected components, warm | 46.3 ms | 4.75 ms | 9.8× | 0.09× |
| Topological sort of a DAG, warm | 15.4 ms | 2.06 ms | 7.5× | 0.11× |
| Grid 300 × 300 Dijkstra, warm | 58.2 ms | 10.1 ms | 5.8× | 0.04× |
| Grid 300 × 300 A*, warm | 71.9 ms | 9.6 ms | 7.5× | 0.04× |
| Build + Dijkstra, cold | 313 ms | 48.9 ms | 6.4× | 0.42× |
| Build + BFS, cold | 77.3 ms | 18.8 ms | 4.1× | 0.66× |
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

## Other algorithm families

Flow, matching, coloring, Eulerian traversal, measurements, ranking and resilience moved from dictionary-based implementations to the id-indexed core. Each was measured on one representative graph before and after the move, on the machine described under Setup; the reports are in [`families/before`](benchmarks/2026-12-13/families/before/FlowBenchmarks.md) and [`families/after`](benchmarks/2026-12-13/families/after/FlowBenchmarks.md), one file per family.

| Algorithm and graph | Before | After | Speed-up | Allocated before | Allocated after |
|---|---:|---:|---:|---:|---:|
| `EdmondsKarpMaxFlow`, directed 100 × 100 grid, corner to corner | 45.91 ms | 1.84 ms | 25× | 15.32 MB | 3.60 MB |
| `GreedyMaximalMatching`, bipartite, 50,000 vertices per side, degree 3 | 4.93 ms | 1.77 ms | 2.8× | 7.61 MB | 2.54 MB |
| `HopcroftKarp`, same graph | 96.2 ms | 22.0 ms | 4.4× | 38.95 MB | 8.09 MB |
| `GreedyColoring`, undirected, 100,000 vertices, about 400,000 edges, no self-loops | 56.95 ms | 6.24 ms | 9.1× | 16.62 MB | 2.84 MB |
| `EulerianTraversal`, undirected, 100,000 vertices, four random cycles through all of them | 283.0 ms | 26.7 ms | 10.6× | 66.4 MB | 15.36 MB |
| `InDegrees`, directed, 100,000 vertices, 400,000 edges | 12.95 ms | 1.52 ms | 8.5× | 7.68 MB | 2.45 MB |
| `DistanceMetrics`, directed, 1,000 vertices, 4,000 edges | 197.0 ms | 24.1 ms | 8.2× | 32.83 MB | 0.31 MB |
| `DistanceMetrics`, undirected, same edges | 488.9 ms | 39.8 ms | 12.3× | 314.64 MB | 0.68 MB |
| `PageRank`, directed, 100,000 vertices, 400,000 edges | 95.8 ms | 19.0 ms | 5.1× | 35.63 MB | 7.58 MB |
| `CentralityMetrics`, directed, 2,000 vertices, 8,000 edges | 362.5 ms | 43.9 ms | 8.3× | 415.52 MB | 2.47 MB |
| `CentralityMetrics`, undirected, same edges | 511.5 ms | 68.7 ms | 7.4× | 460.36 MB | 2.47 MB |
| `ConnectivityResilience`, undirected, 40 vertices, 160 edges | 144.5 ms | 0.76 ms | 190× | 287.16 MB | 0.06 MB |

The `DistanceMetrics`, `PageRank` and `CentralityMetrics` rows include the parallel work described in the next section, on 8 cores; the sequential rows of the threshold reports show the single-thread times at smaller sizes. The `ConnectivityResilience` row also includes an algorithmic change: vertex connectivity follows Even's algorithm and checks fewer vertex pairs, edge connectivity computes flows from one vertex only, and each flow stops once it reaches the best value found so far. The results are the same as before; randomized differential tests compare every family with the earlier implementation.

## Parallel algorithms

Betweenness and closeness centrality, PageRank, and the distance measurements (`DistanceMetrics`, `Radius`, `Diameter`) split their work over the processors once a graph reaches a measured size, on a machine with more than one processor. The results do not depend on it: every floating-point sum receives the same terms in the same order as on one processor, so the values are equal to the last bit whatever the number of processors. Centrality runs its per-source searches in batches, each into its own row, and then adds the rows to the totals in source order; PageRank gathers each vertex's incoming shares in ascending source order, the order in which a sequential pass adds them.

The thresholds come from three reports, [distance measurements](benchmarks/2026-12-13/families/parallel/DistanceMetricsThresholdBenchmarks.md), [centrality](benchmarks/2026-12-13/families/parallel/CentralityThresholdBenchmarks.md) and [PageRank](benchmarks/2026-12-13/families/parallel/PageRankThresholdBenchmarks.md), which run the sequential and the parallel path on the same sparse random graphs, with four edges per vertex, on the machine described under Setup (8 cores):

| Algorithm | Threshold | Below it | At or above it |
|---|---|---:|---:|
| `DistanceMetrics`, `Radius`, `Diameter` | 32 vertices | 16 vertices: parallel 0.90× of sequential | 32 vertices: 0.32×; 512 vertices: 0.16× |
| `CentralityMetrics` | 64 vertices | 32 vertices: parallel 2.27× of sequential | 64 vertices: 0.60×; 512 vertices: 0.24× |
| `PageRank` | 40,000 vertices plus edges | 20,000: parallel 1.40× of sequential | 40,000: 0.85×; 320,000: 0.54× |

At 16 vertices the parallel distance measurements saved about one microsecond in eleven, so the threshold sits at 32 vertices, the first size where the saving is large.

## Parallel all-pairs shortest paths

Floyd-Warshall and Johnson split their work over threads on larger graphs, and give the same result as a sequential run, bit for bit. [`AllPairsBenchmarks.md`](benchmarks/2026-12-13/AllPairsBenchmarks.md) measures both on sparse random directed graphs with four edges per vertex, run sequentially and in parallel on 8 cores. Johnson, which runs one Dijkstra search per source vertex, is slightly faster in parallel at 32 vertices (25 µs against 30 µs) and 3.8 times as fast at 256 vertices (2.4 ms against 9.0 ms), so it runs in parallel from 32 vertices on. Floyd-Warshall can only split each of its |V| rounds, and the cost of starting a round in parallel outweighs the gain below about 100 vertices: at 64 vertices the parallel run takes 560 µs against 308 µs, at 128 vertices 2.0 ms against 2.4 ms, and at 256 vertices 8.0 ms against 17.4 ms. It runs in parallel from 128 vertices on.

## Against libraries in other languages

The same four tasks ran in rustworkx 0.18.1, python-igraph 1.0.0 and NetworKit 11.3 from Python 3.14, and in Net.Code.Graph, on two graphs from the Stanford Network Analysis Project (SNAP): the Pennsylvania road network (1,088,092 vertices, 3,083,796 directed edges, both directions of every road) and the Google web graph (875,713 vertices, 5,105,039 edges). Every library read the same edge list, with the integer weight `((7 · source + 13 · target) mod 9) + 1`, and searched from vertex 0; building the graph was not timed. The Python side reports the median of seven runs after one warm-up, measured with `time.perf_counter` ([`python.md`](benchmarks/2026-12-13/cross-library/python.md)); the .NET side is a BenchmarkDotNet run on the same machine ([`dotnet.md`](benchmarks/2026-12-13/cross-library/dotnet.md)). The scripts that download the graphs and time the Python libraries are in `src/Net.Code.Graph.Benchmarks/CrossLibrary`.

| Graph and task | rustworkx | igraph | NetworKit | Net.Code.Graph |
|---|---:|---:|---:|---:|
| Road network, breadth-first search | 123 ms | 121 ms | 98 ms | 26 ms |
| Road network, Dijkstra to every vertex | 436 ms | 627 ms | 219 ms | 265 ms |
| Road network, strongly connected components | 171 ms | 373 ms | 146 ms | 62 ms |
| Road network, PageRank | 720 ms | 858 ms | 289 ms | 292 ms |
| Web graph, breadth-first search | 114 ms | 113 ms | 95 ms | 23 ms |
| Web graph, Dijkstra to every vertex | 388 ms | 710 ms | 283 ms | 325 ms |
| Web graph, strongly connected components | 513 ms | 453 ms | 174 ms | 164 ms |
| Web graph, PageRank | 1,077 ms | 693 ms | 938 ms | 411 ms |

The comparison is not exact in three places. The Python libraries return their results as Python objects, and converting a million entries is part of their time; this weighs most on breadth-first search, where rustworkx and igraph return lists. rustworkx takes the edge weight from a Python function, called once per edge. PageRank stops at a different point in each library: igraph solves the system with PRPACK, the others iterate until a tolerance of 10⁻⁶ that each library measures in its own way, so those rows compare runs, not the same amount of work. NetworKit and Net.Code.Graph both use all 8 cores for PageRank. Within those limits, Net.Code.Graph is the fastest of the four in breadth-first search and strongly connected components, and NetworKit is faster than it in single-source Dijkstra, by 17 % on the road network and 13 % on the web graph. The Dijkstra run on the road network varied more than the others (standard deviation 37 ms).

## Earlier reports

The reports in [`benchmarks/baseline/`](benchmarks/baseline/) were measured on the same machine with the earlier implementation, in which every graph was a dictionary of edge lists. They are kept for comparison.

## Where the time goes

The implementation uses the techniques below, recorded in a [decision record](../dev/decisions/0003-id-indexed-core-and-generic-costs.md); no benchmark isolates the effect of each one. Vertices get dense integer ids, so algorithms index arrays instead of hashing vertices. Algorithms run on a compressed-sparse-row snapshot of the adjacency, which keeps neighbors contiguous in memory. Weight selectors and heuristics are passed as generic struct parameters, so the just-in-time compiler specializes each search loop. The priority queue is a 4-ary heap with lazy deletion. No algorithm recurses.

## Known gaps

Building a graph used to allocate more than QuikGraph: 37.75 MB against 25.61 MB. A breakdown run, in [`BuildBenchmarks-breakdown.md`](benchmarks/2026-12-13/BuildBenchmarks-breakdown.md), traced 18.3 MB of that to the argument checks in `AddEdge`, which boxed every value-type edge and vertex. The checks now box nothing, and the build allocates 20.4 MB against QuikGraph's 26.9 MB. The rest is storage (13.9 MB for 100,000 vertices and 400,000 edges) and growth: `Graph.CreateDirected` knows the edge count in advance but not the vertex count, so the vertex storage grows by doubling.

