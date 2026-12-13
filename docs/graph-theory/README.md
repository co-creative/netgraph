# Graph Theory

Which supplier failure stops the most production lines? What is the cheapest delivery route this afternoon? Which build order never waits on a step that has not run? Questions like these share one structure, things and the connections between them, and graph theory is the mathematics of that structure. This course teaches it one question at a time.

## How the course works

Every chapter opens with a business question and works through it in four steps. It explains the idea behind the question in plain language, shows a live graph that you can click to watch the algorithm work, models the question with Net.Code.Graph, and answers it in C# and with the `graph` command-line tool. Each chapter ends with an exercise in the [playground](https://jhgbrt.github.io/graph/playground/): one change to the graph, and a question about what the change does to the answer.

Every code example is a complete program, and the documentation's build compiles and runs each one and checks that it prints what its comments say. Copy any of them into a file, add the `Net.Code.Graph` package, and run it. You need no install at all to follow along: the live graphs and the playground run in the browser.

## Chapters

The first chapters build the vocabulary: what a graph is, how to model one and which kinds there are. The middle chapters answer the questions most graph work comes down to, such as what can be reached and what is cheapest. The later ones look at structure and the algorithm families built on it, and the practice lab puts everything together.

1. [Vertices and edges](vertices-and-edges.md): what a graph is, and which services a web shop needs.
2. [Modeling a graph](modeling-a-graph.md): choosing vertex and edge types, and what makes two vertices the same.
3. [Types of graphs](types-of-graphs.md): directed, weighted, complete, bipartite and acyclic graphs, and which algorithms rely on which.
4. [Representations](representations.md): adjacency lists and matrices, and keeping a large graph within its memory budget.
5. [Traversal and reachability](traversal-and-reachability.md): breadth-first and depth-first search, and the blast radius of an outage.
6. [Shortest paths](shortest-paths.md): Dijkstra, A* and Bellman-Ford, and the cheapest delivery route.
7. [Walks, paths and cycles](walks-paths-and-cycles.md): why a pipeline gets stuck, and how to find the loop.
8. [Measurements and connectivity](measurements-and-connectivity.md): degree, eccentricity, centers and components, and where to place a hub.
9. [Weak points and matchings](weak-points-and-matchings.md): single points of failure, and pairing suppliers with customers.
10. [Beyond the basics](beyond-the-basics.md): spanning trees, flow, ranking, distance tables and what comes next.
11. [Practice lab](practice-lab.md): a short loop of looking, changing and asking again, in the playground and on the command line.

## Notation

A few symbols appear throughout. A graph is written `G = (V, E)`: `V` is its set of vertices and `E` its set of edges. `|V|` is the number of vertices and `|E|` the number of edges; a graph with 18 cities and 26 train connections has `|V| = 18` and `|E| = 26`. An edge from `A` to `B` is written `A -> B` when it has a direction and `A -- B` when it has none, as in the DOT files of the course.

The cost of an algorithm is given in big-O notation, which says how its running time grows with the size of the graph, ignoring constant factors. `O(|V| + |E|)` means that the time grows in proportion to the number of vertices plus the number of edges: double the graph, double the time. `O(|V|²)` grows with the square: double the graph, four times the time. The reference pages shorten `O(|V| + |E|)` to `O(V + E)`.

The [glossary](../ACRONYMS.md) explains every term and abbreviation of the course, such as BFS, DFS and DAG, and links to the chapter that teaches it.

## Sample graphs

The chapters share a small set of graphs, so that you can compare the answers of different algorithms on a graph you already know. Each is a DOT file to download for the `graph` tool, and each opens in the playground.

| Graph | What it models | Open |
|---|---|---|
| [city-routes.dot](dot/city-routes.dot) | Train times between 18 European cities. | [Playground](https://jhgbrt.github.io/graph/playground/?sample=city-routes) |
| [social-network.dot](dot/social-network.dot) | Friendships between six people. | [Playground](https://jhgbrt.github.io/graph/playground/?sample=social-network) |
| [dependency-dag.dot](dot/dependency-dag.dot) | Dependencies between five services. | [Playground](https://jhgbrt.github.io/graph/playground/?sample=dependency-dag) |
| [route-map.dot](dot/route-map.dot) | Weighted routes with an A* estimate on every vertex. | [Playground](https://jhgbrt.github.io/graph/playground/?sample=route-map) |
| [walks-and-cycles.dot](dot/walks-and-cycles.dot) | A pipeline with a loop in it. | [Playground](https://jhgbrt.github.io/graph/playground/?sample=walks-and-cycles) |
| [types-complete-k4.dot](dot/types-complete-k4.dot) | The complete graph on four vertices. | [Playground](https://jhgbrt.github.io/graph/playground/?sample=types-complete-k4) |
| [types-bipartite.dot](dot/types-bipartite.dot) | A two-sided graph. | [Playground](https://jhgbrt.github.io/graph/playground/?sample=types-bipartite) |
| [cut-vertex-bridge.dot](dot/cut-vertex-bridge.dot) | A network held together by single links. | [Playground](https://jhgbrt.github.io/graph/playground/?sample=cut-vertex-bridge) |
| [matching-bipartite.dot](dot/matching-bipartite.dot) | Suppliers and the customers each can serve. | [Playground](https://jhgbrt.github.io/graph/playground/?sample=matching-bipartite) |


## Sources

The order of topics follows the [GeeksforGeeks graph theory tutorial](https://www.geeksforgeeks.org/dsa/graph-theory-tutorial/) and its pages on [representations](https://www.geeksforgeeks.org/graph-and-its-representations/), [walks, trails, paths and cycles](https://www.geeksforgeeks.org/walks-trails-paths-cycles-and-circuits-in-graph/), [measurements](https://www.geeksforgeeks.org/graph-measurements-length-distance-diameter-eccentricity-radius-center/), [cut vertices](https://www.geeksforgeeks.org/dsa/articulation-points-or-cut-vertices-in-a-graph/) and [bridges](https://www.geeksforgeeks.org/bridge-in-a-graph/). Concepts are cross-checked against the [Tutorialspoint graph theory index](https://www.tutorialspoint.com/graph_theory/index.htm), including its pages on [traversability](https://www.tutorialspoint.com/graph_theory/graph_theory_traversability.htm), [matchings](https://www.tutorialspoint.com/graph_theory/graph_theory_matchings.htm), [coloring](https://www.tutorialspoint.com/graph_theory/graph_theory_graph_coloring.htm), [PageRank](https://www.tutorialspoint.com/graph_theory/graph_theory_page_rank_centrality.htm) and [connectivity](https://www.tutorialspoint.com/graph_theory/graph_theory_connectivity.htm).
