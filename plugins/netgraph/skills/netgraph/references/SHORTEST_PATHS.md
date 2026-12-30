<!-- Generated from docs/SHORTEST_PATHS.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

# Shortest paths

These methods find the cheapest path between vertices: from one vertex to another, from one vertex to all others, or between all pairs. They also list the next-best alternatives to a cheapest path. This page describes which method to call, the cost types, the preconditions and what the results guarantee.

## Choosing an entry point

Most callers want one path between two vertices. `graph.ShortestPath(source, target)` finds the path with the fewest edges, and `graph.ShortestPath(source, target, e => e.Weight)` finds the cheapest one. Both return a `GraphPath`, or `null` when the target cannot be reached. Both stop searching as soon as the target is settled, so a target near the source is found without exploring the rest of the graph.

Using the route map from [Graph theory: shortest Paths](https://co-creative.github.io/netgraph/graph-theory/shortest-paths.md):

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

On the command line, `graph run shortest-path` finds one path and `graph run all-pairs` the whole distance table, with `--algorithm floyd-warshall` (the default) or `johnson`. `all-pairs` prints a row per vertex with the distances it reaches, or the edges of a negative cycle, and refuses graphs of more than 500 vertices unless `--max-vertices` allows more, because its answer grows with the square of the vertex count:

```bash
graph run all-pairs --input route-map.dot
```

```text
algorithm: floyd-warshall
inputDirected: true
vertices: 6
from A: A=0, B=2, C=4, D=4, E=5, F=6
from B: B=0, C=2, D=2, E=3, F=4
from C: C=0, D=2, E=3, F=4
from D: D=0, E=1, F=2
from E: E=0, F=1
from F: F=0
```

## Alternative routes: k shortest paths

The cheapest route is not always usable: a road is closed, a link is down, or a planner wants to offer a choice. `graph.KShortestPaths(source, target, k, weight)` returns up to `k` routes, cheapest first, using Yen's algorithm. Every route is loopless: it never visits a vertex twice. The first route is the one `ShortestPath` returns, and each further route is the cheapest loopless route not yet listed, so the costs never decrease. On the route map, the three cheapest routes from A to F cost 6, 8 and 9:

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string, Route>(
[
    new("A", "B", 2), new("A", "C", 6), new("B", "C", 2),
    new("B", "D", 2), new("C", "D", 2), new("C", "E", 4),
    new("D", "E", 1), new("D", "F", 7), new("E", "F", 1),
]);

var routes = graph.KShortestPaths("A", "F", 3, e => e.Weight);
Console.WriteLine(routes.Count); // 3
Console.WriteLine(routes[0]);    // A -> B -> D -> E -> F (cost 6)
Console.WriteLine(routes[1]);    // A -> B -> C -> D -> E -> F (cost 8)
Console.WriteLine(routes[2]);    // A -> B -> C -> E -> F (cost 9)

record Route(string Source, string Target, int Weight) : IEdge<string>;
```

Routes are told apart by their edges, not only by their vertices, so two parallel edges between the same vertices give two routes. When fewer than `k` loopless routes exist, the list holds all of them; when the target cannot be reached, it is empty; and from a vertex to itself it holds the single route of no edges. `KShortestPaths(source, target, k)` without a weight counts edges instead. Both overloads work on directed and undirected graphs.

Each new route costs one shortest-path search per vertex of the previous route, so the work grows with `k` and with the length of the routes, in O(k · V · (V + E) log V) at worst. The searches run on the graph itself, with the vertices and edges they must avoid masked out, so no copy of the graph is made. The method takes a `CancellationToken` as its last parameter and checks it before every search; a cancelled call throws `OperationCanceledException`. The weight selector is called at most once per edge.

## Searching from both ends

`graph.BidirectionalShortestPath(source, target, weight)` finds a cheapest path with two searches at once: one grows from the source, the other from the target against the direction of the edges. It stops when the two smallest tentative distances on either side add up to at least the cheapest connection found so far, which is then the cheapest path. When the target is far from the source, the two searches together usually settle fewer vertices than one search from the source; the method pays for that with a second set of distance arrays. On the route map it finds the same route:

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string, Route>(
[
    new("A", "B", 2), new("A", "C", 6), new("B", "C", 2),
    new("B", "D", 2), new("C", "D", 2), new("C", "E", 4),
    new("D", "E", 1), new("D", "F", 7), new("E", "F", 1),
]);

var path = graph.BidirectionalShortestPath("A", "F", e => e.Weight);
Console.WriteLine(path); // A -> B -> D -> E -> F (cost 6)

record Route(string Source, string Target, int Weight) : IEdge<string>;
```

The path always costs the same as the one `ShortestPath` returns. When several paths cost the same, the two methods may pick different ones, because they discover vertices in a different order. It works on directed and undirected graphs and returns `null` when the target cannot be reached.

## Cost types

Costs are generic. The weight selector decides the cost type: `e => e.Weight` on a `double` property gives `double` distances, and `e => e.Minutes` on an `int` property gives `int` distances. Any `struct` implementing `INumber<T>` works, including `long` and `decimal`. Integer costs are exact, so two paths of equal cost compare equal; floating-point sums of the same weights added in a different order may not.

Every addition is checked. If a path cost would overflow the cost type, the search throws `OverflowException` instead of returning a wrong path.

## Preconditions

The source vertex must be in the graph (otherwise `ArgumentException` on `source`), and a target or A* goal must be in the graph too (`ArgumentException` on `target` or `goal`). Dijkstra, A*, `ShortestPath`, `BidirectionalShortestPath` and `KShortestPaths` need finite, non-negative weights and throw `ArgumentOutOfRangeException` on `weight` for an edge they examine that breaks this. The A* heuristic must return finite values (`ArgumentOutOfRangeException` on `heuristic`). Bellman-Ford, DAG shortest paths, Floyd-Warshall and Johnson accept negative weights. DAG shortest paths throw `InvalidOperationException` when the graph has a cycle, and Johnson throws it when the graph has a negative cycle. `KShortestPaths` throws `ArgumentOutOfRangeException` on `k` when `k` is zero or negative.

The weight selector runs during the search, only for the edges the search examines. A negative weight on an edge the search never reaches therefore goes unnoticed.

## Result contract

`ShortestPathResult<TVertex, TEdge, TCost>` reports only vertices whose distance is final. `DistanceTo(vertex)` returns the distance, or `null` when the vertex was not reached or is not in the graph. `TryGetDistance`, `IsReachable`, `PathTo` and `TryGetPath` answer the same question in the other usual shapes. `Distances` is a read-only dictionary of every reached vertex, enumerated in vertex insertion order.

A `GraphPath<TVertex, TEdge, TCost>` is itself the list of its vertices, from source to target, so it can be indexed and enumerated directly. It also carries `Edges`, which tells parallel edges apart, and `Cost`.

A* reports the vertices it settled before reaching the goal. It is optimal when the heuristic is consistent: never more than the true remaining cost, and `h(u) <= weight(u, v) + h(v)` for every edge.

`BellmanFordResult` adds `HasNegativeCycle` and `NegativeCycleVertices`, the endpoints of edges that could still be relaxed after |V| - 1 rounds, in edge order, and `NegativeCycle`, the edges of one negative cycle in order. When a negative cycle is present, a path query whose predecessors run into the cycle returns `null`.

`TryGetParentEdge(vertex, out edge)` gives the edge through which a reached vertex was reached, in O(1); it returns `false` for the source and for unreached vertices. The distances and parent edges are a certificate: `Verify(graph, weight)` on the single-source, Bellman-Ford and all-pairs results checks them against a graph and says whether they are proved optimal, or whether a negative cycle is witnessed. [Checking results](CHECKING_RESULTS.md) shows how.

`AllPairsShortestPathResult<TVertex, TEdge, TCost>` stores dense |V| × |V| matrices and answers `DistanceBetween(source, target)` and `PathBetween(source, target)`. `PathBetween` returns the same `GraphPath` as the single-source algorithms, with the vertices, the edges and the cost, because the result keeps the first edge of a shortest path for every pair. Floyd-Warshall reports negative cycles through `HasNegativeCycle` and `NegativeCycle`; Johnson throws `InvalidOperationException` on one.

## Deterministic tie behavior

When several paths cost the same, the result is always the same. Vertices with equal distance are settled in the order they were discovered, and edges are examined in insertion order. A vertex keeps the first path that reached it at its final distance.

`BidirectionalShortestPath` advances the side whose next vertex is nearer, the forward side on a tie, and keeps the first connection it finds at the final cost. `KShortestPaths` lists routes of equal cost in the order Yen's algorithm finds them, which is the same on every run.

## See also

- [Implicit search](IMPLICIT_SEARCH.md)
- [Complexity](https://co-creative.github.io/netgraph/COMPLEXITY.md)
- [Performance](https://co-creative.github.io/netgraph/PERFORMANCE.md)
- [Maximum flow and minimum cut](https://co-creative.github.io/netgraph/MAX_FLOW_MIN_CUT.md)
- [Checking results](CHECKING_RESULTS.md)
- [Graph theory: shortest paths](https://co-creative.github.io/netgraph/graph-theory/shortest-paths.md)
