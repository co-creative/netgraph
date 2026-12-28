# All pages

The Net.Code.Graph documentation, published at [co-creative.github.io/netgraph](https://co-creative.github.io/netgraph/). The Markdown files in this folder are the source of the site; `site.json` sets the order of the navigation. The unit tests compile and run every C# example.

## Get started

- [Overview](index.md): what the library does, on one page.
- [Install](INSTALL.md): the packages for a project, and the `graph` tool for your machine.
- [Quickstart](QUICKSTART.md): build a graph and run the common algorithms, with every example a complete program.
- [For agents](FOR_AGENTS.md): the call for each task and the rules, for coding agents.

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

## Guide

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
| [Layout with MSAGL](MSAGL.md) | Vertex positions and edge routes computed by Microsoft Automatic Graph Layout, and drawings as Scalable Vector Graphics (SVG). |

## Tools

- [The graph command](CLI.md): inspecting, converting and validating files, running algorithms on them, and generating standard and random graphs.
- [Interactive graph view](VISUALIZATION.md): `graph view` and the page it opens, including links that open a page on a given view and route.
- [The graph MCP server](MCP.md): the same commands as tools for agent hosts, and what the server may read and write.
- [The agent skill](AGENT_SKILL.md): how to install the skill that teaches a coding agent this library.
- [Using the graph command from an agent](AI_AGENTS.md): when to call the tool, its JSON output, checking an answer, and a skill file.
- [The playground](PLAYGROUND.md): change a graph, ask a question and get the answer, the C# and the command.

## Reference

- [Coming from QuikGraph](COMING_FROM_QUIKGRAPH.md): the QuikGraph API mapped to this one, and what behaves differently.
- [Complexity](COMPLEXITY.md): the time and memory cost of every operation.
- [Performance](PERFORMANCE.md): measurements against QuikGraph with BenchmarkDotNet.
- [Other graph libraries](LIBRARY_LANDSCAPE.md): a comparison with libraries for other languages.
- [Glossary](ACRONYMS.md): every term and abbreviation used on these pages.
- [What's next](ROADMAP.md): what is planned.
- [Release notes](RELEASE_NOTES.md): what changed in each version.
