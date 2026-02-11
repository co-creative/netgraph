# Graph Theory Introduction

This subfolder is a practical introduction to graph theory using the `Net.Code.Graph` library and the `graph` CLI.

If you encounter unfamiliar shorthand (for example `BFS`, `DFS`, or `DAG`), use the repository-wide [Acronym Glossary](../ACRONYMS.md).

Use this guide when you want to learn concepts and immediately apply them in code and command-line workflows. The material is organized so each concept starts with a concrete business question, then explains the theory, then maps it to `Net.Code.Graph`, and finally solves the question with runnable code and command examples. Early chapters focus on core graph vocabulary and everyday algorithms. Later chapters expand into structural and advanced topics such as articulation points, matchings, graph measurements, and an implementation roadmap for additional algorithm families.

Work through each chapter with the same rhythm: read the question, run the provided code sample, run the CLI command against the DOT sample, then modify one edge or vertex and observe what changed. That loop makes each concept concrete and helps you build intuition that transfers to real production graphs.

## Learning Path

Follow this order for progressive learning: [Core Concepts](01-core-concepts.md), [Modeling Graphs in .NET](02-modeling-graphs-in-net-code-graph.md), [Traversal and Reachability](03-traversal-and-reachability.md), [Shortest Paths](04-shortest-paths.md), [CLI Practice Lab](05-cli-practice-lab.md), [Types of Graphs](06-types-of-graphs.md), [Graph Representations](07-graph-representations.md), [Walks, Paths, and Cycles](08-walks-paths-and-cycles.md), [Graph Measurements and Connectivity](09-graph-measurements-and-connectivity.md), [Cut Vertices, Bridges, and Matching](10-cut-vertices-bridges-and-matchings.md), and [Advanced Concepts and Algorithm Roadmap](11-advanced-concepts-and-algorithm-roadmap.md).

## Included DOT Examples

This folder includes reusable DOT playgrounds for core graph concepts: [`dot/social-network.dot`](dot/social-network.dot) for undirected social links, [`dot/dependency-dag.dot`](dot/dependency-dag.dot) for DAG dependency flow, [`dot/route-map.dot`](dot/route-map.dot) for weighted shortest-path experiments, [`dot/types-complete-k4.dot`](dot/types-complete-k4.dot) and [`dot/types-bipartite.dot`](dot/types-bipartite.dot) for graph-type exploration, [`dot/walks-and-cycles.dot`](dot/walks-and-cycles.dot) for cycle/path reasoning, and [`dot/cut-vertex-bridge.dot`](dot/cut-vertex-bridge.dot) with [`dot/matching-bipartite.dot`](dot/matching-bipartite.dot) for structure/matching exercises.

Later chapters also use these same files for advanced analysis so you can compare algorithm outputs on familiar graphs instead of constantly switching datasets.

## Prerequisites

Install the .NET SDK (the repository targets `net10.0`), then build and test from the repo root:

```bash
dotnet build
dotnet test
```

You can run the CLI directly from source:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- --help
```

## First 2 Commands to Try

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/social-network.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --json
```

## Topic Sources

This expanded tutorial is aligned with the GeeksforGeeks graph-theory tutorial sequence and related concept pages:

Key references are [Graph Theory Tutorial](https://www.geeksforgeeks.org/dsa/graph-theory-tutorial/), [Graph and its representations](https://www.geeksforgeeks.org/graph-and-its-representations/), [Walks, Trails, Paths, Cycles and Circuits](https://www.geeksforgeeks.org/walks-trails-paths-cycles-and-circuits-in-graph/), [Graph Measurements](https://www.geeksforgeeks.org/graph-measurements-length-distance-diameter-eccentricity-radius-center/), [Cut Vertices / Articulation Points](https://www.geeksforgeeks.org/dsa/articulation-points-or-cut-vertices-in-a-graph/), [Bridges in a graph](https://www.geeksforgeeks.org/bridge-in-a-graph/), and [Independent sets, vertex cover, and matching](https://www.geeksforgeeks.org/dsa/properties-of-a-graph-and-its-applications/).

Additional conceptual coverage and algorithm taxonomy are cross-checked with Tutorialspoint's graph-theory index and linked pages:

Supplementary Tutorialspoint references include the [Graph Theory Index](https://www.tutorialspoint.com/graph_theory/index.htm), [Graph Traversability](https://www.tutorialspoint.com/graph_theory/graph_theory_traversability.htm), [Graph Matchings](https://www.tutorialspoint.com/graph_theory/graph_theory_matchings.htm), [Floyd-Warshall Algorithm](https://www.tutorialspoint.com/graph_theory/graph_theory_floydwarshall_algorithm.htm), [Johnson's Algorithm](https://www.tutorialspoint.com/graph_theory/graph_theory_johnsons_algorithm.htm), [Prim's Algorithm](https://www.tutorialspoint.com/graph_theory/graph_theory_prims_algorithm.htm), [Hopcroft-Karp Algorithm](https://www.tutorialspoint.com/graph_theory/graph_theory_hopcroftkarp_algorithm.htm), [Graph Coloring](https://www.tutorialspoint.com/graph_theory/graph_theory_graph_coloring.htm), [Graph Isomorphism](https://www.tutorialspoint.com/graph_theory/graph_theory_isomorphism.htm), [PageRank Centrality](https://www.tutorialspoint.com/graph_theory/graph_theory_page_rank_centrality.htm), and [Graph Connectivity](https://www.tutorialspoint.com/graph_theory/graph_theory_connectivity.htm).

Continue with [Core Concepts](01-core-concepts.md).
