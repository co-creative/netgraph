# Graphviz DOT Interop

`Net.Code.Graph.Graphviz` is an optional package focused on Graphviz DOT export.

## Package Boundary

- Package: `Net.Code.Graph.Graphviz`
- Core dependency: `Net.Code.Graph`
- No dependency from `Net.Code.Graph` back to Graphviz package.

## Supported API

- `DotSerializer.WriteDirected(...)`
- `DotSerializer.WriteUndirected(...)`
- `DotWriteOptions<TVertex, TEdge>`

## Example

```csharp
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
```

## Output Rules

- Directed graphs use `digraph` and `->`.
- Undirected graphs use `graph` and `--`.
- Vertex ids are quoted and must be non-empty and unique.
- Attributes are emitted deterministically (ordinal key order).
- Labels can be supplied via selectors in `DotWriteOptions`.

## Failure Behavior

- Blank/duplicate vertex ids: `ArgumentException`.
- Invalid attribute payloads (blank key / null value): `ArgumentException`.
