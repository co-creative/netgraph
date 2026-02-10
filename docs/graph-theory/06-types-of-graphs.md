# Types of Graphs

This chapter expands the "types of graphs" part of graph-theory fundamentals with runnable examples.

## Core Types You Should Recognize

A directed graph has directional edges (`u -> v`), while an undirected graph has symmetric edges (`u -- v`). A weighted graph attaches cost values to edges (for example `weight`). A complete graph contains an edge between every pair of distinct vertices. A bipartite graph can be split into two vertex sets with edges only across sets. A DAG is a directed acyclic graph with no directed cycle.

## Why Graph Type Is an Algorithm Constraint

Topological sort only applies to DAGs, minimum spanning trees are defined for undirected weighted graphs, and strongly connected components are a directed-graph concept. Bipartite structure enables specialized matching algorithms, while complete graphs are dense enough that representation and algorithm choices can shift compared to sparse workloads.

## DOT Visuals

Use these DOT files for visual grounding: [`dot/types-complete-k4.dot`](dot/types-complete-k4.dot) for a complete graph, [`dot/types-bipartite.dot`](dot/types-bipartite.dot) for a bipartite graph, and [`dot/dependency-dag.dot`](dot/dependency-dag.dot) for a DAG.

## Model the Same Graph Types in `Net.Code.Graph`

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Structures;

// Undirected + complete K4.
var k4 = Graph.CreateUndirected<string>(
[
    new("A", "B"),
    new("A", "C"),
    new("A", "D"),
    new("B", "C"),
    new("B", "D"),
    new("C", "D")
]);

// Directed DAG.
var dag = Graph.CreateDirected<string>(
[
    new("Build", "Test"),
    new("Test", "Package"),
    new("Package", "Deploy")
]);

// Weighted directed graph (record struct edge type).
readonly record struct WeightedEdge(string Source, string Target, double Weight) : IEdge<string>;
var weighted = Graph.CreateDirected<string, WeightedEdge>(
[
    new("A", "B", 2),
    new("B", "C", 1),
    new("A", "C", 5)
]);
```

## Use the CLI to Inspect Type Characteristics

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/types-complete-k4.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/types-bipartite.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/dependency-dag.dot --json
```

You can quickly confirm directed versus undirected behavior through `isDirected`, and get a first density signal by comparing `edgeCount` to `vertexCount`.

## Practice

1. Add one missing edge in `types-bipartite.dot` that violates bipartite partitioning.
2. Re-render the graph and explain why it is no longer bipartite.

Previous: [CLI Practice Lab](05-cli-practice-lab.md)  
Next: [Graph Representations](07-graph-representations.md)
