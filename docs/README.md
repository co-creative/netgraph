# All Pages

This page lists every page of the documentation, grouped by what you want to do. The same pages are published as a website at https://jhgbrt.github.io/graph/, with a sidebar, search (press `/`), live graph views and a [playground](https://jhgbrt.github.io/graph/playground/) that runs the library in the browser.

## Get started

The [overview](index.md) shows what the library does on one page. [Install](INSTALL.md) adds the packages to a project and the `graph` tool to your machine, and the [quickstart](QUICKSTART.md) builds a graph and runs the common algorithms in a few minutes, with every example a complete program. The [release notes](RELEASE_NOTES.md) say what each version contains.

## Learn graph theory

The [graph theory course](graph-theory/README.md) explains each concept from a concrete business question, models it with Net.Code.Graph and answers the question in C# and on the command line. Every chapter has live graphs to click and links that open its examples in the playground.

1. [Vertices and edges](graph-theory/01-core-concepts.md)
2. [Modeling a graph](graph-theory/02-modeling-graphs-in-net-code-graph.md)
3. [Traversal and reachability](graph-theory/03-traversal-and-reachability.md)
4. [Shortest paths](graph-theory/04-shortest-paths.md)
5. [Practice lab](graph-theory/05-cli-practice-lab.md)
6. [Types of graphs](graph-theory/06-types-of-graphs.md)
7. [Graph representations](graph-theory/07-graph-representations.md)
8. [Walks, paths and cycles](graph-theory/08-walks-paths-and-cycles.md)
9. [Measurements and connectivity](graph-theory/09-graph-measurements-and-connectivity.md)
10. [Weak points and matchings](graph-theory/10-cut-vertices-bridges-and-matchings.md)
11. [Beyond the basics](graph-theory/11-advanced-concepts-and-algorithm-roadmap.md)

## Use the library

[How graphs work](GRAPH_MODEL.md) explains the graph types and the rules they follow, and the [algorithm catalogue](ALGORITHMS.md) lists every algorithm on one page, with its graph kind, weight type and cost. The pages below describe each family: what it needs, what it guarantees and how it behaves at the edges, such as on disconnected graphs, negative weights or ties.

| Page | Covers |
|---|---|
| [Traversal](TRAVERSAL.md) | Breadth-first and depth-first search. |
| [Shortest paths](SHORTEST_PATHS.md) | Dijkstra, A*, Bellman-Ford, shortest paths in acyclic graphs, Floyd-Warshall and Johnson. |
| [Implicit search](IMPLICIT_SEARCH.md) | Searching a graph given as a neighbour function, without building it. |
| [Structure](STRUCTURE_ANALYSIS.md) | Topological order, components, cut vertices, bridges and Eulerian paths. |
| [Minimum spanning trees](MINIMUM_SPANNING_TREES.md) | Kruskal and Prim. |
| [Maximum flow](MAX_FLOW_MIN_CUT.md) | Edmonds-Karp, with the minimum cut. |
| [Matching and coloring](MATCHING_AND_COLORING.md) | Greedy and Hopcroft-Karp matching, greedy coloring. |
| [Measurements](MEASUREMENTS.md) | Degrees, eccentricity, radius, diameter, edge and vertex connectivity. |
| [Ranking](RANKING.md) | PageRank, closeness and betweenness centrality. |
| [GraphML](GRAPHML.md) | Reading and writing GraphML files. |
| [Graphviz DOT](GRAPHVIZ.md) | Writing graphs as Graphviz DOT. |
| [Coming from QuikGraph](COMING_FROM_QUIKGRAPH.md) | The QuikGraph API mapped to this one, and what behaves differently. |

## Use the command line

[The graph tool](GRAPH_CLI.md) lists every command of `graph`: inspecting, converting and validating files, and running algorithms on them. [Visualization](VISUALIZATION.md) describes `graph view` and the interactive page it opens, including links that open a page on a given view and route.

## Reference

[Complexity](COMPLEXITY.md) gives the time and memory cost of every operation, and [Performance](PERFORMANCE.md) measures them against QuikGraph with BenchmarkDotNet. [Graph libraries in other languages](LIBRARY_LANDSCAPE.md) compares the library with libraries for other languages. The [acronym glossary](ACRONYMS.md) expands every abbreviation used on these pages. [What's next](ROADMAP.md) lists what is planned.
