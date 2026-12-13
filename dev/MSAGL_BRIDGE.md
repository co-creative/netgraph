# MSAGL Bridge Boundary

This document captures the Phase `P14` package boundary for MSAGL integration.

## Decision

Use an adapter-based optional package (`Net.Code.Graph.Msagl`) rather than coupling the core package to MSAGL types.

## Why

1. Keeps `Net.Code.Graph` free of visualization-specific dependencies.
2. Allows integration to evolve independently of core algorithms/structures.
3. Keeps room for multiple adapter implementations (direct MSAGL, wrapped models, test doubles).

## Package Boundary

- Package: `Net.Code.Graph.Msagl`
- Core dependency: `Net.Code.Graph`
- Core package does not reference `Net.Code.Graph.Msagl`

## Prototype API

- Export adapter:
  - `IMsaglExportAdapter<TMsaglGraph>`
- Import adapter:
  - `IMsaglImportAdapter<TMsaglGraph>`
- Bridge entry points:
  - `MsaglBridge.ExportDirected(...)`
  - `MsaglBridge.ExportUndirected(...)`
  - `MsaglBridge.ImportDirected(...)`
  - `MsaglBridge.ImportUndirected(...)`
- Supporting types:
  - `MsaglExportOptions<TVertex, TEdge>`
  - `MsaglEdgeRecord`

## Current Scope

- Deterministic node/edge transfer by id.
- Optional node/edge labels during export.
- Directionality validation during import.
- Failure-path validation for malformed adapter payloads.

## Explicit Non-Goals (Current Boundary)

- No hard dependency on MSAGL assemblies yet.
- No styling/layout feature mapping yet.
- No GraphML-to-MSAGL direct converter in this phase.

## See Also

- [Graphviz DOT Interop](../docs/GRAPHVIZ.md)
- [GraphML Support](../docs/GRAPHML.md)
- [ADR 0002](decisions/0002-msagl-bridge-package-boundary.md)
