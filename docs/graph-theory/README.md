# Graph Theory Introduction

This subfolder is a practical introduction to graph theory using the `Net.Code.Graph` library and the `graph` CLI.

Use this guide when you want to learn concepts and immediately apply them in code and command-line workflows.

## Learning Path

1. [Core Concepts](01-core-concepts.md)
2. [Modeling Graphs in .NET](02-modeling-graphs-in-net-code-graph.md)
3. [Traversal and Reachability](03-traversal-and-reachability.md)
4. [Shortest Paths](04-shortest-paths.md)
5. [CLI Practice Lab](05-cli-practice-lab.md)

## Included DOT Examples

1. [`dot/social-network.dot`](dot/social-network.dot) (undirected)
2. [`dot/dependency-dag.dot`](dot/dependency-dag.dot) (directed acyclic graph)
3. [`dot/route-map.dot`](dot/route-map.dot) (directed weighted graph with A* heuristics)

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

Continue with [Core Concepts](01-core-concepts.md).
