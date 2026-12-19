# result-overlays Specification

## Purpose
TBD - created by archiving change add-result-overlays. Update Purpose after archive.
## Requirements
### Requirement: Overlay model
`GraphOverlay<TVertex, TEdge>` SHALL hold a non-empty `Name`, a `Kind` (`Path`, `Cycle`, `Cut`, `Partition`,
`Highlight`), read-only `Vertices` and `Edges`, optional `Groups` (lists of vertices, for `Partition`), optional
`VertexLabels` (vertex to text), and an optional `Verification` (a `GraphOverlayVerification`: a claim and
violations with a message, vertices and edges, built from a `VerificationResult` or directly). Edges SHALL match the
graph's edges by reference for edge classes and by equality for edge structs. A `Path` or `Cycle` overlay given as
vertices only SHALL mark the edges that join consecutive vertices (and, for a cycle, the last to the first), and the
endpoints of marked edges SHALL be marked. `GraphViewOptions.Overlays`
SHALL accept a list of overlays with unique names. A duplicate name or a vertex or edge not in the viewed graph SHALL
raise `ArgumentException` from `GraphView.ToHtml`, `Save` or `GraphViewServer.Start`.

#### Scenario: Unknown vertex
- **WHEN** an overlay marks a vertex that the viewed graph doesn't contain
- **THEN** `GraphView.ToHtml` throws `ArgumentException` naming the overlay and the vertex

### Requirement: Factories from results
`GraphOverlay` SHALL provide `FromPath` (a `GraphPath`, kind `Path`, with the cost at each vertex as a label when an
edge cost is given, and otherwise 0 at the source and the path's cost at the target),
`FromCycle` (an ordered vertex or edge list, kind `Cycle`), `FromMaxFlow` (kind `Cut`: the cut edges, with the source
side and sink side as groups), `FromPartition` (any list of vertex groups, kind `Partition`), `FromSpanningForest`
(kind `Highlight`) and `FromVerification` (kind `Highlight`, marking every vertex and edge named in a violation, and
carrying the verification).

#### Scenario: Min cut overlay
- **WHEN** `GraphOverlay.FromMaxFlow("cut", result)` is built from a max-flow result
- **THEN** its `Edges` are the result's `MinCutEdges` and its `Groups` are the source and sink partitions

### Requirement: Viewer shows overlays
The viewer SHALL list each overlay as a lens in its view picker, show the marked vertices and edges over the dimmed
graph, show groups in distinct colors and vertex labels next to their vertices, and describe the overlay in the
legend. With a verification it SHALL show a badge with the claim when valid, or the violation messages when invalid.
The URL fragment `#view=overlay:<name>` SHALL open that overlay. Overlays SHALL work with both renderers and in the
live view.

#### Scenario: Deep link
- **WHEN** a page with an overlay named `path` is opened with `#view=overlay:path`
- **THEN** the viewer shows the `path` overlay

#### Scenario: Failed verification
- **WHEN** an overlay carries an invalid verification with one violated edge
- **THEN** the viewer highlights that edge and shows the violation message instead of a badge

### Requirement: Overlays from result payloads
`graph view --input <file> --overlay <payload>` SHALL read a JSON payload produced by `graph run` or `graph solve`
(it must have `schemaVersion` 1 and a `command` that has a mapping), convert it to an overlay named after the command
(for a `solve` payload, the `run` command it ran; a repeated name gets `-2`, `-3`), and include its `verification`
when present. A payload that names a vertex or edge the graph doesn't have SHALL be a usage error. `--overlay -` SHALL read the payload from stdin, and `--overlay` MAY be
given more than once. A payload without a mapping SHALL be a usage error that lists the supported commands.

#### Scenario: Pipe a result into the viewer
- **WHEN** `graph run shortest-path --input g.dot --source A --target F --verify --json | graph view --input g.dot --overlay - --no-open --output v.html` runs
- **THEN** `v.html` contains an overlay named `shortest-path` that marks the path, with a verified badge

### Requirement: Hand-written highlights
`graph view --highlight <items>` SHALL accept a comma-separated list of vertex names and edges written `a->b` or
`a--b`, and SHALL add a `Highlight` overlay marking them. It MAY be repeated, and each use SHALL be its own overlay
(`highlight`, `highlight-2`, …). An unknown vertex or edge SHALL be a usage error naming it.

#### Scenario: Point at a path by hand
- **WHEN** `graph view --input g.dot --highlight "A->B,B->F" --no-open --output v.html` runs
- **THEN** `v.html` has an overlay `highlight` marking the edges A→B and B→F and their endpoints

### Requirement: One-step view
`--view` on `graph run` and `graph solve` SHALL run the command and then open the viewer on the same input with the
result as an overlay (and its verification when `--verify` or `solve` produced one), selected on open. It SHALL accept
the `view` command's `--output`, `--no-open` and `--live` options, which are usage errors without `--view`. With
`--json`, standard output SHALL hold only the command's payload, and the view's lines SHALL go to standard error.

#### Scenario: Solve and look
- **WHEN** `graph solve order --input deps.dot --view --no-open --output v.html` runs on a cyclic graph
- **THEN** `v.html` opens on an overlay of kind `Cycle` that marks the cycle, with a witnessed badge

