# Quickstart

Each section below builds a graph and runs the algorithms you will use most, starting from an empty console project. Every example is a complete program you can paste into a console app that references `Net.Code.Graph` ([Install](INSTALL.md) shows how).

The [playground](https://co-creative.github.io/netgraph/playground/) runs the same library in your browser and writes the C# for every question it answers. If graphs are new to you, start with the [graph theory course](graph-theory/README.md) instead.

## Build a graph and walk it

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<int>([(1, 2), (1, 3), (2, 4)]);

var order = graph.BreadthFirst(1);
// order == [1, 2, 3, 4]

var hops = graph.ShortestPath(1, 4);
// hops == [1, 2, 4], hops.Cost == 2

var into4 = graph.InEdges(4);
// into4 == [(2, 4)]
```

Edges written as `(source, target)` tuples convert to `Edge<T>`. Every algorithm is an extension method in the `Net.Code.Graph` namespace, and the same methods are also grouped under `graph.Algorithms()` for discovery in IntelliSense. Vertices can be any non-null type. Two vertices are the same when their type's equality says so, so numbers, strings, records and record structs work as they are; a class without value equality is compared by reference, unless you give the graph a comparer. [Modeling a graph](graph-theory/modeling-a-graph.md) explains how to choose.

## Change a graph

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);

graph.RemoveEdge(("a", "c"));       // removes one a -> c edge; a and c stay
graph.RemoveVertex("b");            // removes b and every edge that touches it
graph.RemoveEdgeWhere(edge => edge.Source == "x"); // returns how many were removed

// graph.Vertices == ["a", "c"], graph.EdgeCount == 0
```

A removal marks entries, and the graph compacts itself once before the next read ([How graphs work](GRAPH_MODEL.md#changing-a-graph) explains why). Results computed before a removal keep their answers. Removing several vertices or edges at once with `RemoveVertexWhere` or `RemoveEdgeWhere` costs one pass.

## Find the cheapest route

Give the edges a weight by declaring your own edge type, then pass a selector that reads it:

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<int, WeightedEdge>(
[
    new(1, 2, 1),
    new(2, 3, 2),
    new(1, 3, 10),
]);

var path = graph.ShortestPath(1, 3, edge => edge.Weight);
// path == [1, 2, 3], path.Cost == 3, path.Edges holds the two edges

var fromOne = graph.Dijkstra(1, edge => edge.Weight);
// fromOne.DistanceTo(3) == 3; null for vertices that cannot be reached

readonly record struct WeightedEdge(int Source, int Target, double Weight) : IEdge<int>;
```

The cost type follows the weight selector: an `int` weight gives `int` distances and a `decimal` weight gives `decimal` distances. Negative weights need Bellman-Ford, which also reports negative cycles. [Shortest paths](SHORTEST_PATHS.md) covers every algorithm, and the [shortest paths chapter](graph-theory/shortest-paths.md) shows them on a live graph.

## Search a graph you never build

Some graphs are too large to build, or are only defined by a rule: the moves of a puzzle, the cells of a grid. Search them by giving a start, a function that lists the neighbors of a state and a goal:

```csharp
using Net.Code.Graph;

// Fewest knight moves from a1 to h8 on a chessboard.
(int, int)[] jumps = [(1, 2), (2, 1), (2, -1), (1, -2), (-1, -2), (-2, -1), (-2, 1), (-1, 2)];

var result = Search.BreadthFirst(
    (0, 0),
    square => jumps
        .Select(j => (square.Item1 + j.Item1, square.Item2 + j.Item2))
        .Where(s => s.Item1 is >= 0 and < 8 && s.Item2 is >= 0 and < 8),
    square => square == (7, 7));
// result.Cost == 6
```

[Implicit search](IMPLICIT_SEARCH.md) adds Dijkstra and A* over generated graphs.

## Analyze structure

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (4, 5)]);

var components = graph.WeaklyConnectedComponents();
// components.ComponentCount == 2

var order = graph.TopologicalSort();
// order.HasCycle == false, order.Order == [1, 4, 2, 5, 3] or another valid order
```

Undirected graphs add cut vertices and bridges, the single points of failure of a network. [Structure](STRUCTURE_ANALYSIS.md) lists every method, and the [weak points chapter](graph-theory/weak-points-and-matchings.md) shows them in a live graph.

## Build a minimum spanning forest

```csharp
using Net.Code.Graph;

var graph = Graph.CreateUndirected<int, WeightedUndirectedEdge>(
[
    new(1, 2, 1),
    new(2, 3, 2),
    new(1, 3, 5),
]);

var kruskal = graph.KruskalMinimumSpanningForest(edge => edge.Weight);
var prim = graph.PrimMinimumSpanningForest(edge => edge.Weight);
// kruskal.TotalWeight == 3, kruskal.Edges holds 1 -- 2 and 2 -- 3

readonly record struct WeightedUndirectedEdge(int Source, int Target, double Weight) : IEdge<int>;
```

See [Minimum spanning trees](MINIMUM_SPANNING_TREES.md).

## Compute a maximum flow

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<int, CapacityEdge>(
[
    new(1, 2, 3),
    new(1, 3, 2),
    new(2, 4, 3),
    new(3, 4, 3),
]);

var flow = graph.EdmondsKarpMaxFlow(1, 4, edge => edge.Capacity);
// flow.MaxFlow == 5

readonly record struct CapacityEdge(int Source, int Target, double Capacity) : IEdge<int>;
```

See [Maximum flow and minimum cut](MAX_FLOW_MIN_CUT.md).

## Read and write GraphML

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Serialization.GraphMl;

var graph = Graph.CreateDirected<int>([(1, 2), (2, 3)]);

var xml = GraphMlSerializer.WriteDirected(graph, value => value.ToString());
var roundTripped = GraphMlSerializer.ReadDirected(xml, int.Parse);
```

GraphML can also carry data on vertices and edges, such as labels and weights:

```csharp
using System.Collections.Generic;
using Net.Code.Graph;
using Net.Code.Graph.Serialization.GraphMl;

var graph = Graph.CreateDirected<Vertex, LabeledEdge>(
[
    new(new Vertex("n1", "Start"), new Vertex("n2", "End"), "road"),
]);

var xml = GraphMlSerializer.WriteDirected(
    graph,
    vertex => vertex.Id,
    new GraphMlWriteOptions<Vertex, LabeledEdge>
    {
        DataKeys =
        [
            new GraphMlDataKey("nodeLabel", GraphMlDataKeyTarget.Node, "label"),
            new GraphMlDataKey("edgeKind", GraphMlDataKeyTarget.Edge, "kind"),
        ],
        VertexDataSelector = vertex => new Dictionary<string, string> { ["nodeLabel"] = vertex.Label },
        EdgeDataSelector = edge => new Dictionary<string, string> { ["edgeKind"] = edge.Kind },
    });

var read = GraphMlSerializer.ReadDirectedWithData<Vertex, LabeledEdge>(
    xml,
    (id, data) => new Vertex(id, data["nodeLabel"]),
    (source, target, data) => new LabeledEdge(source, target, data["edgeKind"]));

readonly record struct Vertex(string Id, string Label);
readonly record struct LabeledEdge(Vertex Source, Vertex Target, string Kind) : IEdge<Vertex>;
```

See [GraphML](GRAPHML.md) for the supported subset.

## Write Graphviz DOT

`DotSerializer` writes DOT, the input language of Graphviz:

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Serialization.Dot;

var graph = Graph.CreateDirected<int>([(1, 2), (2, 3)]);

var dot = DotSerializer.WriteDirected(
    graph,
    value => value.ToString(),
    new DotWriteOptions<int, Edge<int>>
    {
        GraphName = "Example",
        EdgeLabelSelector = edge => $"{edge.Source}->{edge.Target}",
    });
```

See [Graphviz DOT](GRAPHVIZ.md), and [Reading and writing files](FILES.md) to read DOT, GML, JSON Graph Format and edge lists.

## Show a graph

The optional `Net.Code.Graph.Visualization` package writes the interactive graph view that the playground and `graph view` use, as one self-contained HTML file:

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Visualization;

var roads = Graph.CreateDirected<string, Road>(
[
    new("depot", "north", 4),
    new("depot", "east", 2),
    new("east", "north", 1),
]);

GraphView.Save(roads, "roads.html", new GraphViewOptions<string, Road>
{
    Title = "Delivery network",
    EdgeWeight = road => road.Km,
});

record Road(string Source, string Target, int Km) : IEdge<string>;
```

[Interactive graph view](VISUALIZATION.md) describes what the page can do.

## Use the graph tool

The `graph` tool runs the same algorithms on GraphML, DOT, GML and JSON Graph Format files and edge lists. Download [route-map.dot](graph-theory/dot/route-map.dot), a small graph of weighted routes, and try:

```bash
graph inspect --input route-map.dot
graph run shortest-path --input route-map.dot --source A --target F
graph view route-map.dot
```

The second command prints the cheapest route, `A -> B -> D -> E -> F`, with a cost of 6; the third opens the graph as an interactive page.

## Where to go next

[How graphs work](GRAPH_MODEL.md) explains the graph types, the [algorithm catalog](ALGORITHMS.md) lists every algorithm on one page, and [The graph command](CLI.md) lists every command of the tool. If graphs are new to you, start with the [graph theory course](graph-theory/README.md).
