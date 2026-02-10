# Graph Theory Introduction

This subfolder is a practical introduction to graph theory using the `Net.Code.Graph` library and the `graph` CLI.

Use this guide when you want to learn concepts and immediately apply them in code and command-line workflows.

## Learning Path

1. [Core Concepts](01-core-concepts.md)
2. [Modeling Graphs in .NET](02-modeling-graphs-in-net-code-graph.md)
3. [Traversal and Reachability](03-traversal-and-reachability.md)
4. [Shortest Paths](04-shortest-paths.md)
5. [CLI Practice Lab](05-cli-practice-lab.md)
6. [Types of Graphs](06-types-of-graphs.md)
7. [Graph Representations](07-graph-representations.md)
8. [Walks, Paths, and Cycles](08-walks-paths-and-cycles.md)
9. [Graph Measurements and Connectivity](09-graph-measurements-and-connectivity.md)
10. [Cut Vertices, Bridges, and Matching](10-cut-vertices-bridges-and-matchings.md)

## Included DOT Examples

1. [`dot/social-network.dot`](dot/social-network.dot) (undirected)
2. [`dot/dependency-dag.dot`](dot/dependency-dag.dot) (directed acyclic graph)
3. [`dot/route-map.dot`](dot/route-map.dot) (directed weighted graph with A* heuristics)
4. [`dot/types-complete-k4.dot`](dot/types-complete-k4.dot) (complete graph)
5. [`dot/types-bipartite.dot`](dot/types-bipartite.dot) (bipartite graph)
6. [`dot/walks-and-cycles.dot`](dot/walks-and-cycles.dot) (walk/path/cycle playground)
7. [`dot/cut-vertex-bridge.dot`](dot/cut-vertex-bridge.dot) (articulation/bridge playground)
8. [`dot/matching-bipartite.dot`](dot/matching-bipartite.dot) (matching playground)

## Prerequisites

1. .NET SDK installed (`net10.0` target in this repository).
2. Build and test from repo root:

```bash
dotnet build
dotnet test
```

3. CLI available (from source):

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

1. [Graph Theory Tutorial](https://www.geeksforgeeks.org/dsa/graph-theory-tutorial/)
2. [Graph and its representations](https://www.geeksforgeeks.org/graph-and-its-representations/)
3. [Walks, Trails, Paths, Cycles and Circuits](https://www.geeksforgeeks.org/walks-trails-paths-cycles-and-circuits-in-graph/)
4. [Graph Measurements](https://www.geeksforgeeks.org/graph-measurements-length-distance-diameter-eccentricity-radius-center/)
5. [Cut Vertices / Articulation Points](https://www.geeksforgeeks.org/dsa/articulation-points-or-cut-vertices-in-a-graph/)
6. [Bridges in a graph](https://www.geeksforgeeks.org/bridge-in-a-graph/)
7. [Independent sets, vertex cover, and matching](https://www.geeksforgeeks.org/dsa/properties-of-a-graph-and-its-applications/)

Continue with [Core Concepts](01-core-concepts.md).
