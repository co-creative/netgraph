# Cut Vertices, Bridges, and Matching

This chapter covers three high-value theory topics often referenced with connectivity analysis.

1. Cut vertex (articulation point): removing it increases connected components.
2. Bridge (cut edge): removing it increases connected components.
3. Matching: a set of edges with no shared endpoint.

## Theory: Why Cut Vertices and Bridges Matter

1. They identify single points of failure in connectivity.
2. In infrastructure or dependency networks, they highlight fragile joins.
3. In DFS-based analysis, they are detected using discovery times and low-link values.

Low-link intuition:

1. `disc(v)`: DFS discovery timestamp of vertex `v`.
2. `low(v)`: earliest reachable discovery timestamp from `v`'s DFS subtree via tree or back edges.
3. Bridge condition (tree edge `v -> to`): `low(to) > disc(v)`.
4. Articulation condition:
   - DFS root with more than one child
   - Non-root vertex `v` where some child `to` has `low(to) >= disc(v)`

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

1. Maximal matching: cannot add one more edge without conflict.
2. Maximum matching: has the largest possible number of edges.

Every maximum matching is maximal, but not every maximal matching is maximum.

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
