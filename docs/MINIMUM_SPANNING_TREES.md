# Minimum spanning trees

`KruskalMinimumSpanningForest` and `PrimMinimumSpanningForest` find a minimum spanning tree (MST) of an undirected graph: the edges that connect every vertex at the lowest total weight, such as the cheapest cables that still reach every building. On a graph that is not connected they return a minimum spanning forest, one tree per component.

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

## Methods

| Method | Returns |
|---|---|
| `KruskalMinimumSpanningForest(weight)` | `MinimumSpanningForestResult<TVertex, TEdge, TCost>` |
| `PrimMinimumSpanningForest(weight)` | `MinimumSpanningForestResult<TVertex, TEdge, TCost>` |

The result holds `Edges`, the chosen edges in the order the algorithm chose them; `TotalWeight`, their sum; `VertexCount`; `ComponentCount`, the number of connected components of the graph, isolated vertices included; and `IsSpanningTree`, which is `true` when the graph is connected, so that the forest is a single tree. `Verify(graph, weight)` checks that the edges form a forest spanning every component and that no edge outside it weighs less than a forest edge on the path between its ends (the cycle property), which proves the forest minimum, in `O(E log V)` ([Checking results](CHECKING_RESULTS.md)). The same methods are available as `graph.Algorithms().SpanningTrees().Kruskal(...)` and `.Prim(...)`.

## Behavior

The weight type comes from the selector, as for shortest paths: an `int` weight gives an `int` total, and any type that implements `INumber<T>` works. Weights must be finite; `NaN` and infinities throw `ArgumentOutOfRangeException` on `weight`. Negative weights are allowed. The total is summed with checked arithmetic, so an overflow throws `OverflowException` instead of returning a wrong total. Each weight is read once.

Equal weights are resolved by edge insertion order. Kruskal and Prim therefore choose the same edges whenever the minimum spanning forest is unique, and the same input always gives the same output. Prim grows one tree per component, starting from the first vertex of each component in insertion order.

## Complexity

Both run in `O(E log E)` time and `O(V + E)` memory. Kruskal sorts the edges and joins trees with a union-find structure; Prim grows each tree with a heap.

## See also

- [Structure](STRUCTURE_ANALYSIS.md)
- [Graph theory: advanced concepts](graph-theory/beyond-the-basics.md)
