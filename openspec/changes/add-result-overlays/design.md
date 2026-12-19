## Context

`Net.Code.Graph.Visualization` produces a self-contained HTML page (`GraphView.ToHtml`/`Save`) or serves it live
(`GraphViewServer`). `ViewModelBuilder` indexes the graph, precomputes analyses into an internal `ViewModel.Analysis`,
and embeds the JSON in `Assets/viewer.html`. The page has lenses and a deep link
`#view=<lens>&from=<label>&to=<label>`. The public options are Title, VertexLabel, EdgeWeight, RouteVertexLimit
and Renderer.

## Goals / Non-Goals

**Goals:** show any result or certificate on the graph it came from; a one-command path from the CLI; a small,
typed public API.

**Non-Goals:** playground overlays; animation; editing.

## Decisions

### Overlays reference indices in the model
The builder maps overlay vertices and edges to the indices it already assigns. The page never matches by label, so
duplicate labels and parallel edges stay unambiguous. Edges in an overlay are matched by reference equality with the
graph's edges, which is the library's own identity. Payload overlays from the CLI use the edge references' `index`
(the edge's position in the input file), so parallel edges stay distinct. Fields from 1.0 that carry only endpoints
mark every edge between the pair, and this limitation is documented.

### Factories live with the overlay type
`GraphOverlay.FromMaxFlow(result)` and the others sit next to the model, so the visualization package depends on
result types from the core package, which it already references. No result type learns about visualization.

### Payload mapping in the tool, not the package
The package knows result types, and the tool knows JSON payloads. The mapping from `command` to overlay (path →
`Path`, cycle and negative cycle → `Cycle`, min cut → `Cut`, components, bipartition and communities → `Partition`,
forest → `Highlight`, verification violations → `Highlight`) lives in the tool, one function per payload record, and
reuses the source-generated payload types. When a payload has a `certificate`, the overlay uses it (for example
distances as vertex labels, the cut sides as groups).

### Verification shown, not recomputed
The page shows the verification it is given. Re-running checkers in JavaScript would duplicate them. The CLI's
`--view` passes the verification the command already computed.

Size and cost: the overlay data is O(marked elements). Lens rendering reuses the existing highlight path in
`viewer.html`, so there are no new layout passes.

### Hand-written highlights (decided)
`graph view --highlight A,B,C` marks vertices, and edges written `A->B` (directed) or `A--B` (undirected), as a
`Highlight` overlay named `highlight`. It is repeatable, and each use becomes its own overlay (`highlight-2`, …). It
reuses the payload overlay path, so it costs one parser, and it lets a person or an agent point at something without
running an algorithm first.

### Implementation decisions (measured)
- **Edge identity.** "Reference equality" holds for edge classes only. `Edge<TVertex>` and other edge structs match by
  equality, so an overlay that names a struct edge marks every equal edge of the graph (equal parallel structs cannot
  be told apart, which is the library's own identity for them).
- **Verification shape.** `VerificationResult` and `CertificateViolation` have internal constructors, and the tool's
  `path-cost` violation kind has no `CertificateViolationKind`. So an overlay carries its own
  `GraphOverlayVerification<TVertex, TEdge>` (claim and violations with message, vertices and edges), built from a
  library result with `GraphOverlayVerification.From` or from a payload's `verification` with its constructor. No
  core API changes. The badge shows only for a valid verdict; an invalid one (an `unverifiable` isomorphism result
  included) shows its violations.
- **Paths and cycles given as vertices.** The page builder, not the factories, adds the edges: a `Path` or `Cycle`
  overlay with vertices and no edges marks every edge joining consecutive vertices (either way round in an undirected
  graph), and for a cycle the last vertex to the first. The endpoints of marked edges are always marked. This serves
  `FromCycle(vertices)` and every 1.0 payload field that names vertices only.
- **Cost labels.** `GraphPath` holds the total cost only, so `FromPath` takes an optional edge cost: with it every
  vertex is labelled with the cost so far; without it the source is labelled 0 and the target with the total.
- **Opening view.** A page with overlays opens on the first overlay unless the fragment names a view; the fragment
  then always carries `view` (also `view=structure`), so a link to the plain view stays a link to it.

## Risks / Trade-offs

- [Public API growth in the visualization package] → one type, one enum, one option and six factories, reviewed
  against `0008-conventions-for-1.0.md`.
- [Payload mapping breaks when payloads gain fields] → the mapping reads only documented fields, and tests use the
  committed schemas' examples.
- [Large overlays on WebGL graphs] → the overlay marks only what it names, and the WebGL renderer already dims
  unmarked elements.

## Migration Plan

Additive.

## Open Questions

(none)
