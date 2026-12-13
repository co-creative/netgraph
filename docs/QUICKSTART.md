# Quickstart

This guide covers the most common `Net.Code.Graph` workflows with copy/paste-friendly examples.

For concept-first learning, use `docs/graph-theory/README.md`.  
For command-line usage, use `docs/GRAPH_CLI.md`.  
For the full docs map, use `docs/README.md`.

## Prerequisites

```bash
dotnet build
dotnet test
```

## 1. Create a graph and run breadth-first traversal

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<int>([(1, 2), (1, 3), (2, 4)]);

var bfs = graph.BreadthFirst(1);
// bfs == [1, 2, 3, 4]

var hops = graph.ShortestPath(1, 4);
// hops == [1, 2, 4]

var into4 = graph.InEdges(4);
// into4 == [(2, 4)]
```

Edges written as `(source, target)` tuples convert to `Edge<T>`. Every algorithm is an extension method in the `Net.Code.Graph` namespace, and the same methods are also grouped under `graph.Algorithms()` for discovery.

## 1b. Change a graph

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);

graph.RemoveEdge(("a", "c"));       // removes one a -> c edge; a and c stay
graph.RemoveVertex("b");            // removes b and every edge that touches it
graph.RemoveEdgeWhere(edge => edge.Source == "x"); // returns how many were removed

// graph.Vertices == ["a", "c"], graph.EdgeCount == 0
```

Removing is cheap: entries are marked and the graph compacts itself once, before the next read. Results computed before a removal keep their answers. Removing several vertices or edges at once with `RemoveVertexWhere` or `RemoveEdgeWhere` costs one pass.

## 2. Run shortest path (Dijkstra)

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

readonly record struct WeightedEdge(int Source, int Target, double Weight) : IEdge<int>;

var graph = Graph.CreateDirected<int, WeightedEdge>(
[
    new(1, 2, 1),
    new(2, 3, 2),
    new(1, 3, 10)
]);

var path = graph.ShortestPath(1, 3, edge => edge.Weight);
// path == [1, 2, 3], path.Cost == 3, path.Edges holds the two edges

var fromOne = graph.Dijkstra(1, edge => edge.Weight);
// fromOne.DistanceTo(3) == 3; null for vertices that cannot be reached
```

The cost type follows the weight selector: an `int` weight gives `int` distances, a `decimal` weight gives `decimal` distances. See [Shortest Paths](SHORTEST_PATHS.md).

## 2b. Search a graph you never build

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

See [Implicit Search](IMPLICIT_SEARCH.md).

## 3. Analyze graph structure

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<int>(
[
    new(1, 2),
    new(2, 3),
    new(4, 5)
]);

var components = graph.Algorithms().Structure().WeaklyConnectedComponents();
// components.ComponentCount == 2
```

## 4. Build a minimum spanning forest

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

readonly record struct WeightedUndirectedEdge(int Source, int Target, double Weight) : IEdge<int>;

var graph = Graph.CreateUndirected<int, WeightedUndirectedEdge>(
[
    new(1, 2, 1),
    new(2, 3, 2),
    new(1, 3, 5)
]);

var kruskal = graph.Algorithms().SpanningTrees().Kruskal(edge => edge.Weight);
var prim = graph.Algorithms().SpanningTrees().Prim(edge => edge.Weight);
```

## 5. Compute max-flow / min-cut

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

readonly record struct CapacityEdge(int Source, int Target, double Capacity) : IEdge<int>;

var graph = Graph.CreateDirected<int, CapacityEdge>(
[
    new(1, 2, 3),
    new(1, 3, 2),
    new(2, 4, 3),
    new(3, 4, 3)
]);

var flow = graph.Algorithms().Flow().EdmondsKarpMaxFlow(1, 4, edge => edge.Capacity);
// flow.MaxFlow == 5
```

## 6. Write/read GraphML

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Serialization.GraphMl;

var graph = Graph.CreateDirected<int>(
[
    new(1, 2),
    new(2, 3)
]);

var xml = GraphMlSerializer.WriteDirected(graph, value => value.ToString());
var roundTripped = GraphMlSerializer.ReadDirected(xml, int.Parse);
```

## 7. Write/read GraphML with data keys

```csharp
using System.Collections.Generic;
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Serialization.GraphMl;

readonly record struct Vertex(string Id, string Label);
readonly record struct LabeledEdge(Vertex Source, Vertex Target, string Kind) : IEdge<Vertex>;

var graph = Graph.CreateDirected<Vertex, LabeledEdge>(
[
    new(new Vertex("n1", "Start"), new Vertex("n2", "End"), "road")
]);

var xml = GraphMlSerializer.WriteDirected(
    graph,
    vertex => vertex.Id,
    new GraphMlWriteOptions<Vertex, LabeledEdge>
    {
        DataKeys =
        [
            new GraphMlDataKey("nodeLabel", GraphMlDataKeyTarget.Node, "label"),
            new GraphMlDataKey("edgeKind", GraphMlDataKeyTarget.Edge, "kind")
        ],
        VertexDataSelector = vertex => new Dictionary<string, string> { ["nodeLabel"] = vertex.Label },
        EdgeDataSelector = edge => new Dictionary<string, string> { ["edgeKind"] = edge.Kind }
    });

var read = GraphMlSerializer.ReadDirectedWithData<Vertex, LabeledEdge>(
    xml,
    (id, data) => new Vertex(id, data["nodeLabel"]),
    (source, target, data) => new LabeledEdge(source, target, data["edgeKind"]));
```

## 8. Export Graphviz DOT (optional package)

Requires `Net.Code.Graph.Graphviz`.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Graphviz;
using Net.Code.Graph.Structures;

var graph = Graph.CreateDirected<int>(
[
    new(1, 2),
    new(2, 3)
]);

var dot = DotSerializer.WriteDirected(
    graph,
    value => value.ToString(),
    new DotWriteOptions<int, Edge<int>>
    {
        GraphName = "Example",
        EdgeLabelSelector = edge => $"{edge.Source}->{edge.Target}"
    });
```

## 9. Use the MSAGL bridge boundary (optional package)

Requires `Net.Code.Graph.Msagl` and an adapter implementation.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Msagl;
using Net.Code.Graph.Structures;

var graph = Graph.CreateDirected<int>(
[
    new(1, 2),
    new(2, 3)
]);

var adapter = new MyMsaglAdapter();
var native = MsaglBridge.ExportDirected(graph, value => value.ToString(), adapter);

var imported = MsaglBridge.ImportDirected<MyMsaglGraph, int, Edge<int>>(
    native,
    adapter,
    int.Parse,
    (source, target) => new Edge<int>(source, target));
```

## 10. Run the `graph` CLI

Run from source:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/social-network.dot --json
```

Run as installed tool:

```bash
graph inspect --input sample.graphml --json
graph render --input sample.graphml --format svg --output sample.svg
graph run shortest-path --input weighted.graphml --source A --target C --algorithm dijkstra --json
```
