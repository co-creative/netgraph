# Quickstart

This guide shows the most common workflows with `Net.Code.Graph`.
If you want a concept-first learning path, start with `docs/graph-theory/README.md`.
For a consolidated docs map, see `docs/README.md`.

## 1. Create a graph and run traversal

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Structures;

var graph = Graph.FromEdges(
    new Edge<int>(1, 2),
    new Edge<int>(1, 3),
    new Edge<int>(2, 4));

var bfs = graph.Algorithms().Traversal().BreadthFirst(1);
// bfs.VisitOrder == [1, 2, 3, 4]
```

## 2. Shortest path with Dijkstra

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

var graph = Graph.CreateDirected<int, WeightedEdge>();
graph.AddEdge(new WeightedEdge(1, 2, 1));
graph.AddEdge(new WeightedEdge(2, 3, 2));
graph.AddEdge(new WeightedEdge(1, 3, 10));

var paths = graph.Algorithms().ShortestPath().Dijkstra(1, edge => edge.Weight);
paths.TryGetPath(3, out var path); // path == [1, 2, 3]

sealed class WeightedEdge(int source, int target, double weight) : IEdge<int>
{
    public int Source { get; } = source;
    public int Target { get; } = target;
    public double Weight { get; } = weight;
}
```

## 3. Structural analysis

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Structures;

var graph = Graph.FromEdges(
    new Edge<int>(1, 2),
    new Edge<int>(2, 3),
    new Edge<int>(4, 5));

var components = graph.Algorithms().Structure().WeaklyConnectedComponents();
// components.ComponentCount == 2
```

## 4. Minimum spanning forest (Kruskal)

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.SpanningTrees;

var graph = Graph.CreateUndirected<int, WeightedUndirectedEdge>();
graph.AddEdge(new WeightedUndirectedEdge(1, 2, 1));
graph.AddEdge(new WeightedUndirectedEdge(2, 3, 2));
graph.AddEdge(new WeightedUndirectedEdge(1, 3, 5));

var mst = graph.KruskalMinimumSpanningForest(edge => edge.Weight);
// mst.TotalWeight == 3

readonly record struct WeightedUndirectedEdge(int Source, int Target, double Weight) : IEdge<int>;
```

## 5. GraphML write/read

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Serialization.GraphMl;
using Net.Code.Graph.Structures;

var graph = Graph.FromEdges(
    new Edge<int>(1, 2),
    new Edge<int>(2, 3));

var xml = GraphMlSerializer.WriteDirected(graph, value => value.ToString());
var roundTripped = GraphMlSerializer.ReadDirected(xml, int.Parse);
```

## 5b. GraphML data keys and metadata-aware read

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Serialization.GraphMl;

var graph = Graph.CreateDirected<Vertex, LabeledEdge>();
graph.AddEdge(new LabeledEdge(new Vertex("n1", "Start"), new Vertex("n2", "End"), "road"));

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

readonly record struct Vertex(string Id, string Label);

sealed class LabeledEdge(Vertex source, Vertex target, string kind) : IEdge<Vertex>
{
    public Vertex Source { get; } = source;
    public Vertex Target { get; } = target;
    public string Kind { get; } = kind;
}
```

## 6. DAG shortest paths

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

var graph = Graph.CreateDirected<int, WeightedEdge>();
graph.AddEdge(new WeightedEdge(1, 2, 2));
graph.AddEdge(new WeightedEdge(1, 3, 5));
graph.AddEdge(new WeightedEdge(2, 3, -1));
graph.AddEdge(new WeightedEdge(3, 4, 2));

var result = graph.Algorithms().ShortestPath().DagShortestPaths(1, edge => edge.Weight);
// result.GetDistance(4) == 3

sealed class WeightedEdge(int source, int target, double weight) : IEdge<int>
{
    public int Source { get; } = source;
    public int Target { get; } = target;
    public double Weight { get; } = weight;
}
```

## 7. Maximum flow / minimum cut

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

var graph = Graph.CreateDirected<int, CapacityEdge>();
graph.AddEdge(new CapacityEdge(1, 2, 3));
graph.AddEdge(new CapacityEdge(1, 3, 2));
graph.AddEdge(new CapacityEdge(2, 4, 3));
graph.AddEdge(new CapacityEdge(3, 4, 3));

var flow = graph.Algorithms().Flow().EdmondsKarpMaxFlow(1, 4, edge => edge.Capacity);
// flow.MaxFlow == 5

sealed class CapacityEdge(int source, int target, double capacity) : IEdge<int>
{
    public int Source { get; } = source;
    public int Target { get; } = target;
    public double Capacity { get; } = capacity;
}
```

## 8. Graphviz DOT export (optional package)

Requires `Net.Code.Graph.Graphviz`.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Graphviz;
using Net.Code.Graph.Structures;

var graph = Graph.FromEdges(
    new Edge<int>(1, 2),
    new Edge<int>(2, 3));

var dot = DotSerializer.WriteDirected(
    graph,
    value => value.ToString(),
    new DotWriteOptions<int, Edge<int>>
    {
        GraphName = "Example",
        EdgeLabelSelector = edge => $"{edge.Source}->{edge.Target}"
    });
```

## 9. MSAGL bridge boundary (optional package)

Requires `Net.Code.Graph.Msagl` and an adapter implementation.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Msagl;
using Net.Code.Graph.Structures;

var graph = Graph.FromEdges(
    new Edge<int>(1, 2),
    new Edge<int>(2, 3));

var adapter = new MyMsaglAdapter();
var native = MsaglBridge.ExportDirected(graph, value => value.ToString(), adapter);

var imported = MsaglBridge.ImportDirected<MyMsaglGraph, int, Edge<int>>(
    native,
    adapter,
    int.Parse,
    (source, target) => new Edge<int>(source, target));
```

## 10. Graph CLI workflows (optional tool package)

Requires `Net.Code.Graph.Tool` and Graphviz (`dot`) for SVG/PNG output.
Input formats supported by the CLI are GraphML, DOT, and GML.

```bash
graph inspect --input sample.graphml --json
graph render --input sample.graphml --format svg --output sample.svg
graph run shortest-path --input weighted.graphml --source A --target C --algorithm dijkstra --json
```
