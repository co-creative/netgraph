# Cut Vertices, Bridges, and Matching

Which station or link failures would split the network, and which demand-supply pairings maximize assignments without endpoint conflicts?

## Concept

A cut vertex (articulation point) is a vertex whose removal increases connected components, and a bridge is an edge with the same property. Both identify single points of failure. They are typically detected with depth-first search discovery and low-link values, where `low(to) > disc(v)` signals a bridge on tree edge `v -> to`.

A matching is a set of edges with no shared endpoint. A maximal matching cannot be extended by one more compatible edge, while a maximum matching has the largest possible cardinality. This distinction is essential when capacity guarantees matter.

Reference graphs: [`dot/cut-vertex-bridge.dot`](dot/cut-vertex-bridge.dot) and [`dot/matching-bipartite.dot`](dot/matching-bipartite.dot).

## Model It with `Net.Code.Graph`

```csharp
using Net.Code.Graph;

var resilienceGraph = Graph.CreateUndirected<string>(
[
    new("A", "B"),
    new("B", "C"),
    new("C", "D"),
    new("C", "E"),
    new("E", "F")
]);

var bipartite = Graph.CreateUndirected<string>(
[
    new("U1", "V1"),
    new("U1", "V2"),
    new("U2", "V2"),
    new("U2", "V3"),
    new("U3", "V1"),
    new("U3", "V3")
]);
```

## Solve the Question

Find fragile points and candidate pairings:

```csharp
var structure = resilienceGraph.Algorithms().Structure();
var cutVertices = structure.ArticulationPoints();
var bridges = structure.Bridges();

var matching = bipartite.Algorithms().Matching().GreedyMaximalMatching();
```

When partition membership is known, use Hopcroft-Karp to compute a maximum bipartite matching:

```csharp
using System;

var maximum = bipartite.Algorithms().Matching().HopcroftKarpMaximumBipartiteMatching(
    vertex => vertex.StartsWith("U", StringComparison.Ordinal));
```

In this example, vertices starting with `U` are treated as the left partition and `V` vertices as the right partition.

Run equivalent CLI checks:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run cut-vertices --input docs/graph-theory/dot/cut-vertex-bridge.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run bridges --input docs/graph-theory/dot/cut-vertex-bridge.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run maximal-matching --input docs/graph-theory/dot/matching-bipartite.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- render --input docs/graph-theory/dot/matching-bipartite.dot --format svg --output docs/graph-theory/dot/matching-bipartite.svg
```

The CLI currently exposes greedy maximal matching as the command-line baseline. Use the core API for Hopcroft-Karp maximum matching when exact bipartite cardinality matters.

## Practice

1. Add an extra edge in `matching-bipartite.dot` that enables a larger matching.
2. Re-run greedy matching and compare cardinality.
3. Validate visually by rendering to SVG.

Previous: [Graph Measurements and Connectivity](09-graph-measurements-and-connectivity.md)  
Next: [Advanced Concepts and Algorithm Roadmap](11-advanced-concepts-and-algorithm-roadmap.md)

