# Net.Code.Graph

A graph library for .NET 11. You describe a graph in a few lines and ask it questions in one call. This file is the README shown on nuget.org for every Net.Code.Graph package; the [repository](https://github.com/co-creative/netgraph) has the full documentation.

| Package | What it adds |
|---|---|
| `Net.Code.Graph` | Graphs, algorithms, implicit search, and GraphML, DOT, GML, JSON Graph Format and edge-list files |
| `Net.Code.Graph.Visualization` | Interactive, self-contained HTML views of a graph |
| `Net.Code.Graph.Msagl` | Layouts computed by Microsoft Automatic Graph Layout (MSAGL), and SVG drawings of them |
| `Net.Code.Graph.Tool` | The `graph` command-line tool |

```csharp
using Net.Code.Graph;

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

Every algorithm is an extension method that `using Net.Code.Graph;` brings into scope. Shortest paths and spanning trees take weights of any numeric type, such as `int`, `double` or `decimal`, and answer in that type; flow and distance measurements use `double`. Graphs you never build can be searched too, with `Search.BreadthFirst`, `Search.Dijkstra` and `Search.AStar` over a neighbour function.

## See your graph

The `graph` tool opens any GraphML, DOT, GML or JSON Graph Format file, or an edge list, as an interactive page with `graph view services.dot`. From code, `GraphView.ToHtml(graph)` in `Net.Code.Graph.Visualization` produces the same page. To draw a graph yourself, `graph.ComputeLayout()` in `Net.Code.Graph.Msagl` returns the position of every vertex and the route of every edge, and `ToSvg()` turns it into a picture. See [Visualization](https://github.com/co-creative/netgraph/blob/master/docs/VISUALIZATION.md) and [Layout with MSAGL](https://github.com/co-creative/netgraph/blob/master/docs/MSAGL.md).

![Route between two services in graph view](https://raw.githubusercontent.com/co-creative/netgraph/master/docs/images/graph-view-route.png)

## For coding agents

A coding agent can answer graph questions by running the `graph` tool with `--json`, which prints one versioned JavaScript Object Notation (JSON) object with a published schema, and an error with a hint when a command fails. [Using Net.Code.Graph with coding agents](https://co-creative.github.io/netgraph/AI_AGENTS.html) explains the contract and offers a skill file, and [llms.txt](https://co-creative.github.io/netgraph/llms.txt) lists every documentation page as plain Markdown.

## Documentation

- [Quickstart](https://github.com/co-creative/netgraph/blob/master/docs/QUICKSTART.md)
- [Documentation index](https://github.com/co-creative/netgraph/blob/master/docs/README.md)
- [Performance](https://github.com/co-creative/netgraph/blob/master/docs/PERFORMANCE.md), with the BenchmarkDotNet reports behind every number
- [Graph CLI](https://github.com/co-creative/netgraph/blob/master/docs/GRAPH_CLI.md)

Net.Code.Graph follows semantic versioning from 1.0.0 on: breaking changes to the public API come only with a new major version. The [release notes](https://co-creative.github.io/netgraph/RELEASE_NOTES.html) list what each version changes.
