# Core Concepts

Graph theory models relationships.

1. A `vertex` (or node) is an entity.
2. An `edge` is a relationship between two vertices.
3. A `directed edge` has an arrow (`A -> B`).
4. An `undirected edge` has no arrow (`A -- B`).
5. A `path` is a sequence of connected vertices.
6. A `cycle` is a path that returns to its start.

## Formal Model

A graph is commonly written as `G = (V, E)`:

1. `V` is the set of vertices.
2. `E` is the set of edges.

For a directed graph, each edge is an ordered pair `(u, v)`.
For an undirected graph, each edge is an unordered pair `{u, v}`.

In practice:

1. Vertex identity should be stable because algorithms rely on equality.
2. Edge meaning should be explicit (dependency, route, capacity, similarity, ...).

## Core Terminology You Will Reuse

1. Adjacent vertices: vertices joined by one edge.
2. Degree: number of incident edges (or in/out degree for directed graphs).
3. Reachability: whether a vertex can be reached from another by following edges.
4. Connectedness:
   - Undirected: one connected component means every vertex can reach every other.
   - Directed: use weak/strong connected components.

## Why These Concepts Matter for Algorithms

1. Direction decides which paths are legal.
2. Weights decide what "shortest" means.
3. Connectedness tells you whether a solution can exist at all.
4. Acyclic vs cyclic structure changes which algorithms apply (for example topological sort requires acyclicity).

## Visual Intuition with DOT

Open the included files:

1. [`social-network.dot`](dot/social-network.dot): undirected friendships.
2. [`dependency-dag.dot`](dot/dependency-dag.dot): directed build dependencies.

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

## See the Concepts Through the CLI

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/social-network.dot
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/dependency-dag.dot --json
```

Interpretation:

1. `isDirected: false` means undirected relationships.
2. `isDirected: true` means arrow-based relationships.
3. `vertices` and `edges` help you sanity-check the model before algorithm work.

## Practice

1. Add one vertex and one edge to `social-network.dot`.
2. Run `inspect` again and confirm the counts changed as expected.

Next: [Modeling Graphs in .NET](02-modeling-graphs-in-net-code-graph.md)
