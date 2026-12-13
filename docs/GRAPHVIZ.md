# Graphviz DOT

`DotSerializer`, in the namespace `Net.Code.Graph.Serialization.Dot`, writes a graph as DOT, the text format of [Graphviz](https://graphviz.org/). Graphviz turns DOT into a drawing, and many other tools read it too. To read DOT, use `GraphReader`, described in [Reading and writing files](FILES.md); the `graph` tool draws SVG and PNG with Graphviz in one step (`graph render`).

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Serialization.Dot;

var graph = Graph.CreateDirected<string, Route>([new("Brussels", "Paris", 264), new("Paris", "Lyon", 465)]);

var dot = DotSerializer.WriteDirected(
    graph,
    city => city,
    new DotWriteOptions<string, Route>
    {
        GraphName = "Routes",
        EdgeLabelSelector = route => $"{route.Km} km",
    });

Console.WriteLine(dot.Split('\n')[0]); // digraph "Routes" {

record Route(string Source, string Target, int Km) : IEdge<string>;
```

## Methods

| Method | Does |
|---|---|
| `DotSerializer.WriteDirected(graph, vertexId, options)` | Writes a directed graph as a `digraph` with `->` edges. |
| `DotSerializer.WriteUndirected(graph, vertexId, options)` | Writes an undirected graph as a `graph` with `--` edges. |

`vertexId` turns a vertex into its DOT id. `options` is optional; a `DotWriteOptions<TVertex, TEdge>` sets:

| Option | Meaning |
|---|---|
| `GraphName` | The name of the graph. Default: `G`. |
| `GraphAttributes` | Attributes of the graph, such as `rankdir`. |
| `VertexLabelSelector`, `EdgeLabelSelector` | The label of each vertex and edge. |
| `VertexAttributesSelector`, `EdgeAttributesSelector` | Any other attributes of each vertex and edge, such as `color` or `shape`. |

## Behavior

Ids and values are quoted, so they can contain spaces and punctuation; a quote in a value is written as `\"`, and other backslashes are kept, so that escape sequences such as `\n` in a label keep their Graphviz meaning. Attributes are written in ordinal order of their names, so the same graph always gives the same text. Vertices are told apart by the graph's vertex comparer. Vertex ids must be non-empty and unique, and attribute names non-empty with non-null values; otherwise the methods throw `ArgumentException`.

## See also

- [Reading and writing files](FILES.md), which reads DOT
- [The graph tool](GRAPH_CLI.md), which reads DOT and draws it
- [GraphML](GRAPHML.md), for exchanging graphs with data
