# Graphviz DOT Interop

`Net.Code.Graph.Graphviz` is an optional package focused on Graphviz DOT export.

## Package Boundary

The package boundary is one-way: `Net.Code.Graph.Graphviz` depends on `Net.Code.Graph`, and `Net.Code.Graph` does not depend back on the Graphviz package.

## Supported API

The primary API consists of `DotSerializer.WriteDirected(...)`, `DotSerializer.WriteUndirected(...)`, and `DotWriteOptions<TVertex, TEdge>`.

## Example

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Graphviz;

var graph = Graph.FromEdges(
    new Edge<int>(1, 2),
    new Edge<int>(2, 3));

var dot = DotSerializer.WriteDirected(
    graph,
    value => value.ToString(),
    new DotWriteOptions<int, Edge<int>>
    {
        GraphName = "Routes",
        EdgeLabelSelector = edge => $"{edge.Source}->{edge.Target}"
    });

Console.WriteLine(dot.StartsWith("digraph")); // True
```

## Output Rules

Directed graphs emit `digraph` and `->`, while undirected graphs emit `graph` and `--`. Vertex ids are quoted and must be non-empty and unique. Attributes are emitted deterministically in ordinal key order, and labels can be supplied through selectors in `DotWriteOptions`.

## Failure Behavior

Blank or duplicate vertex ids raise `ArgumentException`, and invalid attribute payloads (blank key or null value) also raise `ArgumentException`.

## See Also

- [Graph CLI](GRAPH_CLI.md)
- [GraphML Support](GRAPHML.md)
