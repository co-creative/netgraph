# Net.Code.Graph

A graph library for modern .NET. You describe a graph in a few lines and ask it questions in one call. This file is the README shown on nuget.org for every Net.Code.Graph package; the [repository](https://github.com/jhgbrt/graph) has the full documentation.

| Package | What it adds |
|---|---|
| `Net.Code.Graph` | Graphs, algorithms and implicit search |
| `Net.Code.Graph.Graphviz` | Graphviz DOT output |
| `Net.Code.Graph.Msagl` | A bridge to MSAGL layout graphs |
| `Net.Code.Graph.Visualization` | Interactive, self-contained HTML views of a graph |
| `Net.Code.Graph.Tool` | The `graph` command-line tool |

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

var roads = Graph.CreateDirected<string, Road>(
[
    new("depot", "north", 4),
    new("depot", "east", 2),
    new("east", "north", 1),
    new("north", "harbour", 5),
]);

var route = roads.ShortestPath("depot", "harbour", road => road.Km);
// depot -> east -> north -> harbour (cost 8)

record Road(string Source, string Target, int Km) : IEdge<string>;
```

Every algorithm is an extension method that `using Net.Code.Graph;` brings into scope. Weights can be any numeric type, and their type decides the type of the answer. Graphs you never build can be searched too, with `Search.BreadthFirst`, `Search.Dijkstra` and `Search.AStar` over a neighbour function.

## See your graph

The `graph` tool opens any GraphML, DOT or GML file as an interactive page with `graph view services.dot`. From code, `GraphView.ToHtml(graph)` in `Net.Code.Graph.Visualization` produces the same page. See [Visualization](https://github.com/jhgbrt/graph/blob/master/docs/VISUALIZATION.md).

![Route between two services in graph view](https://raw.githubusercontent.com/jhgbrt/graph/master/docs/images/graph-view-route.png)

## Documentation

- [Quickstart](https://github.com/jhgbrt/graph/blob/master/docs/QUICKSTART.md)
- [Documentation index](https://github.com/jhgbrt/graph/blob/master/docs/README.md)
- [Performance](https://github.com/jhgbrt/graph/blob/master/docs/PERFORMANCE.md), with the BenchmarkDotNet reports behind every number
- [Graph CLI](https://github.com/jhgbrt/graph/blob/master/docs/GRAPH_CLI.md)

Net.Code.Graph is 0.x alpha software: the API can still change between versions, and every change in behaviour is recorded in [`docs/decisions/`](https://github.com/jhgbrt/graph/tree/master/docs/decisions).
