# Tours and partitions

Two classic problems ask for the best way to arrange all the vertices of a graph, and both are hard: no algorithm is known that always finds the best answer quickly. The traveling salesman problem (TSP) asks for the shortest closed tour that visits every vertex, such as a delivery route through every customer and back to the depot. Graph bisection asks for a split of the vertices into two halves of equal size with as few edges between them as possible, such as placing services on two servers so that little traffic crosses between them. Net.Code.Graph answers both with well-known heuristics: they are fast and usually good, but they do not promise the best answer. Both work on undirected graphs.

```csharp
using Net.Code.Graph;

var towns = Graph.CreateUndirected<string, Road>(
    [new("A", "B", 1), new("B", "C", 1), new("C", "D", 1), new("D", "A", 1), new("A", "C", 5)]);

var tour = towns.ApproximateTravelingSalesmanTour(road => road.Km);
Console.WriteLine(string.Join(" -> ", tour.Vertices)); // A -> B -> C -> D -> A
Console.WriteLine(tour.Cost); // 4

var services = Graph.CreateUndirected<string>(
    [("Web", "Api"), ("Api", "Auth"), ("Auth", "Web"), ("Db", "Cache"), ("Cache", "Queue"), ("Queue", "Db"), ("Api", "Db")]);

var halves = services.KernighanLinBisection();
Console.WriteLine(string.Join(", ", halves.First)); // Web, Api, Auth
Console.WriteLine(halves.CutWeight); // 1

record Road(string Source, string Target, double Km) : IEdge<string>;
```

## Methods

| Method | Returns |
|---|---|
| `graph.ApproximateTravelingSalesmanTour(weight)`, `graph.ApproximateTravelingSalesmanTour(start, weight)` | `TourResult<TVertex, TEdge>`: the visiting `Order`, the closed walk as `Vertices` and `Edges`, and its `Cost`. |
| `graph.KernighanLinBisection(seed)`, `graph.KernighanLinBisection(weight, seed)` | `BisectionResult<TVertex>`: the halves `First` and `Second`, the `CutWeight` between them, and `IsInFirst(vertex)`. |

Both take a `CancellationToken` as their last parameter. The result types live in `Net.Code.Graph.Algorithms.Tours` and `Net.Code.Graph.Algorithms.Partitioning`.

## Traveling salesman tours

`ApproximateTravelingSalesmanTour` builds a tour with the nearest-neighbor heuristic and then improves it with 2-opt moves. The nearest-neighbor tour starts at the start vertex, or the first vertex of the graph, and always moves on to the closest vertex not yet visited; ties go to the vertex added first. A 2-opt move takes two edges of the tour, removes them and reconnects the two pieces the other way, which removes a crossing on a map; moves are applied until none shortens the tour. The result is the same on every run. On points in the plane such tours are usually within a few percent of the shortest, but there is no guaranteed bound. [`OptimalTravelingSalesmanTour`](EXACT_ANSWERS.md#the-shortest-tour) searches for the shortest tour, within a time limit if you set one.

The graph does not have to be complete. The method works on shortest-path distances, so where two consecutive vertices of the tour are not joined by an edge, the tour follows a shortest path between them. `Order` lists every vertex once in visiting order, and `Vertices` and `Edges` give the whole closed walk, which then passes some vertices more than once. On a path `A - B - C`, the order is `A, B, C` and the walk is `A -> B -> C -> B -> A`. The graph must be connected, otherwise the method throws `InvalidOperationException`, and the weights must be finite and non-negative. A graph with one vertex gives a tour of cost 0, and a graph without vertices an empty tour.

The method computes the distances between all pairs of vertices first, in `O(V · (V + E) log V)` time and `O(V²)` memory, and each round of 2-opt moves takes `O(V²)` time. It suits graphs of up to a few thousand vertices.

## Kernighan–Lin bisection

`KernighanLinBisection` splits the vertices into two halves whose sizes differ by at most one; the first half takes the extra vertex. It starts from a split, the first half of the vertices in insertion order, or a random split when a `seed` is given, and improves it in passes. A pass repeatedly swaps the pair of vertices across the halves that lowers the cut most, or raises it least, and locks the two; at the end of the pass it keeps the run of swaps that lowered the cut most. Passes repeat until one gains nothing. Allowing swaps that make the cut worse for a while lets a pass climb out of a split that no single swap improves.

Without a weight selector every edge counts 1; with one, the cut is the total weight of the edges between the halves, and weights must be finite and non-negative. Self-loops never cross and do not count. The same seed gives the same halves on every run and every machine, and trying a few seeds and keeping the smallest `CutWeight` often finds a better split. A step of a pass scans the candidates of each half in order of their gain and stops as soon as no pair can beat the best one so far, so a pass usually takes `O(V² log V)` time and `O(V³)` in the worst case; the number of passes is usually small. The method suits graphs of up to a few thousand vertices. For splitting a graph into groups of any size that are densely connected inside, use [community detection](COMMUNITIES.md) instead.

## In the command line

`graph run tour --input towns.dot --weight-key km` prints the tour through every vertex of a file, and `graph run bisection --input services.dot --seed 1` prints the two halves; see the [command reference](GRAPH_CLI.md).

## See also

- [Exact answers](EXACT_ANSWERS.md), the shortest tour instead of a short one
- [Cliques and vertex covers](CLIQUES.md), another hard problem with an approximate answer
- [Shortest paths](SHORTEST_PATHS.md)
- [Graph theory: beyond the basics](graph-theory/beyond-the-basics.md)
