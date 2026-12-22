## Why

On million-vertex graphs, single-source Dijkstra is slower than NetworKit's, the one task of the published comparison
that a competitor wins clearly. The roadmap also names two techniques, bottom-up breadth-first search and SIMD arithmetic
for PageRank. Prototypes on the comparison's graphs show which of the three plans hold.

## What Changes

- **Dijkstra without a heuristic uses a radix heap** when the cost type is a built-in integer, `float` or `double`. The
  result is the same in every detail: distances, parent edges, and the order in which ties settle.
- **PageRank runs all passes of a round in parallel,** not only the gathering pass. The scores of a round keep every bit.
- **Direction-optimizing search and gather instructions are not added:** measured, they do not pay (see the design).

No public API changes.

## Capabilities

### New Capabilities
- `search-performance`: which results a faster engine must preserve.

### Modified Capabilities
None.

## Impact

`Core/ShortestPathCore.cs`, a new `Core/RadixHeap.cs`, `Core/RankingCore.cs`. New benchmark reports, the performance page
and the roadmap. The published numbers were measured on another machine, so the whole comparison is measured again.

## Non-goals

A*, bidirectional and k-shortest-path searches keep the 4-ary heap: their priorities may go down, or they need to peek.
Parallel shortest paths (delta-stepping), which gives up the settle order.
