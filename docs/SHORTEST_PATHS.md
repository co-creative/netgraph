# Shortest paths

These methods find the cheapest path between vertices: from one vertex to another, from one vertex to all others, or between all pairs. This page describes which method to call, the cost types, the preconditions and what the results guarantee.

## Choosing an entry point

Most callers want one path between two vertices. `graph.ShortestPath(source, target)` finds the path with the fewest edges, and `graph.ShortestPath(source, target, e => e.Weight)` finds the cheapest one. Both return a `GraphPath`, or `null` when the target cannot be reached. Both stop searching as soon as the target is settled, so a target near the source is found without exploring the rest of the graph.

Using the route map from [Graph theory: shortest Paths](graph-theory/shortest-paths.md):

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string, Route>(
[
    new("A", "B", 2), new("A", "C", 6), new("B", "C", 2),
    new("B", "D", 2), new("C", "D", 2), new("C", "E", 4),
    new("D", "E", 1), new("D", "F", 7), new("E", "F", 1),
]);

var path = graph.ShortestPath("A", "F", e => e.Weight);
if (path is not null)
{
    Console.WriteLine(path);             // A -> B -> D -> E -> F (cost 6)
    Console.WriteLine(path.Cost);        // 6
    Console.WriteLine(path.Edges.Count); // 4
}

record Route(string Source, string Target, int Weight) : IEdge<string>;
```

To get paths from one source to every vertex, use `ShortestPaths(source)` for fewest edges or `ShortestPaths(source, weight)` for cheapest cost (the same as `Dijkstra`). The algorithm-named methods `Dijkstra`, `AStar`, `BellmanFord`, `DagShortestPaths`, `FloydWarshall` and `Johnson` stay available for callers who want a specific algorithm. `Dijkstra`, `AStar`, `ShortestPath` and `ShortestPaths` work on both directed and undirected graphs.

## Cost types

Costs are generic. The weight selector decides the cost type: `e => e.Weight` on a `double` property gives `double` distances, and `e => e.Minutes` on an `int` property gives `int` distances. Any `struct` implementing `INumber<T>` works, including `long` and `decimal`. Integer costs are exact, so two paths of equal cost compare equal; floating-point sums of the same weights added in a different order may not.

Every addition is checked. If a path cost would overflow the cost type, the search throws `OverflowException` instead of returning a wrong path.

## Preconditions

The source vertex must be in the graph (otherwise `ArgumentException` on `source`), and a target or A* goal must be in the graph too (`ArgumentException` on `target` or `goal`). Dijkstra, A* and `ShortestPath` need finite, non-negative weights and throw `ArgumentOutOfRangeException` on `weight` for an edge they examine that breaks this. The A* heuristic must return finite values (`ArgumentOutOfRangeException` on `heuristic`). Bellman-Ford, DAG shortest paths, Floyd-Warshall and Johnson accept negative weights. DAG shortest paths throw `InvalidOperationException` when the graph has a cycle, and Johnson throws it when the graph has a negative cycle.

The weight selector runs during the search, only for the edges the search examines. A negative weight on an edge the search never reaches therefore goes unnoticed.

## Result contract

`ShortestPathResult<TVertex, TEdge, TCost>` reports only vertices whose distance is final. `DistanceTo(vertex)` returns the distance, or `null` when the vertex was not reached or is not in the graph. `TryGetDistance`, `IsReachable`, `PathTo` and `TryGetPath` answer the same question in the other usual shapes. `Distances` is a read-only dictionary of every reached vertex, enumerated in vertex insertion order.

A `GraphPath<TVertex, TEdge, TCost>` is itself the list of its vertices, from source to target, so it can be indexed and enumerated directly. It also carries `Edges`, which tells parallel edges apart, and `Cost`.

A* reports the vertices it settled before reaching the goal. It is optimal when the heuristic is consistent: never more than the true remaining cost, and `h(u) <= weight(u, v) + h(v)` for every edge.

`BellmanFordResult` adds `HasNegativeCycle` and `NegativeCycleVertices`, the endpoints of edges that could still be relaxed after |V| - 1 rounds, in edge order. When a negative cycle is present, a path query whose predecessors run into the cycle returns `null`.

`AllPairsShortestPathResult<TVertex, TEdge, TCost>` stores dense |V| × |V| matrices and answers `DistanceBetween(source, target)` and `PathBetween(source, target)`. `PathBetween` returns the same `GraphPath` as the single-source algorithms, with the vertices, the edges and the cost, because the result keeps the first edge of a shortest path for every pair. Floyd-Warshall reports negative cycles through `HasNegativeCycle`.

## Deterministic tie behavior

When several paths cost the same, the result is always the same. Vertices with equal distance are settled in the order they were discovered, and edges are examined in insertion order. A vertex keeps the first path that reached it at its final distance.

## See also

- [Implicit search](IMPLICIT_SEARCH.md)
- [Complexity](COMPLEXITY.md)
- [Performance](PERFORMANCE.md)
- [Maximum flow and minimum cut](MAX_FLOW_MIN_CUT.md)
- [Graph theory: shortest paths](graph-theory/shortest-paths.md)
