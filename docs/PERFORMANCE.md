# Performance

This page reports measured performance of `Net.Code.Graph` against QuikGraph 2.5.0, the most widely used .NET graph library. Every number here comes from the BenchmarkDotNet reports in [`benchmarks/2026-12-13/`](benchmarks/2026-12-13/). The benchmark code is in `src/Net.Code.Graph.Benchmarks`.

## Setup

The runs used BenchmarkDotNet 0.15.8 on .NET 11.0.1 (x64 RyuJIT), Windows 11, Intel Core Ultra 7 268V, with 3 warm-up and 8 measured iterations in process. The graphs are a random sparse directed graph of 100,000 vertices with an average out-degree of 4 plus a ring that keeps it connected, a random directed acyclic graph (DAG) of the same size, and a 300 × 300 grid with cell weights from 1 to 9. All inputs are generated from fixed seeds, and both libraries receive the same edge objects. Reproduce the runs with:

```bash
dotnet run -c Release --project src/Net.Code.Graph.Benchmarks -- --filter '*'
```

## Results

The "warm" rows run the algorithm on a graph that was already built. For `Net.Code.Graph` this means the adjacency snapshot is cached, which is the normal situation when an application queries the same graph repeatedly. The cold-start rows build the graph from the edge list and run one query inside the measured time, so they include everything a one-off caller pays.

| Scenario (100,000 vertices unless stated) | QuikGraph | Net.Code.Graph | Speed-up | Memory vs QuikGraph |
|---|---:|---:|---:|---:|
| Build graph from 400k edges | 31.6 ms | 16.1 ms | 2.0× | 1.47× |
| Breadth-first search (BFS), warm | 27.8 ms | 1.45 ms | 19× | 0.08× |
| Depth-first search (DFS), warm | 21.7 ms | 1.43 ms | 15× | 0.11× |
| Dijkstra, single source, warm | 208 ms | 24.0 ms | 8.7× | 0.09× |
| Strongly connected components, warm | 47.4 ms | 5.4 ms | 8.8× | 0.09× |
| Topological sort of a DAG, warm | 16.5 ms | 2.2 ms | 7.6× | 0.11× |
| Grid 300 × 300 Dijkstra, warm | 63.4 ms | 9.1 ms | 6.9× | 0.04× |
| Grid 300 × 300 A*, warm | 87.7 ms | 10.4 ms | 8.4× | 0.04× |
| Build + Dijkstra, cold | 230 ms | 39.8 ms | 5.8× | 0.70× |
| Build + BFS, cold | 63.5 ms | 20.4 ms | 3.1× | 1.16× |
| Kruskal minimum spanning forest | 230 ms | 101 ms | 2.3× | 1.09× |
| Prim minimum spanning forest | 330 ms | 301 ms | 1.1× | 2.03× |

The implicit-search module (`Search`) solves the same grid without building a graph. With an enumerable neighbour function it takes 14.2 ms; with a span writer and a dense index it takes 11.5 ms and allocates as little as the explicit graph. That is about 5.5 times faster than QuikGraph on a graph QuikGraph would first have to build.

## Where the time goes

The gains come from a few design choices, recorded in [ADR 0003](decisions/0003-id-indexed-core-and-generic-costs.md). Vertices get dense integer ids, so algorithms index arrays instead of hashing vertices. Algorithms run on a compressed-sparse-row snapshot of the adjacency, which keeps neighbours contiguous in memory. Weight selectors and heuristics are passed as generic struct parameters, so the just-in-time compiler specializes each search loop. The priority queue is a 4-ary heap with lazy deletion. No algorithm recurses.

## Known gaps

Building a graph is twice as fast as QuikGraph but allocates 1.47 times as much memory, because the builder grows its arrays by doubling. Pre-sizing with the `(vertexCapacity, edgeCapacity)` constructor or `EnsureCapacity` avoids most of that.

Prim and Kruskal still use the previous dictionary-based implementation and have not been ported to the new core yet. Prim is about as fast as QuikGraph and uses twice the memory. The same applies to flow, matching, coloring, ranking, resilience, measurements and undirected structure analysis. Porting them is tracked as `P19.10` in [the implementation checklist](IMPLEMENTATION_CHECKLIST.json).

These numbers come from one machine. Treat ratios as indicative and rerun the suite on your own hardware before relying on a specific figure.
