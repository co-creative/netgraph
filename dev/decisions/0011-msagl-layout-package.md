# ADR 0011: MSAGL layout package

## Context

ADR 0002 kept `Net.Code.Graph.Msagl` free of MSAGL assemblies: it defined adapter interfaces that callers had to implement themselves, so the package could not lay out a graph on its own and was never published. The roadmap promised a package that hands a graph to Microsoft Automatic Graph Layout (MSAGL) and reads the layout back.

MSAGL is published on NuGet as `AutomaticGraphLayout` (core layout and routing, netstandard2.0, latest 1.1.12 from July 2021) and `AutomaticGraphLayout.Drawing` (the drawing model of MSAGL's viewers and `SvgGraphWriter`). The packages carry no license metadata; the source repository, microsoft/automatic-graph-layout, is MIT licensed.

## Decision

`Net.Code.Graph.Msagl` depends on `AutomaticGraphLayout` 1.1.12 directly and replaces the adapter interfaces, which were never released.

- **Scenario first.** `graph.ComputeLayout(options, cancellationToken)` works on directed and undirected graphs and returns an immutable `GraphLayout<TVertex, TEdge>`: one `VertexLayout` (center, size, label) per vertex in graph order, one `EdgeLayout` per edge in graph order, and the size of the drawing. Edges are matched to routes by position, because equal value-type edges (parallel record structs) cannot be told apart by lookup.
- **Coordinates.** The result uses screen coordinates: y grows down and the drawing starts at (0, 0). MSAGL uses y-up coordinates centered anywhere; the package flips and translates once when reading back.
- **Routes as cubic Béziers.** MSAGL routes mix line segments, cubic Béziers and elliptic arcs (rounded corners, self-loops). Every route is converted to cubic Bézier pieces: lines and Béziers exactly, other segments by cubic Hermite pieces of at most an eighth of a turn. One drawing primitive then draws any route.
- **Options.** `MsaglLayoutOptions<TVertex>` chooses the algorithm (layered/Sugiyama, multidimensional scaling, MSAGL's fast incremental force-directed layout), the direction of a layered layout (through Sugiyama's plane transformation), the edge routing, labels, vertex sizes and a seed. Sizes default to a box that fits the label.
- **Expert access.** `ToGeometryGraph` builds the MSAGL `GeometryGraph` with vertices and edges as `UserData`, `CreateLayoutSettings` gives the MSAGL settings the options stand for, and `ReadLayout` reads any laid-out geometry graph back.
- **SVG.** `GraphLayout.ToSvg()` is a small writer of our own, with invariant-culture numbers, rather than `Drawing.SvgGraphWriter`: that would add the Drawing dependency and its own coordinate handling for one method.
- **No drawing-graph export.** There is no conversion to `Microsoft.Msagl.Drawing.Graph` (QuikGraph.MSAGL's `ToMsaglGraph`). Applications that use MSAGL's WinForms or WPF viewer let the viewer lay out the graph; one can be added later without a break.
- **Cancellation.** The `CancellationToken` sets MSAGL's `CancelToken`. MSAGL throws `OperationCanceledException`, wrapped in an `AggregateException` when MDS or the force-directed layout computes in parallel; both become `OperationCanceledException` with the caller's token.

## Determinism

Measured on 1.1.12: vertex positions are the same on every run for all three algorithms, and so are routes from the layered spline router, straight lines and rectilinear routing. MSAGL's general spline router (`EdgeRoutingMode.Spline` with any algorithm, and `SugiyamaSplines` with MDS or the force-directed layout) routes the same graph differently from run to run in one process, by up to about 40 units on a 40-vertex graph; MSAGL has no setting that changes this. Therefore `MsaglEdgeRouting.Automatic` means Sugiyama splines for the layered layout and straight lines for the other two, and the documentation states that only `Splines` is not repeatable. The layered layout's randomized ordering is seeded (`RandomSeedForOrdering`, default 1); `Seed` sets it, following ADR 0008. MDS and the force-directed layout take no seed. Tests check repeatability within a process and relations between coordinates, never exact coordinates, because MSAGL computes in floating point.

## Consequences

The package is published with the other libraries. It brings a 1.6 MB assembly from a package that has not been updated since 2021; if MSAGL ships a new version, the determinism measurements above must be repeated. The `graph` tool uses the package for `graph render --layout msagl`, which writes SVG without Graphviz, and grows by about 0.6 MB compressed. This ADR supersedes ADR 0002.
