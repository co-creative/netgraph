# Core Concepts

Graph theory models relationships.

A `vertex` (or node) represents an entity, and an `edge` represents a relationship between two entities. If the relationship has direction, the edge is directed (`A -> B`); if it does not, the edge is undirected (`A -- B`). A `path` is a sequence of connected vertices, and a `cycle` is a path that eventually returns to its starting vertex.

## Formal Model

A graph is commonly written as `G = (V, E)`, where `V` is the set of vertices and `E` is the set of edges.

For a directed graph, each edge is an ordered pair `(u, v)`.
For an undirected graph, each edge is an unordered pair `{u, v}`.

In practice, vertex identity should be stable because algorithms rely on equality, and edge meaning should be explicit (for example dependency, route, capacity, or similarity) so algorithm output is interpretable.

## Core Terminology You Will Reuse

Adjacent vertices are vertices joined by one edge. Degree describes the number of incident edges (or in/out degree for directed graphs). Reachability describes whether one vertex can be reached from another by following edges. Connectedness depends on graph type: in undirected graphs, one connected component means every vertex can reach every other vertex, while in directed graphs you reason with weak and strong connected components.

## Why These Concepts Matter for Algorithms

Direction decides which paths are legal, weights decide what “shortest” means, and connectedness tells you whether a solution can exist at all. Acyclic versus cyclic structure also changes which algorithms apply; for example, topological sorting requires acyclicity.

## Visual Intuition with DOT

Open the included files to build intuition: [`social-network.dot`](dot/social-network.dot) shows undirected friendships, while [`dependency-dag.dot`](dot/dependency-dag.dot) shows directed build dependencies.

## Build the Same Idea in `Net.Code.Graph`

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Structures;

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

The collection initializer works because graph types expose `Add(TEdge)`.

## See the Concepts Through the Command-Line Interface (CLI)

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/social-network.dot
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/dependency-dag.dot --json
```

Interpretation is straightforward: `isDirected: false` means undirected relationships, `isDirected: true` means arrow-based relationships, and the `vertices`/`edges` counts help sanity-check the model before algorithm work.

## Practice

1. Add one vertex and one edge to `social-network.dot`.
2. Run `inspect` again and confirm the counts changed as expected.

Next: [Modeling Graphs in .NET](02-modeling-graphs-in-net-code-graph.md)
