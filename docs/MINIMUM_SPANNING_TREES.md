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

## On the command line

`graph run spanning-tree` computes the forest of a graph file, reading weights from the edge attribute `weight`, or another one named with `--weight-key`; when no edge has the attribute, every edge weighs 1. `--algorithm prim` uses Prim instead of Kruskal, and `--verify` adds the cycle-property check. On the [city-routes.dot](graph-theory/dot/city-routes.dot) sample, the train times between European cities:

```bash
graph run spanning-tree --input city-routes.dot
```

```text
algorithm: kruskal
inputDirected: false
totalWeight: 43.60000000000001
componentCount: 1
isSpanningTree: true
edge: Cologne -- Frankfurt (1)
edge: Brussels -- Paris (1.5)
...
```

The total is 43.6 hours; the last digit is the rounding of adding decimal fractions in binary, which the tool prints as it is. With `--json`, `edges` lists the forest edges as edge references ([The graph tool](GRAPH_CLI.md#run)).

## A random spanning tree

`RandomSpanningForest()` draws a spanning tree at random from all spanning trees of the graph, each equally likely, and one per component when the graph is not connected. That is how a perfect maze is made: a grid of cells whose spanning tree is the passages. With a weight selector, the probability of a tree is proportional to the product of its weights, so heavy edges are chosen more often. Shuffling the edges before running Kruskal looks similar but prefers some trees over others.

```csharp
using Net.Code.Graph;

var cells = Graph.CreateUndirected<(int Row, int Column)>(
    [.. from row in Enumerable.Range(0, 5)
        from column in Enumerable.Range(0, 5)
        from next in new[] { (row, column + 1), (row + 1, column) }
        where next.Item1 < 5 && next.Item2 < 5
        select ((row, column), next)]);

var maze = cells.RandomSpanningForest(seed: 7);
Console.WriteLine($"{maze.Edges.Count} passages, one tree: {maze.IsSpanningTree}"); // 24 passages, one tree: True
```

On a directed graph, `RandomSpanningTree(root)` draws a tree whose edges lead every vertex to the root, and throws `InvalidOperationException` when a vertex cannot reach it. Both use Wilson's algorithm, which walks at random until it meets the tree and drops the loops it made; the same `seed` gives the same tree. Its running time is random too: about `O(V + E)` on well-connected graphs, but up to `O(V · E)` on others, and longer when weights differ by orders of magnitude, so both methods accept a cancellation token. The tool draws one with `graph run random-tree --input city-routes.dot --seed 7`.

## Complexity

Kruskal and Prim run in `O(E log E)` time and `O(V + E)` memory. Kruskal sorts the edges and joins trees with a union-find structure; Prim grows each tree with a heap.

## See also

- [Structure](STRUCTURE_ANALYSIS.md)
- [Graph theory: advanced concepts](graph-theory/beyond-the-basics.md)
