## Why

On generated graphs with 32 edges per vertex, NetworKit was faster than the library in Dijkstra (Kronecker) and PageRank
(Kronecker and uniform random). The numbers for the other algorithm families came from another machine with 8 cores.

## What Changes

- **Dijkstra loads the weights of the next edges ahead of time.**
- **PageRank builds its incoming lists in parallel.**
- **Two thresholds for parallel work go up:** centrality from 64 to 128 vertices, Floyd-Warshall from 128 to 256.
- **All family, threshold and all-pairs tables are measured again** on the machine of the other tables.

No result changes, and no public API.

## Impact

`Core/ShortestPathCore.cs`, `Core/RankingCore.cs`, `Core/Parallelism.cs`, a new `Core/Prefetch.cs`; the library allows
unsafe code for that one file. Reports and the performance, complexity and ranking pages.
