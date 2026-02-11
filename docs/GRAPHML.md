# GraphML Support

This document defines the supported GraphML surface for `Net.Code.Graph`.

## Supported API

Supported serializer entry points are `GraphMlSerializer.WriteDirected(...)`, `GraphMlSerializer.WriteUndirected(...)`, `GraphMlSerializer.WriteDirected(..., GraphMlWriteOptions<,>)`, `GraphMlSerializer.WriteUndirected(..., GraphMlWriteOptions<,>)`, `GraphMlSerializer.ReadDirected<TVertex>(...)`, `GraphMlSerializer.ReadUndirected<TVertex>(...)`, `GraphMlSerializer.ReadDirectedWithData<TVertex, TEdge>(...)`, and `GraphMlSerializer.ReadUndirectedWithData<TVertex, TEdge>(...)`.

Supporting types:

Supporting types are `GraphMlDataKey`, `GraphMlDataKeyTarget`, `GraphMlWriteOptions<TVertex, TEdge>`, and `GraphMlReadResult<TGraph>`.

## Supported GraphML Subset

The supported subset requires root element `<graphml xmlns="http://graphml.graphdrawing.org/xmlns">` with exactly one `<graph>` element, using `<graph edgedefault="directed">` for directed reads/writes or `<graph edgedefault="undirected">` for undirected reads/writes. Nodes and edges are represented by `<node id="...">` and `<edge source="..." target="...">`. Data keys are declared via `<key id="..." for="graph|node|edge|all" attr.name="..." attr.type="..." />`, and `<data key="...">value</data>` is supported on graph/node/edge elements.

Writer output includes generated edge ids (`e0`, `e1`, ...).

## Writer Rules

Vertex ids must be non-empty and unique. Data keys must be declared (`GraphMlWriteOptions.DataKeys`) before they are referenced by `GraphData`, `VertexDataSelector`, or `EdgeDataSelector`. Data-key target usage is validated (`Graph`, `Node`, `Edge`, or `All`).

Invalid writer inputs fail with `ArgumentException`.

## Reader Rules

XML must be well-formed. Node ids are required and unique; edge `source` and `target` attributes are required and must reference existing node ids. `vertexFactory` and `edgeFactory` must return non-null values. `<data key="...">` must reference declared keys, and data-key target usage must match the containing element target.

Invalid subset inputs fail with `FormatException`.

## Unsupported Features

Unsupported features include multiple `<graph>` elements in one document, hyperedges (`<hyperedge>`), ports/endpoints (`<port>`, `<endpoint>`), GraphML key targets outside `graph|node|edge|all`, and any structures outside the supported subset above.

Unsupported inputs fail with `NotSupportedException`.

## See Also

- [Graph CLI](GRAPH_CLI.md)
- [Graphviz DOT Interop](GRAPHVIZ.md)
- [Graph Theory Introduction](graph-theory/README.md)
