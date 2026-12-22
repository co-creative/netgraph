# What's next

This page lists planned work. It has no dates, and the order can change; the [release notes](RELEASE_NOTES.md) list what has shipped. If something you need is missing, open an issue on [GitHub](https://github.com/co-creative/netgraph/issues).

## Speed and memory

Every algorithm family runs on the id-indexed core described in [Performance](PERFORMANCE.md). On million-vertex graphs, single-source Dijkstra is 13 to 17 % slower than NetworKit's; that gap is the next target. Breadth-first search will switch to bottom-up steps when the frontier is large (direction-optimizing search), and PageRank will use single-instruction, multiple-data (SIMD) arithmetic, the two techniques behind most GraphBLAS gains. Graphs from the GAP Benchmark Suite, with tens of millions of vertices, will be added to the comparison with other libraries.

## From QuikGraph

A few QuikGraph features still have no counterpart; [Coming from QuikGraph](COMING_FROM_QUIKGRAPH.md#not-available-yet) lists them. They will be added when there is demand for them.
