# Types of Graphs

## Real-Life Question

Is this workload a delivery sequence, a mutual relationship network, or a two-sided assignment, and which algorithm class should be used to avoid wrong business decisions?

## Concept

Graph type is an algorithm constraint, not just a label. Directed graphs model one-way relations, undirected graphs model symmetric relations, weighted graphs introduce cost, complete graphs are maximally dense, bipartite graphs encode two disjoint sides, and a directed acyclic graph (DAG) guarantees no directed cycle.

These distinctions determine which results are meaningful. Topological sort requires a DAG, minimum spanning trees require weighted undirected structure, and strong connectivity is a directed-graph property. Ignoring type can produce outputs that look plausible but are invalid for the business question.

## Model It with `Net.Code.Graph`

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

var k4 = Graph.CreateUndirected<string>(
[
    new("A", "B"),
    new("A", "C"),
    new("A", "D"),
    new("B", "C"),
    new("B", "D"),
    new("C", "D")
]);

var dag = Graph.CreateDirected<string>(
[
    new("Build", "Test"),
    new("Test", "Package"),
    new("Package", "Deploy")
]);

readonly record struct WeightedEdge(string Source, string Target, double Weight) : IEdge<string>;
var weighted = Graph.CreateDirected<string, WeightedEdge>(
[
    new("A", "B", 2),
    new("B", "C", 1),
    new("A", "C", 5)
]);
```

## Solve the Question

Use inspection to validate type assumptions from files before selecting algorithms.

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/types-complete-k4.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/types-bipartite.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/dependency-dag.dot --json
```

Then apply a type-specific algorithm. For example, run topological sorting on the DAG and matching on the bipartite graph.

Relevant visuals: [`dot/types-complete-k4.dot`](dot/types-complete-k4.dot), [`dot/types-bipartite.dot`](dot/types-bipartite.dot), and [`dot/dependency-dag.dot`](dot/dependency-dag.dot).

## Practice

1. Add one edge inside the same partition in `types-bipartite.dot`.
2. Re-render the graph and explain why it is no longer bipartite.

Previous: [CLI Practice Lab](05-cli-practice-lab.md)  
Next: [Graph Representations](07-graph-representations.md)
