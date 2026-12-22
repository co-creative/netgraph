# All pages

This page lists every page of the documentation, grouped by what you want to do. The same pages are published as a website at https://co-creative.github.io/netgraph/, with a sidebar, search (press `/`), live graph views and a [playground](https://co-creative.github.io/netgraph/playground/) that runs the library in the browser.

## Get started

The [overview](index.md) shows what the library does on one page. [Install](INSTALL.md) adds the packages to a project and the `graph` tool to your machine, and the [quickstart](QUICKSTART.md) builds a graph and runs the common algorithms, with every example a complete program. [For agents](FOR_AGENTS.md) lists the call for each task and the rules a coding agent follows. The [release notes](RELEASE_NOTES.md) say what each version contains.

## Learn graph theory

The [graph theory course](graph-theory/README.md) explains each concept on a small graph and works through an example in C# and on the command line. Every chapter has live graphs to click and links that open its examples in the playground. [Typical graph problems](PROBLEMS.md) starts from the other end: find your problem, and it points to the chapter, the library page and the playground question that answer it.

1. [Vertices and edges](graph-theory/vertices-and-edges.md)
2. [Modeling a graph](graph-theory/modeling-a-graph.md)
3. [Types of graphs](graph-theory/types-of-graphs.md)
4. [Representations](graph-theory/representations.md)
5. [Traversal and reachability](graph-theory/traversal-and-reachability.md)
6. [Shortest paths](graph-theory/shortest-paths.md)
7. [Walks, paths and cycles](graph-theory/walks-paths-and-cycles.md)
8. [Measurements and connectivity](graph-theory/measurements-and-connectivity.md)
9. [Weak points and matchings](graph-theory/weak-points-and-matchings.md)
10. [Beyond the basics](graph-theory/beyond-the-basics.md)
11. [Practice lab](graph-theory/practice-lab.md)

## Use the library

[How graphs work](GRAPH_MODEL.md) explains the graph types and the rules they follow, and the [algorithm catalog](ALGORITHMS.md) lists every algorithm on one page, with its graph kind, weight type and cost. The pages below describe each family: what it needs, what it guarantees and how it behaves at the edges, such as on disconnected graphs, negative weights or ties.

| Page | Covers |
|---|---|
| [Generators](GENERATORS.md) | Paths, cycles, grids, trees and other standard graphs, and seeded random graphs. |
| [Traversal](TRAVERSAL.md) | Breadth-first and depth-first search, and random walks. |
| [Shortest paths](SHORTEST_PATHS.md) | Dijkstra, bidirectional Dijkstra, A*, Bellman-Ford, shortest paths in acyclic graphs, Floyd-Warshall, Johnson, and the k shortest paths (Yen). |
| [Implicit search](IMPLICIT_SEARCH.md) | Searching a graph given as a neighbor function, without building it. |
| [Structure](STRUCTURE_ANALYSIS.md) | Topological order, components, condensation, transitive closure and reduction, incremental components, lowest common ancestors, cut vertices, bridges, Eulerian paths and the bipartite test. |
| [Minimum spanning trees](MINIMUM_SPANNING_TREES.md) | Kruskal and Prim. |
| [Maximum flow and minimum cut](MAX_FLOW_MIN_CUT.md) | Edmonds-Karp, with the minimum cut. |
| [Matching and coloring](MATCHING_AND_COLORING.md) | Greedy and Hopcroft-Karp matching, greedy coloring. |
| [Cliques and vertex covers](CLIQUES.md) | Maximal and maximum cliques (Bron–Kerbosch), and a vertex cover at most twice the smallest. |
| [Exact answers](EXACT_ANSWERS.md) | The fewest colors, Hamiltonian cycles and shortest tours, with a time limit. |
| [Tours and partitions](TOURS_AND_PARTITIONS.md) | Traveling salesman tours (nearest neighbor and 2-opt) and Kernighan–Lin bisection. |
| [Assignment](ASSIGNMENT.md) | The Hungarian algorithm: pairing rows with columns of a cost matrix at the lowest total cost. |
| [Isomorphism](ISOMORPHISM.md) | Whether two graphs are the same up to renaming, and where a pattern occurs in a graph (VF2). |
| [Measurements](MEASUREMENTS.md) | Degrees, eccentricity, radius, diameter, edge and vertex connectivity. |
| [Ranking](RANKING.md) | PageRank, closeness and betweenness centrality. |
| [Checking results](CHECKING_RESULTS.md) | Certificates: checking an answer against the graph with `Verify`, and what each check proves. |
| [Reading and writing files](FILES.md) | Reading, writing and converting GraphML, DOT, GML, JSON Graph Format and edge lists. |
| [Communities](COMMUNITIES.md) | Leiden, Louvain and label propagation, and the modularity of a partition. |
| [GraphML](GRAPHML.md) | Reading and writing GraphML files. |
| [Graphviz DOT](GRAPHVIZ.md) | Writing graphs as Graphviz DOT. |
| [Coming from QuikGraph](COMING_FROM_QUIKGRAPH.md) | The QuikGraph API mapped to this one, and what behaves differently. |

## Use the command line

[The graph tool](GRAPH_CLI.md) lists every command of `graph`: inspecting, converting and validating files, running algorithms on them, and generating standard and random graphs. [Interactive graph view](VISUALIZATION.md) describes `graph view` and the interactive page it opens, including links that open a page on a given view and route. For applications that draw graphs themselves, the `Net.Code.Graph.Msagl` package computes layouts with Microsoft Automatic Graph Layout (MSAGL), as vertex positions and edge routes, and writes them as Scalable Vector Graphics (SVG); see [Layout with MSAGL](MSAGL.md). [Coding agents](AI_AGENTS.md) shows how a coding agent calls the tool, reads its JavaScript Object Notation (JSON) output and finds the documentation as plain text, and offers a skill file that teaches an agent the loop.

## Reference

[Complexity](COMPLEXITY.md) gives the time and memory cost of every operation, and [Performance](PERFORMANCE.md) measures them against QuikGraph with BenchmarkDotNet. [Other graph libraries](LIBRARY_LANDSCAPE.md) compares the library with libraries for other languages. The [glossary](ACRONYMS.md) explains every term and abbreviation used on these pages. [What's next](ROADMAP.md) lists what is planned.
