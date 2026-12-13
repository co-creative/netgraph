# What's next

This page lists planned work. It has no dates, and the order can change; the [release notes](RELEASE_NOTES.md) list what has shipped. If something you need is missing, open an issue on [GitHub](https://github.com/jhgbrt/graph/issues).

## Graph model

All-pairs shortest paths will accept a `CancellationToken`, as maximum flow, Hopcroft-Karp matching, connectivity, distance measurements, centrality and PageRank already do, and will run in parallel above a measured size, as the distance measurements, centrality and PageRank already do.

## Algorithms

These algorithm families are planned:

| Family | What it answers |
|---|---|
| Community detection (Louvain, Leiden) | Which groups of vertices are more connected to each other than to the rest. |
| k shortest paths (Yen) | The best route, the second best, and so on, for alternatives and fallbacks. |
| Bidirectional Dijkstra | One shortest path, found faster by searching from both ends. |
| Graph isomorphism (VF2) | Whether two graphs are the same up to renaming their vertices. |

Hard problems, such as a Hamiltonian cycle or the smallest number of colors, need a contract that general algorithms do not: a time limit and a best answer so far. They will be added only with that contract.

## Speed and memory

Every algorithm family runs on the id-indexed core described in [Performance](PERFORMANCE.md). Building a graph with value-type vertices and edges will also allocate less. A benchmark against rustworkx, igraph and NetworKit, on standard graphs from the SNAP and GAP collections, will put the numbers in a wider context.

## Graph generators

Generators will build standard graphs from a seed, so that tests and benchmarks are repeatable: paths, cycles, complete graphs and grids, and random graphs after the Erdős–Rényi, Barabási–Albert and Watts–Strogatz models.

## Files and tools

A bridge to Microsoft Automatic Graph Layout (MSAGL) exists in the source, and will be published as a package once it can hand a graph to MSAGL and read the layout back.

## The graph view

The [interactive graph view](VISUALIZATION.md) draws with the browser's 2D canvas, which stays smooth up to a few thousand edges. For larger graphs, a renderer that uses the graphics card is planned, together with a live mode in which `graph view` keeps running and answers route questions with the library, instead of the page computing them.
