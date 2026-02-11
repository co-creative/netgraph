# Cut Vertices, Bridges, and Matching

This chapter covers three high-value theory topics often referenced with connectivity analysis.

A cut vertex (articulation point) is a vertex whose removal increases connected components. A bridge (cut edge) is an edge whose removal increases connected components. A matching is a set of edges with no shared endpoint.

## Theory: Why Cut Vertices and Bridges Matter

These structures identify single points of failure in connectivity. In infrastructure or dependency networks, they reveal fragile joins where one removed element can partition the graph. In depth-first search (DFS)-based analysis they are detected using discovery times and low-link values.

Low-link intuition:

`disc(v)` is the DFS discovery timestamp of vertex `v`, and `low(v)` is the earliest discovery timestamp reachable from `v`'s DFS subtree via tree or back edges. A tree edge `v -> to` is a bridge when `low(to) > disc(v)`. A vertex is an articulation point when it is a DFS root with more than one child, or when it is a non-root vertex `v` with a child `to` satisfying `low(to) >= disc(v)`.

Reference graph:
[`dot/cut-vertex-bridge.dot`](dot/cut-vertex-bridge.dot)

## Cut Vertices and Bridges in Code

```csharp
using Net.Code.Graph;
var graph = Graph.CreateUndirected<string>(
[
    new("A", "B"),
    new("B", "C"),
    new("C", "D"),
    new("C", "E"),
    new("E", "F")
]);

var structure = graph.Algorithms().Structure();
var cutVertices = structure.ArticulationPoints();
var bridges = structure.Bridges();
```

These APIs return deterministic, insertion-order-aligned results for stable testing and reproducible outputs.

## Matching in Code

Use [`dot/matching-bipartite.dot`](dot/matching-bipartite.dot).

```csharp
using Net.Code.Graph;

var bipartite = Graph.CreateUndirected<string>(
[
    new("U1", "V1"),
    new("U1", "V2"),
    new("U2", "V2"),
    new("U2", "V3"),
    new("U3", "V1"),
    new("U3", "V3")
]);

var matching = bipartite.Algorithms().Matching().GreedyMaximalMatching();
```

`GreedyMaximalMatching` guarantees maximality, but not maximum cardinality.

Theory distinction:

A maximal matching cannot be extended by adding one more non-conflicting edge. A maximum matching has the largest possible number of edges. Every maximum matching is maximal, but not every maximal matching is maximum.

## CLI Illustration

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run cut-vertices --input docs/graph-theory/dot/cut-vertex-bridge.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run bridges --input docs/graph-theory/dot/cut-vertex-bridge.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run maximal-matching --input docs/graph-theory/dot/matching-bipartite.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- render --input docs/graph-theory/dot/matching-bipartite.dot --format svg --output docs/graph-theory/dot/matching-bipartite.svg
```

## Practice

1. Add an extra edge in `matching-bipartite.dot` that enables a larger matching.
2. Re-run your greedy matcher and compare cardinality.
3. Validate visually by rendering to SVG.

Previous: [Graph Measurements and Connectivity](09-graph-measurements-and-connectivity.md)  
Next: [Advanced Concepts and Algorithm Roadmap](11-advanced-concepts-and-algorithm-roadmap.md)
