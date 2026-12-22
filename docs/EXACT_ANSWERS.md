# Exact answers to hard problems

For some questions no algorithm is known that is fast on every graph: the fewest colors, a cycle through every vertex, the shortest round trip. Net.Code.Graph answers them exactly by searching, and lets you say how long it may search. When the limit is reached you get the best answer found so far, together with what is known about a better one. On many graphs the search finishes in a moment; on others it would run for years, and nothing about the graph's size tells you beforehand which it will be.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Algorithms.Exact;

// Exams that share students can't be at the same time.
var exams = Graph.CreateUndirected<string>(
    [("Art", "Biology"), ("Biology", "Chemistry"), ("Chemistry", "Drama"), ("Drama", "English"), ("English", "Art")]);

var slots = exams.MinimumColoring();
Console.WriteLine($"{slots.ColorCount} slots, optimal: {slots.IsOptimal}"); // 3 slots, optimal: True

var round = exams.HamiltonianCycle();
Console.WriteLine($"{round.Status}: {string.Join(" -> ", round.Vertices)}"); // Found: Art -> Biology -> Chemistry -> Drama -> English -> Art

var towns = Graph.CreateUndirected<string, Road>(
    [new("A", "B", 1), new("A", "C", 9), new("A", "D", 5), new("A", "E", 4), new("B", "C", 1),
     new("B", "D", 7), new("B", "E", 3), new("C", "D", 2), new("C", "E", 8), new("D", "E", 1)]);

var limits = new ExactSearchOptions { TimeLimit = TimeSpan.FromSeconds(5) };
var trip = towns.OptimalTravelingSalesmanTour(road => road.Km, limits);
Console.WriteLine($"{trip.Tour.Cost} km, no tour is shorter than {trip.LowerBound} km"); // 9 km, no tour is shorter than 9 km

record Road(string Source, string Target, double Km) : IEdge<string>;
```

## Methods

| Method | Returns |
|---|---|
| `graph.MinimumColoring(options)` | `ExactColoringResult<TVertex>`: `Colors`, `ColorCount`, `GetColor(vertex)`, `LowerBound`, `IsOptimal` and a `Clique`. |
| `graph.HamiltonianCycle(options)`, on directed and undirected graphs | `HamiltonianCycleResult<TVertex, TEdge>`: a `Status`, and the cycle as `Vertices` and `Edges`. |
| `graph.OptimalTravelingSalesmanTour(weight, options)` | `ExactTourResult<TVertex, TEdge>`: a `Tour`, `LowerBound` and `IsOptimal`. |

All take a `CancellationToken` as their last parameter. The options and the result types live in `Net.Code.Graph.Algorithms.Exact`.

## Limits

`ExactSearchOptions` has two limits, and both are off by default: without them a search runs until its answer is proved. `TimeLimit` stops the search after a time. How far it gets then depends on the machine, so two runs can give different answers. `MaxSteps` stops it after a number of steps, partial answers the search looked at, and gives the same answer on every run and every machine. With both, the first one reached counts.

A reached limit is not an error. Coloring and tours always return a valid answer, because the search starts from a heuristic one and only improves it. `IsOptimal` tells whether the answer is proved to be the best, and `LowerBound` how much better a better one could be: a tour of 105 km with a lower bound of 100 km is at most 5 % too long. The heuristic answer itself is computed whatever the limits are, so a call takes at least that long.

Cancelling the token is different: the call throws `OperationCanceledException` and returns nothing. Use a limit when you want the best answer in a given time, and the token when nobody needs the answer any more.

## The fewest colors

`MinimumColoring` starts from the better of two quick colorings, one of which is [`GreedyColoring`](MATCHING_AND_COLORING.md#coloring), and from a clique: vertices that are all adjacent need a color each, so a clique of four rules out three colors. Where the two numbers meet, there is nothing to search. Otherwise the search looks for a coloring with one color less, always deciding the vertex that has the fewest colors left (DSATUR), until it finds none. A graph with a self-loop has no coloring, and the method throws `InvalidOperationException`.

Timetables and similar conflict graphs often contain a clique as large as the number of colors they need, and are solved at once. Dense random graphs are the hard case: from a few dozen vertices on, expect to need a limit.

`Verify(graph)` checks the coloring and the clique. The claim is `Optimal` when the clique has as many vertices as there are colors. In the cycle of five exams above it is only `Feasible`: three colors are needed, but no three exams are all in conflict, and "I tried everything else" is not evidence a checker can repeat. [Checking results](CHECKING_RESULTS.md) explains the claims.

## Hamiltonian cycles

A Hamiltonian cycle passes through every vertex exactly once and returns to its start. `Status` is `Found`, `DoesNotExist` or `Undecided`; the last means that a limit stopped the search, and says nothing about the graph. On a directed graph the cycle follows the arrows.

An undirected graph that is not connected, that has a cut vertex, or that splits into two sides of different size has no Hamiltonian cycle, and the method says so without searching. A chessboard of 7 × 7 squares is such a case: a rook's round trip alternates between the colors, and there is one white square more, or one black. In all other cases the search extends a path vertex by vertex and turns back as soon as the vertices that are left can't all be visited.

A cycle uses no edge twice. A graph of one vertex therefore needs a self-loop, and an undirected graph of two vertices needs two edges between them. A graph without vertices has no Hamiltonian cycle.

## The shortest tour

`OptimalTravelingSalesmanTour` finds the shortest closed walk through every vertex of a connected undirected graph. Like [`ApproximateTravelingSalesmanTour`](TOURS_AND_PARTITIONS.md#traveling-salesman-tours), which gives the search its first answer, it follows shortest paths between vertices that are not adjacent, so the graph does not have to be complete and does not need a Hamiltonian cycle. `Tour` is the same `TourResult` the heuristic returns. Weights must be finite and non-negative.

The lower bound comes from spanning trees: a tour without one of its vertices is a spanning tree of the others, so no tour is shorter than the cheapest tree plus two edges for the vertex left out. Held and Karp showed how to raise that bound by putting a price on each vertex, and it is usually within a percent or so of the shortest tour. Two tours whose lengths differ by less than one part in 10⁹ count as equally short.

## In the command line

`graph run minimum-coloring`, `graph run hamiltonian-cycle` and `graph run optimal-tour` run the same searches on a file. They stop after 10 seconds unless `--time-limit` says otherwise, and `--max-steps` sets the other limit. `graph solve fewest-colors`, `graph solve hamiltonian-cycle` and `graph solve shortest-tour` ask the same questions by name. On the [city-routes.dot](graph-theory/dot/city-routes.dot) sample:

```bash
graph run hamiltonian-cycle --input city-routes.dot
graph run optimal-tour --input city-routes.dot --weight-key weight
```

The outputs name `status` or `optimal` first, so that a script can tell a proved answer from the best one so far.

## Complexity

All three take exponential time in the worst case. A step of the coloring search costs `O(V)` plus the degree of the vertex, a step of the Hamiltonian search `O(V + E)`, and a step of the tour search `O(V²)`. The coloring search needs memory for one number per vertex and color, and the tour search `O(V²)` for the distances and for every open branch.

## See also

- [Matching and coloring](MATCHING_AND_COLORING.md) and [Tours and partitions](TOURS_AND_PARTITIONS.md), the fast answers to the same questions
- [Cliques and vertex covers](CLIQUES.md), another hard problem
- [Graph theory: beyond the basics](graph-theory/beyond-the-basics.md)
