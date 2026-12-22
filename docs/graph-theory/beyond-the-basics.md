# Beyond the basics

The previous chapters covered the questions that most graph work starts with. This chapter is a short tour of the algorithm families that come next: connecting every vertex for the least cost, the most that can flow through a network, the most important vertices, all distances at once, walking every edge exactly once, and the problems for which no fast algorithm is known. Each section gives one example, and links to the reference page with the details.

## Spanning trees: connect everything for the least cost

Which links should a new fibre network lay so that every site is connected, at the lowest total cost? A spanning tree of a connected undirected graph is a subset of its edges that connects every vertex without forming a cycle; it always has `|V| − 1` edges. A minimum spanning tree is one whose total weight is as low as possible. Kruskal's algorithm adds edges from cheapest to most expensive, skipping any edge that would close a cycle; Prim's algorithm grows one tree outward from a start vertex, always adding the cheapest edge that reaches a new vertex. Both run in `O(|E| log |V|)` time. On a graph that is not connected, they return a minimum spanning forest: one tree per component.

The Spanning tree view below draws the cheapest set of connections that still links all eighteen cities.

```dot live view=tree height=440
graph CityRoutes {
  graph [label="Approximate train times between European cities, in hours"];

  Amsterdam -- Brussels [weight=2];
  Amsterdam -- Cologne [weight=3];
  Amsterdam -- Hamburg [weight=5];
  Brussels -- Paris [weight=1.5];
  Brussels -- Cologne [weight=2];
  Brussels -- London [weight=2];
  London -- Paris [weight=2.5];
  Paris -- Lyon [weight=2];
  Paris -- Strasbourg [weight=2];
  Lyon -- Marseille [weight=1.7];
  Lyon -- Geneva [weight=2];
  Strasbourg -- Frankfurt [weight=2];
  Strasbourg -- Zurich [weight=2.3];
  Cologne -- Frankfurt [weight=1];
  Frankfurt -- Munich [weight=3.3];
  Frankfurt -- Berlin [weight=4];
  Hamburg -- Berlin [weight=1.8];
  Hamburg -- Copenhagen [weight=4.7];
  Berlin -- Prague [weight=4.2];
  Munich -- Vienna [weight=4];
  Munich -- Zurich [weight=3.5];
  Prague -- Vienna [weight=4];
  Zurich -- Geneva [weight=2.7];
  Zurich -- Milan [weight=3.3];
  Geneva -- Milan [weight=4];
  Marseille -- Milan [weight=6.5];
}
```

```csharp
using Net.Code.Graph;

var sites = Graph.CreateUndirected<string, Cable>(
[
    new("HQ", "North", 4), new("HQ", "East", 1), new("East", "North", 2),
    new("North", "Lab", 5), new("East", "Lab", 8), new("Lab", "Depot", 3),
]);

var tree = sites.KruskalMinimumSpanningForest(cable => cable.Cost);
Console.WriteLine($"{tree.Edges.Count} cables, total cost {tree.TotalWeight}"); // 4 cables, total cost 11

record Cable(string Source, string Target, int Cost) : IEdge<string>;
```

```bash
graph run spanning-tree --input city-routes.dot
graph run spanning-tree --input city-routes.dot --algorithm prim --json
```

The command runs on the city network drawn above, [city-routes.dot](dot/city-routes.dot). Both algorithms keep 17 of its 26 connections, one fewer than the eighteen cities, for a total of 43.6 hours, and the output says `isSpanningTree: true` because one tree reaches every city. On a network that falls apart into several pieces, `componentCount` counts the pieces and the answer is a forest.

[Minimum spanning trees](../MINIMUM_SPANNING_TREES.md) covers both algorithms and their options.

## Flow: how much can get through

How many parcels per hour can travel from the warehouse to the store, when every road has a capacity? A flow network is a directed graph whose edges have capacities. The maximum flow from a source to a sink is the most that can travel through it per unit of time without exceeding any capacity, and the max-flow min-cut theorem says that it equals the total capacity of the cheapest set of edges whose removal disconnects the sink: the bottleneck. The Edmonds–Karp algorithm finds both in `O(|V| · |E|²)` time.

