# Shortest paths

What is the cheapest route from warehouse `A` to customer zone `F` in the network below? Dijkstra's algorithm answers it when no cost is negative. When one leg earns a rebate, so that its cost is negative, the answer can change, and it takes a different algorithm to find it.

## Dijkstra, A* and Bellman-Ford

In a weighted graph every edge has a cost, and the cost of a path is the sum of the costs of its edges. A shortest path between two vertices is a path with the lowest cost; there can be several with the same cost. In an unweighted graph every edge costs one, and the shortest path is the one with the fewest edges, which breadth-first search from [Traversal and reachability](traversal-and-reachability.md) already finds.

Dijkstra's algorithm finds the shortest paths from one source to every vertex when no edge cost is negative. It settles vertices in order of their distance from the source: it always takes the closest unsettled vertex next, and relaxes its edges, which means it lowers a neighbor's best known distance when the route through the settled vertex is cheaper. With a binary heap it runs in `O((|V| + |E|) log |V|)` time. When you only need the route to one target, it can stop as soon as that target is settled.

A* (A-star) is Dijkstra guided by an estimate of the remaining cost. Besides the cost so far, `g(n)`, it adds an estimate of the cost still to go, `h(n)`, and expands vertices in order of `f(n) = g(n) + h(n)`. When the estimate never overestimates the remaining cost, and never drops by more than an edge's cost from one vertex to the next (it is consistent), A* still returns a shortest path and usually settles far fewer vertices. A straight-line distance on a map is consistent, because no road is shorter than the straight line. With `h = 0` it is exactly Dijkstra.

Bellman-Ford handles negative costs, such as a rebate on one leg. It relaxes every edge `|V| - 1` times, in `O(|V| · |E|)` time, and then checks once more: if any distance can still drop, a negative cycle can be reached from the source. A negative cycle is a loop that lowers the cost every time you go round it. Then no shortest path exists to the vertices behind that loop, and the algorithm says which vertices are involved. A negative cycle that the source cannot reach does not affect the answer.

In the graph below, `A` and `F` are selected: the highlighted route is the cheapest, at a cost of 6. Click any other vertex to see its route from `A`, or click `A` again and then any target.

```dot live from=A to=F height=400
digraph RouteMap {
  graph [label="Weighted routes with node heuristic 'h'"];

  A [h=6];
  B [h=4];
  C [h=4];
  D [h=2];
  E [h=1];
  F [h=0];

  A -> B [weight=2];
  A -> C [weight=6];
  B -> C [weight=2];
  B -> D [weight=2];
  C -> D [weight=2];
  C -> E [weight=4];
  D -> E [weight=1];
  D -> F [weight=7];
  E -> F [weight=1];
}
```

## Costs on the edge type

Put the cost on the edge type, and tell each algorithm how to read it with a selector. The type of the cost decides the type of the answer: `int` costs give `int` distances, `decimal` costs give `decimal` distances.

```csharp
using Net.Code.Graph;

var routes = Graph.CreateDirected<string, Route>(
[
    new("A", "B", 2), new("A", "C", 6), new("B", "C", 2),
    new("B", "D", 2), new("C", "D", 2), new("C", "E", 4),
    new("D", "E", 1), new("D", "F", 7), new("E", "F", 1),
]);

var cheapest = routes.ShortestPath("A", "F", route => route.Cost);
Console.WriteLine(cheapest); // A -> B -> D -> E -> F (cost 6)
Console.WriteLine(cheapest!.Edges.Count); // 4

record Route(string Source, string Target, int Cost) : IEdge<string>;
```

## Routing from A to F, with a rebate

When you need the distance to every zone, run Dijkstra once and ask the result. It knows which vertices are unreachable, and builds paths on demand:

```csharp tab="C#"
using Net.Code.Graph;

var routes = Graph.CreateDirected<string, Route>(
[
    new("A", "B", 2), new("A", "C", 6), new("B", "C", 2),
    new("B", "D", 2), new("C", "D", 2), new("C", "E", 4),
    new("D", "E", 1), new("D", "F", 7), new("E", "F", 1),
]);

var fromWarehouse = routes.Dijkstra("A", route => route.Cost);
Console.WriteLine(fromWarehouse.DistanceTo("E")); // 5
Console.WriteLine(fromWarehouse.PathTo("D")); // A -> B -> D (cost 4)

// A* with the estimates stored on the vertices of route-map.dot.
var estimate = new Dictionary<string, int> { ["A"] = 6, ["B"] = 4, ["C"] = 4, ["D"] = 2, ["E"] = 1, ["F"] = 0 };
var guided = routes.AStar("A", "F", route => route.Cost, vertex => estimate[vertex]);
Console.WriteLine(guided.PathTo("F")); // A -> B -> D -> E -> F (cost 6)

record Route(string Source, string Target, int Cost) : IEdge<string>;
```

```bash tab="Command line"
graph run shortest-path --input route-map.dot --source A --target F
graph run shortest-path --input route-map.dot --source A --target F --algorithm astar --heuristic-key h
graph run shortest-path --input route-map.dot --source A --target F --algorithm bellman-ford --json
```

Now the rebate: the leg from `C` to `E` pays back 3. Dijkstra refuses negative costs, so ask Bellman-Ford, which also tells you whether the rebate created a loop with no lowest cost:

```csharp
using Net.Code.Graph;

var routes = Graph.CreateDirected<string, Route>(
[
    new("A", "B", 2), new("A", "C", 6), new("B", "C", 2),
    new("B", "D", 2), new("C", "D", 2), new("C", "E", -3),
    new("D", "E", 1), new("D", "F", 7), new("E", "F", 1),
]);

var withRebate = routes.BellmanFord("A", route => route.Cost);
Console.WriteLine(withRebate.HasNegativeCycle); // False
Console.WriteLine(withRebate.PathTo("F")); // A -> B -> C -> E -> F (cost 2)

record Route(string Source, string Target, int Cost) : IEdge<string>;
```

Without the rebate the cheapest route costs 6. With it, the cheapest route goes through `C`, at a total cost of 2. The commands above run the same algorithms on [route-map.dot](dot/route-map.dot), whose vertices carry the A* estimate as an attribute `h`. [Shortest paths](../SHORTEST_PATHS.md) in the library reference covers every option, including shortest paths in acyclic graphs and between all pairs of vertices.

## Try it

In the [playground](https://co-creative.github.io/netgraph/playground/?sample=route-map&from=A&to=F), change the weight of `A -> C` from 6 to 1. The route jumps to `A -> C -> D -> E -> F` with a cost of 5. Then make `C -> E` cost `-3`: the playground switches to Bellman-Ford, says under the answer that it did so because an edge has a negative weight, and finds `A -> C -> E -> F` with a cost of −1. Add `E -> C [weight=1];` to create a loop with a total cost of −2: now no route is shortest, and the answer names the negative cycle through `C` and `E`.
