# Glossary

This page explains the terms of graph theory used on this site, each with a link to the page that teaches it, and then the abbreviations.

## Terms

| Term | Meaning |
|---|---|
| [A* (A-star)](graph-theory/shortest-paths.md) | A shortest-path algorithm that uses an estimate of the remaining cost to search towards the goal. |
| [Adjacent](graph-theory/vertices-and-edges.md) | Two vertices joined by an edge. |
| [Assignment problem](ASSIGNMENT.md) | Pairing the rows of a cost matrix with its columns, each used at most once, at the lowest total cost. |
| [Betweenness centrality](RANKING.md) | How many shortest paths between other vertices pass through a vertex. |
| [Bidirectional search](SHORTEST_PATHS.md#searching-from-both-ends) | A shortest-path search that grows from the source and from the target at once and stops when the two meet. |
| [Bipartite graph](graph-theory/types-of-graphs.md) | A graph whose vertices split into two sides, with every edge running between the sides. |
| [Bisection](TOURS_AND_PARTITIONS.md#kernighanlin-bisection) | A split of the vertices into two halves of equal size; its cut is the edges between them. |
| [Breadth-first search (BFS)](graph-theory/traversal-and-reachability.md) | A traversal that visits vertices in order of their distance in edges from the start. |
| [Bridge](graph-theory/weak-points-and-matchings.md) | An edge whose removal disconnects the graph. |
| [Center](graph-theory/measurements-and-connectivity.md) | A vertex whose eccentricity equals the radius: the best place for a hub. |
| [Clique](CLIQUES.md) | A set of vertices that are all joined to each other; maximal when no vertex can join, maximum when no clique is larger. |
| [Closeness centrality](RANKING.md) | How near a vertex is to all others, from the inverse of its average distance. |
| [Coloring](graph-theory/types-of-graphs.md) | A color for every vertex so that no edge joins two vertices of the same color. |
| [Complete graph (Kₙ)](graph-theory/types-of-graphs.md) | A graph with an edge between every pair of its `n` vertices. |
| [Condensation](STRUCTURE_ANALYSIS.md#condensation) | The acyclic graph that has one vertex for every strongly connected component of a directed graph. |
| [Connected component](graph-theory/measurements-and-connectivity.md) | A largest group of vertices in which every vertex can reach every other. |
| [Cut vertex (articulation point)](graph-theory/weak-points-and-matchings.md) | A vertex whose removal disconnects the graph. |
| [Cycle](graph-theory/walks-paths-and-cycles.md) | A walk that ends where it started without repeating an edge or another vertex. |
| [Degree](graph-theory/vertices-and-edges.md) | The number of edges that touch a vertex; in-degree and out-degree count incoming and outgoing edges. |
| [Depth-first search (DFS)](graph-theory/traversal-and-reachability.md) | A traversal that follows one branch as deep as it goes before trying the next. |
| [Diameter](graph-theory/measurements-and-connectivity.md) | The largest eccentricity: the longest shortest path in the graph. |
| [Directed acyclic graph (DAG)](graph-theory/types-of-graphs.md) | A directed graph without directed cycles; exactly the graphs with a topological order. |
| [Directed graph](graph-theory/vertices-and-edges.md) | A graph whose edges point from a source to a target. |
| [Disjoint-set (union-find)](STRUCTURE_ANALYSIS.md#components-that-grow) | A structure that keeps a partition of vertices into groups and joins two groups in nearly constant time. |
| [Eccentricity](graph-theory/measurements-and-connectivity.md) | The distance from a vertex to the vertex farthest from it. |
| [Edge](graph-theory/vertices-and-edges.md) | A connection between two vertices, standing for one relation between them. |
| [Edge connectivity](graph-theory/measurements-and-connectivity.md) | The smallest number of edges whose removal disconnects the graph. |
| [Eulerian path and circuit](STRUCTURE_ANALYSIS.md) | A walk that uses every edge exactly once; a circuit ends where it started. |
| [Hamiltonian cycle](EXACT_ANSWERS.md#hamiltonian-cycles) | A cycle that passes through every vertex exactly once. |
| [Heuristic](graph-theory/shortest-paths.md) | An estimate of the remaining cost to the goal, used by A*. |
| [Induced subgraph](ISOMORPHISM.md) | A set of vertices of a graph together with every edge of the graph between them. |
| [Isomorphic graphs](ISOMORPHISM.md) | Two graphs that become the same when the vertices of one are renamed; the renaming is an isomorphism. |
| [k shortest paths](SHORTEST_PATHS.md#alternative-routes-k-shortest-paths) | The cheapest path between two vertices, the second cheapest, and so on; Yen's algorithm finds the loopless ones. |
| [Lowest common ancestor (LCA)](STRUCTURE_ANALYSIS.md#lowest-common-ancestors) | The deepest vertex of a rooted tree that has two given vertices below it. |
| [Matching](graph-theory/weak-points-and-matchings.md) | A set of edges in which no vertex appears twice. A maximum matching has the most edges possible. |
| [Maximum flow and minimum cut](graph-theory/beyond-the-basics.md) | The most that can flow from a source to a sink, and the cheapest set of edges that separates them; the two are equal. |
| [Minimum spanning tree (MST)](graph-theory/beyond-the-basics.md) | The edges that connect every vertex of an undirected graph at the lowest total weight. |
| [Negative cycle](graph-theory/shortest-paths.md) | A cycle whose edge weights add up to less than zero; no shortest path through it exists. |
| [PageRank](graph-theory/beyond-the-basics.md) | A score for every vertex, high when important vertices point to it. |
| [Path](graph-theory/walks-paths-and-cycles.md) | A walk that never repeats a vertex. |
| [Random walk](TRAVERSAL.md#random-walks) | A walk that follows a randomly chosen edge at every step. |
| [Radius](graph-theory/measurements-and-connectivity.md) | The smallest eccentricity in the graph. |
| [Reachable](graph-theory/traversal-and-reachability.md) | A vertex is reachable from another when a path leads from the one to the other. |
| [Strongly connected component](graph-theory/walks-paths-and-cycles.md) | A largest group of vertices in a directed graph in which every vertex reaches every other along the arrows. |
| [Topological order](graph-theory/walks-paths-and-cycles.md) | An order of the vertices of a directed graph in which every edge points forward. |
| [Trail](graph-theory/walks-paths-and-cycles.md) | A walk that never repeats an edge. |
| [Transitive closure](STRUCTURE_ANALYSIS.md#transitive-closure-and-reduction) | The graph with an edge from every vertex to every vertex it reaches. |
| [Transitive reduction](STRUCTURE_ANALYSIS.md#transitive-closure-and-reduction) | The fewest edges of a directed acyclic graph that keep every vertex reaching the same vertices. |
| [Traveling salesman problem (TSP)](TOURS_AND_PARTITIONS.md#traveling-salesman-tours) | Finding the shortest closed tour that visits every vertex. |
| [Tree](graph-theory/types-of-graphs.md) | A connected undirected graph without cycles. |
| [Undirected graph](graph-theory/vertices-and-edges.md) | A graph whose edges have no direction. |
| [Vertex (node)](graph-theory/vertices-and-edges.md) | One thing in a graph: a service, a person, a city, a task. |
| [Vertex connectivity](graph-theory/measurements-and-connectivity.md) | The smallest number of vertices whose removal disconnects the graph. |
| [Vertex cover](CLIQUES.md#vertex-covers) | A set of vertices that touches every edge. |
| [Walk](graph-theory/walks-paths-and-cycles.md) | A sequence of vertices in which each is joined to the next by an edge. |
| [Weakly connected component](graph-theory/measurements-and-connectivity.md) | A largest group of vertices that are connected when edge directions are ignored. |
| [Weight](graph-theory/modeling-a-graph.md) | A number on an edge, such as a cost, a distance or a capacity. |

## Abbreviations

| Abbreviation | Meaning |
|---|---|
| API | Application programming interface. |
| CI | Continuous integration: building and testing every change automatically. |
| CLI | Command-line interface. |
| CSR | Compressed sparse row, the compact adjacency layout the algorithms run on. |
| CSV | Comma-separated values, a text format for tables. |
| DOT | The graph description language of Graphviz. |
| GML | Graph Modelling Language, a text format for graphs. |
| GraphML | An XML format for graphs. |
| JGF | JSON Graph Format, a JSON format for graphs; see [Reading and writing files](FILES.md#json-graph-format). |
| JSON | JavaScript Object Notation. |
| LCA | Lowest common ancestor. |
| LLM | Large language model, the kind of model behind coding agents. |
| MCP | Model Context Protocol, the protocol coding agents use to call local tools. |
| MDS | Multidimensional scaling: placing points so that their distances follow given distances. |
| MSAGL | Microsoft Automatic Graph Layout, a graph layout library; see [Layout with MSAGL](MSAGL.md). |
| RFC | Request for Comments, a numbered Internet standard; RFC 4180 describes CSV files. |
| SSSP | Single-source shortest paths: the shortest paths from one vertex to all others. |
| SVG | Scalable Vector Graphics, an XML format for drawings. |
| TSP | Traveling salesman problem: the shortest closed tour through every vertex. |
| TSV | Tab-separated values, a text format for tables. |
| VF2 | The second version of the Vento-Foggia graph matching algorithm, by Cordella, Foggia, Sansone and Vento, used for isomorphism and subgraph search. |
| XML | Extensible Markup Language. |
