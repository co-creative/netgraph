# GraphML Support

This document defines the currently supported GraphML subset.

## Supported API

- `GraphMlSerializer.WriteDirected(...)`
- `GraphMlSerializer.WriteUndirected(...)`
- `GraphMlSerializer.ReadDirected<TVertex>(...)`
- `GraphMlSerializer.ReadUndirected<TVertex>(...)`

## Supported GraphML Subset

- Root element: `<graphml xmlns="http://graphml.graphdrawing.org/xmlns">`
- Exactly one `<graph>` element
- `<graph edgedefault="directed">` for directed reads/writes
- `<graph edgedefault="undirected">` for undirected reads/writes
- `<node id="...">`
- `<edge source="..." target="...">`

Writer output includes generated edge ids (`e0`, `e1`, ...).

## Reader Rules

- XML must be well-formed.
- Node ids are required and must be unique.
- Edge `source` and `target` attributes are required.
- Edge endpoints must reference existing node ids.
- `vertexFactory` must return non-null vertex values.

## Unsupported Features (Current MVP)

- Multiple `<graph>` elements in one document.
- Hyperedges (`<hyperedge>`)
- Ports/endpoints (`<port>`, `<endpoint>`)
- Any GraphML structures outside the subset above.

Unsupported inputs fail with `NotSupportedException`.
Malformed subset inputs fail with `FormatException`.
