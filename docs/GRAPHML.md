# GraphML Support

This document defines the supported GraphML surface for `Net.Code.Graph`.

## Supported API

- `GraphMlSerializer.WriteDirected(...)`
- `GraphMlSerializer.WriteUndirected(...)`
- `GraphMlSerializer.WriteDirected(..., GraphMlWriteOptions<,>)`
- `GraphMlSerializer.WriteUndirected(..., GraphMlWriteOptions<,>)`
- `GraphMlSerializer.ReadDirected<TVertex>(...)`
- `GraphMlSerializer.ReadUndirected<TVertex>(...)`
- `GraphMlSerializer.ReadDirectedWithData<TVertex, TEdge>(...)`
- `GraphMlSerializer.ReadUndirectedWithData<TVertex, TEdge>(...)`

Supporting types:

- `GraphMlDataKey`
- `GraphMlDataKeyTarget`
- `GraphMlWriteOptions<TVertex, TEdge>`
- `GraphMlReadResult<TGraph>`

## Supported GraphML Subset

- Root element: `<graphml xmlns="http://graphml.graphdrawing.org/xmlns">`
- Exactly one `<graph>` element
- `<graph edgedefault="directed">` for directed reads/writes
- `<graph edgedefault="undirected">` for undirected reads/writes
- `<node id="...">`
- `<edge source="..." target="...">`
- `<key id="..." for="graph|node|edge|all" attr.name="..." attr.type="..." />`
- `<data key="...">value</data>` on graph/node/edge elements

Writer output includes generated edge ids (`e0`, `e1`, ...).

## Writer Rules

- Vertex ids must be non-empty and unique.
- Data keys must be declared (`GraphMlWriteOptions.DataKeys`) before they are referenced by `GraphData`, `VertexDataSelector`, or `EdgeDataSelector`.
- Data key target usage is validated (`Graph`, `Node`, `Edge`, or `All`).

Invalid writer inputs fail with `ArgumentException`.

## Reader Rules

- XML must be well-formed.
- Node ids are required and must be unique.
- Edge `source` and `target` attributes are required.
- Edge endpoints must reference existing node ids.
- `vertexFactory` and `edgeFactory` must return non-null values.
- `<data key="...">` must reference declared keys.
- Data key target usage must match the element target.

Invalid subset inputs fail with `FormatException`.

## Unsupported Features

- Multiple `<graph>` elements in one document.
- Hyperedges (`<hyperedge>`)
- Ports/endpoints (`<port>`, `<endpoint>`)
- GraphML key targets outside `graph|node|edge|all`.
- Any GraphML structures outside the subset above.

Unsupported inputs fail with `NotSupportedException`.
