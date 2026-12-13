# What's Next

This page lists what Net.Code.Graph does not do yet and is planned. Nothing here has a date, and the order can change; what ships is listed in the [release notes](RELEASE_NOTES.md). If something you need is missing, open an issue on [GitHub](https://github.com/jhgbrt/graph/issues).

## Graph model

Views will let an algorithm run on part of a graph, or on a changed reading of it, without copying it: the subgraph of the vertices and edges that match a predicate, the graph with every edge reversed, and a directed graph read as undirected. Today each of these needs a new graph.

Long-running algorithms will accept a `CancellationToken`, and the algorithms that are expensive and easy to split will run in parallel above a measured size: all-pairs shortest paths, betweenness and closeness centrality, and PageRank.

## Algorithms

Undirected graphs will get a connected-components method of their own; today only directed graphs have one, as weak and strong components.

These algorithm families are planned:

| Family | What it answers |
|---|---|
| Community detection (Louvain, Leiden) | Which groups of vertices are more connected to each other than to the rest. |
| k shortest paths (Yen) | The best route, the second best, and so on, for alternatives and fallbacks. |
| Bidirectional Dijkstra | One shortest path, found faster by searching from both ends. |
| Graph isomorphism (VF2) | Whether two graphs are the same up to renaming their vertices. |

Hard problems, such as a Hamiltonian cycle or the smallest number of colors, need a contract that general algorithms do not: a time limit and a best answer so far. They will come with that contract or not at all.

All-pairs shortest paths will return the same path type as the single-source algorithms, with the edges of the path, instead of a list of vertices.

## Speed and memory

Shortest paths, traversal, components, topological order and spanning trees run on the id-indexed core described in [Performance](PERFORMANCE.md). Flow, matching, coloring, ranking, measurements, resilience and the structure analysis of undirected graphs still use the earlier implementation; they give the same answers, and will move to the core one family at a time. Building a graph with value-type vertices and edges will also allocate less. A benchmark against rustworkx, igraph and NetworKit, on standard graphs from the SNAP and GAP collections, will put the numbers in a wider context.

## Graph generators

Generators will build standard graphs from a seed, so that tests and benchmarks are repeatable: paths, cycles, complete graphs and grids, and random graphs after the Erdős–Rényi, Barabási–Albert and Watts–Strogatz models.

## Files and tools

The library reads and writes GraphML. Reading and writing DOT and GML is available in the [graph tool](GRAPH_CLI.md) today and will move into the library, so that applications and the tool share one implementation. A bridge to Microsoft Automatic Graph Layout (MSAGL) exists in the source, and will be published as a package once it can hand a graph to MSAGL and read the layout back.

## The graph view

The [interactive graph view](VISUALIZATION.md) draws with the browser's 2D canvas, which stays smooth up to a few thousand edges. For larger graphs, a renderer that uses the graphics card is planned, together with a live mode in which `graph view` keeps running and answers route questions with the library, instead of the page computing them.
