# Minimum Spanning Trees

`KruskalMinimumSpanningForest` and `PrimMinimumSpanningForest` find a minimum spanning tree (MST) of an undirected graph: the edges that connect every vertex at the lowest total weight. On a graph that is not connected they return a minimum spanning forest, one tree per component.

## API

Call `graph.KruskalMinimumSpanningForest(e => e.Weight)` or `graph.PrimMinimumSpanningForest(e => e.Weight)`. Both return `MinimumSpanningForestResult<TVertex, TEdge, TCost>`, where the weight type `TCost` is inferred from the selector, as for shortest paths: an `int` weight gives an `int` total. The facade exposes the same methods as `graph.Algorithms().SpanningTrees().Kruskal(...)` and `.Prim(...)`. Vertex identity is the graph's own `VertexComparer`.

```csharp
using Net.Code.Graph;

var network = Graph.CreateUndirected<string, Cable>(
[
    new("hq", "branch-1", 4),
    new("hq", "branch-2", 7),
    new("branch-1", "branch-2", 2),
]);

var plan = network.KruskalMinimumSpanningForest(cable => cable.Cost);
Console.WriteLine(string.Join(", ", plan.Edges.Select(c => $"{c.Source} - {c.Target}"))); // branch-1 - branch-2, hq - branch-1
Console.WriteLine(plan.TotalWeight); // 6

record Cable(string Source, string Target, int Cost) : IEdge<string>;
```

Kruskal runs in O(E log E) and Prim in O(E log E) with a heap; both evaluate each weight exactly once.

## Result Contract

`Edges` contains selected forest edges in deterministic selection order, `TotalWeight` is the sum of selected edge weights, `ComponentCount` is the connected component count of the input graph, `VertexCount` is the number of vertices considered by the algorithm, and `IsSpanningTree` is `true` when the input graph is connected (`ComponentCount <= 1`).

## Weight and Determinism Rules

Edge weights must be finite: `NaN` and infinities throw `ArgumentOutOfRangeException` on `weight`. Negative weights are supported. The total is summed with checked arithmetic, so an integer overflow throws `OverflowException`. Equal weights are resolved by edge insertion order, so Kruskal and Prim choose the same edges whenever the minimum spanning forest is unique, and the same input always gives the same output.

## Disconnected Graph Semantics

Disconnected graphs produce a minimum spanning forest. In that case `IsSpanningTree` is `false`, and `ComponentCount` reflects all components, including isolated vertices.

## See Also

- [Structure Analysis](STRUCTURE_ANALYSIS.md)
- [Complexity Notes](COMPLEXITY.md)
- [Graph Theory: Types of Graphs](graph-theory/06-types-of-graphs.md)
