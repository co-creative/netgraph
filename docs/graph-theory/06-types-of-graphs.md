# Types of Graphs

This chapter expands the "types of graphs" part of graph-theory fundamentals with runnable examples.

## Core Types You Should Recognize

1. Directed graph: edges have direction (`u -> v`).
2. Undirected graph: edges are symmetric (`u -- v`).
3. Weighted graph: edges carry a cost (`weight`).
4. Complete graph: every pair of distinct vertices has an edge.
5. Bipartite graph: vertices can be split into two sets, with edges only across sets.
6. DAG: directed acyclic graph (no directed cycle).

## Why Graph Type Is an Algorithm Constraint

1. Topological sort only applies to DAGs.
2. Minimum spanning tree is defined for undirected weighted graphs.
3. Strongly connected components are a directed-graph concept.
4. Bipartite structure enables specialized matching algorithms.
5. Complete graphs are dense; representation and algorithm choices can change for dense workloads.

## DOT Visuals

1. Complete graph: [`dot/types-complete-k4.dot`](dot/types-complete-k4.dot)
2. Bipartite graph: [`dot/types-bipartite.dot`](dot/types-bipartite.dot)
3. DAG example: [`dot/dependency-dag.dot`](dot/dependency-dag.dot)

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

You can quickly confirm:

1. Directed vs undirected by `isDirected`.
2. Dense vs sparse by comparing `edgeCount` to `vertexCount`.

## Practice

1. Add one missing edge in `types-bipartite.dot` that violates bipartite partitioning.
2. Re-render the graph and explain why it is no longer bipartite.

Previous: [CLI Practice Lab](05-cli-practice-lab.md)  
Next: [Graph Representations](07-graph-representations.md)