```csharp tab="C#"
using Net.Code.Graph;

var roads = Graph.CreateDirected<string, Road>(
[
    new("Warehouse", "A", 10), new("Warehouse", "B", 5), new("A", "B", 15),
    new("A", "Store", 4), new("B", "Store", 10),
]);

var flow = roads.EdmondsKarpMaxFlow("Warehouse", "Store", road => road.Capacity);
Console.WriteLine(flow.MaxFlow); // 14
Console.WriteLine(string.Join(", ", flow.MinCutEdges.Select(r => $"{r.Source}->{r.Target}").Order())); // A->Store, B->Store

record Road(string Source, string Target, double Capacity) : IEdge<string>;
```

```bash tab="Command line"
graph run max-flow --input flow-network.dot --source Warehouse --target Store
```

The same network is saved as [flow-network.dot](dot/flow-network.dot), with a `capacity` attribute on every road. The command prints `maxFlow: 14` and `cutEdges: A -> Store, B -> Store`: the two roads into the store are full, and together they carry 4 + 10 = 14 parcels per hour, so no other routing can deliver more. It also prints the flow on each road; the warehouse sends 9 parcels to `A` and 5 to `B`, and `A` passes 5 of its 9 on to `B`.

[Maximum flow and minimum cut](../MAX_FLOW_MIN_CUT.md) explains the result in detail.

## Ranking: which vertices matter most

Which pages of a site, or which accounts in a network, carry the most influence? PageRank scores a vertex by the scores of the vertices that point to it, divided among their outgoing edges, as if a random visitor followed links and occasionally jumped to a random page. Closeness centrality scores a vertex by how near it is to all others, and betweenness centrality by how many shortest paths pass through it. In the Influence view below, size and warmth follow PageRank: `Signup` and `Checkout` collect the flow of the whole site.

```dot live view=influence height=340
digraph Site {
  graph [label="Links between the pages of a web shop"];

  Landing -> Signup;
  Landing -> Docs;
  Landing -> Pricing;
  Docs -> Signup;
  Pricing -> Signup;
  Signup -> Checkout;
  Docs -> Checkout;
  Checkout -> Landing;
}
```

```csharp
using Net.Code.Graph;

var site = Graph.CreateDirected<string>(
[
    ("Landing", "Signup"), ("Landing", "Docs"), ("Landing", "Pricing"), ("Docs", "Signup"),
    ("Pricing", "Signup"), ("Signup", "Checkout"), ("Docs", "Checkout"), ("Checkout", "Landing"),
]);

var rank = site.PageRank();
Console.WriteLine(rank.Scores.MaxBy(pair => pair.Value).Key); // Checkout
```

`Checkout` ranks highest here: both `Signup` and `Docs` lead to it, and `Signup` itself collects three links. `Landing` follows close behind, because `Checkout` passes all its score back to it. `CentralityMetrics` computes closeness and betweenness in one call, and the `graph run pagerank` and `graph run centrality` commands do the same from a file.

## All pairs: the full distance table

How long does it take between every pair of depots, for a planning tool that needs the whole table? Running Dijkstra from every vertex works, but two algorithms compute the table directly. Floyd–Warshall considers every vertex in turn as a possible stop between every pair, in `O(|V|³)` time, which suits small or dense graphs. Johnson's algorithm reweights the edges so that none is negative, then runs Dijkstra from every vertex, which is faster on large sparse graphs. Both accept negative edges and report negative cycles.

```csharp
using Net.Code.Graph;

var depots = Graph.CreateDirected<string, Leg>(
[
    new("A", "B", 2), new("A", "C", 5), new("B", "C", 1), new("B", "D", 2), new("C", "D", 1),
]);

var table = depots.FloydWarshall(leg => leg.Hours);
Console.WriteLine(table.DistanceBetween("A", "D")); // 4
Console.WriteLine(string.Join(" -> ", table.PathBetween("A", "D")!)); // A -> B -> D

record Leg(string Source, string Target, int Hours) : IEdge<string>;
```

```bash
graph run all-pairs --input route-map.dot
```

