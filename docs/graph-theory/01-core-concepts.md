# Core Concepts

If the `Payments` service goes down, which customer-facing systems are impacted immediately and which are not affected at all? What is the fastest route to deliver an order across multiple warehouses and transit hubs? Which supplier-to-customer assignments maximize fulfilled demand without over-allocating any supplier?

Graph theory helps answer these kinds of business questions by modeling entities as vertices and relationships as edges, then applying algorithms that compute impact, route cost, reachability, structure, and optimal pairings.

## Concept

Graph theory models relationships with a graph `G = (V, E)`, where `V` is the set of vertices and `E` is the set of edges. A vertex (or node) represents an entity and an edge represents a relationship between two entities. If direction matters, use a directed edge (`A -> B`); if direction does not matter, use an undirected edge (`A -- B`).

A path is a sequence of connected vertices, and a cycle is a path that returns to its start. These definitions are not just vocabulary. They determine which algorithms are valid, whether solutions can exist, and how to interpret output. For example, topological sorting only applies to directed acyclic graphs, while connected-component analysis depends on directed versus undirected semantics.

## Model It with `Net.Code.Graph`

```csharp
using Net.Code.Graph;

var friendships = Graph.CreateUndirected<string>(
[
    new("Alice", "Bob"),
    new("Alice", "Carol"),
    new("Bob", "Diana"),
    new("Carol", "Erin")
]);

var dependencies = Graph.CreateDirected<string>(
[
    new("WebApp", "Api"),
    new("Api", "Domain"),
    new("Domain", "Persistence")
]);
```

In both models, stable vertex identity and explicit edge meaning are essential. Algorithms rely on equality semantics, so identity should not shift after insertion.

## Solve the Question

You can validate your mental model first with the command-line interface (CLI), then move to algorithm APIs.

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/social-network.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/dependency-dag.dot --json
```

If `isDirected` and vertex/edge counts match expectation, your representation is ready for traversal, shortest path, and structure analysis.

For visual intuition, compare [`social-network.dot`](dot/social-network.dot) and [`dependency-dag.dot`](dot/dependency-dag.dot).

## Practice

1. Add one vertex and one edge to `social-network.dot`.
2. Run `inspect` again and confirm the counts changed as expected.

Next: [Modeling Graphs in .NET](02-modeling-graphs-in-net-code-graph.md)

