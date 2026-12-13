# Graph Theory

Which supplier failure stops the most production lines? What is the cheapest delivery route this afternoon? Which build order never waits on a step that has not run? Questions like these share one structure, things and the connections between them, and graph theory is the mathematics of that structure. This course teaches it one question at a time.

## How the course works

Every chapter opens with a business question and follows the same four steps. It explains the idea behind the question in plain language, shows a live graph that you can click to watch the algorithm work, models the question with Net.Code.Graph, and answers it in C# and with the `graph` command-line tool. Each chapter ends with an exercise in the [playground](https://jhgbrt.github.io/graph/playground/): one change to the graph, and a question about what the change does to the answer.

Every code example is a complete program, and the documentation's build compiles and runs each one and checks that it prints what its comments say. Copy any of them into a file, add the `Net.Code.Graph` package, and run it. You need no install at all to follow along: the live graphs and the playground run in the browser.

## Chapters

The first five chapters cover what everyone working with graphs uses daily, and the practice lab puts them together. The rest go deeper into structure and the algorithm families built on it.

1. [Vertices and edges](01-core-concepts.md): what a graph is, and how many people a rumour can reach.
2. [Modeling a graph](02-modeling-graphs-in-net-code-graph.md): choosing vertex and edge types, and what makes two vertices the same.
3. [Traversal and reachability](03-traversal-and-reachability.md): breadth-first and depth-first search, and the blast radius of an outage.
4. [Shortest paths](04-shortest-paths.md): Dijkstra, A* and Bellman-Ford, and the cheapest delivery route.
5. [Practice lab](05-cli-practice-lab.md): a short loop of looking, changing and asking again, in the playground and in a build pipeline.
6. [Types of graphs](06-types-of-graphs.md): directed, weighted, complete, bipartite and acyclic graphs, and which algorithms rely on which.
7. [Graph representations](07-graph-representations.md): adjacency lists and matrices, and keeping a large graph within its memory budget.
8. [Walks, paths and cycles](08-walks-paths-and-cycles.md): why a pipeline gets stuck, and how to find the loop.
9. [Measurements and connectivity](09-graph-measurements-and-connectivity.md): degree, eccentricity, centers and components, and where to place a hub.
10. [Weak points and matchings](10-cut-vertices-bridges-and-matchings.md): single points of failure, and pairing suppliers with customers.
11. [Beyond the basics](11-advanced-concepts-and-algorithm-roadmap.md): spanning trees, flow, ranking, distance tables and what comes next.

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

The [acronym glossary](../ACRONYMS.md) expands shorthand such as BFS, DFS and DAG.

## Sources

The order of topics follows the [GeeksforGeeks graph theory tutorial](https://www.geeksforgeeks.org/dsa/graph-theory-tutorial/) and its pages on [representations](https://www.geeksforgeeks.org/graph-and-its-representations/), [walks, trails, paths and cycles](https://www.geeksforgeeks.org/walks-trails-paths-cycles-and-circuits-in-graph/), [measurements](https://www.geeksforgeeks.org/graph-measurements-length-distance-diameter-eccentricity-radius-center/), [cut vertices](https://www.geeksforgeeks.org/dsa/articulation-points-or-cut-vertices-in-a-graph/) and [bridges](https://www.geeksforgeeks.org/bridge-in-a-graph/). Concepts are cross-checked against the [Tutorialspoint graph theory index](https://www.tutorialspoint.com/graph_theory/index.htm), including its pages on [traversability](https://www.tutorialspoint.com/graph_theory/graph_theory_traversability.htm), [matchings](https://www.tutorialspoint.com/graph_theory/graph_theory_matchings.htm), [coloring](https://www.tutorialspoint.com/graph_theory/graph_theory_graph_coloring.htm), [PageRank](https://www.tutorialspoint.com/graph_theory/graph_theory_page_rank_centrality.htm) and [connectivity](https://www.tutorialspoint.com/graph_theory/graph_theory_connectivity.htm).