The command prints the table for the route map of [Shortest paths](shortest-paths.md), [route-map.dot](dot/route-map.dot), one row per vertex. The row `from A: A=0, B=2, C=4, D=4, E=5, F=6` holds the distances from `A`; a vertex that a row leaves out cannot be reached, which is why the row of `F` holds only `F=0`. With `--json`, the table is a matrix with `null` for those pairs. The answer grows with the square of the number of vertices, so the command refuses graphs of more than 500 vertices unless `--max-vertices` allows more.

## Eulerian paths and coloring

Can an inspector walk every street of a district exactly once? An Eulerian trail uses every edge exactly once, and an Eulerian circuit also returns to its start. This question has a simple answer: a connected undirected graph has an Eulerian circuit when every vertex has even degree, and an Eulerian trail when exactly zero or two vertices have odd degree. Coloring assigns each vertex a color so that adjacent vertices differ, which schedules meetings that share attendees into different slots, or assigns frequencies to transmitters that would interfere.

```csharp
using Net.Code.Graph;

var streets = Graph.CreateUndirected<string>([("A", "B"), ("B", "C"), ("C", "A"), ("C", "D"), ("D", "A")]);

var walk = streets.EulerianTraversal();
Console.WriteLine($"{walk.HasEulerianPath}, {walk.HasEulerianCircuit}"); // True, False
Console.WriteLine(streets.GreedyColoring().ColorCount); // 3
```

`A` and `C` each have three streets, an odd number, so an inspector can walk every street once, but only from `A` to `C` or back. Greedy coloring is fast but not always optimal; finding the fewest colors is hard in general.

## Hard problems

Does the city network have a round trip that visits every city exactly once? No. Such a trip is a Hamiltonian cycle, and it sounds like the Eulerian circuit of the previous section with vertices instead of edges. But while counting degrees settles the Eulerian question, no quick test is known for this one. The same holds for the fewest colors and for the shortest tour: these problems are hard in a precise sense, called NP-hard, and every known algorithm can take a time that doubles with each vertex or so.

Hard in general does not mean hard on your graph. A search that abandons a partial answer as soon as it can't be completed often finishes at once. The library therefore runs such searches with a limit you choose: when time is up, you get the best answer so far and what is proved about a better one. A cycle of five vertices shows all three questions on a small graph.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Algorithms.Exact;

var ring = Graph.CreateUndirected<string>([("A", "B"), ("B", "C"), ("C", "D"), ("D", "E"), ("E", "A")]);
var limits = new ExactSearchOptions { TimeLimit = TimeSpan.FromSeconds(5) };

Console.WriteLine(ring.MinimumColoring(limits).ColorCount); // 3
Console.WriteLine(ring.HamiltonianCycle(limits).Status); // Found
Console.WriteLine(ring.OptimalTravelingSalesmanTour(_ => 1, limits).Tour.Cost); // 5
```

The `graph` tool answers the opening question on [city-routes.dot](dot/city-routes.dot):

```bash
graph run hamiltonian-cycle --input city-routes.dot
```

```text
inputDirected: false
status: none
```

The proof is short here: Copenhagen has a single connection, to Hamburg, so a trip that enters it has to go back the way it came. The shortest tour, which may pass a city twice, does exist: `graph run optimal-tour --input city-routes.dot --weight-key weight` finds one of 59.2 hours and proves that none is shorter, while the heuristic of `graph run tour` stops at 60.6 hours.

[Exact answers to hard problems](../EXACT_ANSWERS.md) describes the limits and the results. Deciding whether two graphs are the same up to renaming, graph isomorphism, is neither known to be hard in that sense nor known to be easy. On typical graphs a search with good pruning answers it quickly, and the library offers it as [isomorphism](../ISOMORPHISM.md), with a cancellation token for the rare input that takes long.

## Try it

Open the [city network with the spanning tree question](https://co-creative.github.io/netgraph/playground/?sample=city-routes&ask=tree) and lower the weight of `Marseille -- Milan` to 1. The tree drops `Zurich -- Milan` and takes the new cheap link instead: Milan now joins the tree through Marseille, and the total falls from 43.6 to 41.3 hours. Then try the [PageRank question on the social network](https://co-creative.github.io/netgraph/playground/?sample=social-network&ask=rank) and add a few friends for Erin: her score rises.
