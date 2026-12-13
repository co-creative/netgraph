# 0002: MSAGL Bridge Package Boundary

Superseded by [ADR 0011](0011-msagl-layout-package.md): the package now depends on MSAGL and the adapter interfaces are gone.

## Context

Phase `P14.3` requires an MSAGL bridge prototype.

The core package (`Net.Code.Graph`) should remain focused on structures, algorithms, and serialization primitives, while visualization integrations are optional ecosystem features.

## Decision

Implement MSAGL integration as a separate package (`Net.Code.Graph.Msagl`) using adapter contracts:

- `IMsaglExportAdapter<TMsaglGraph>`
- `IMsaglImportAdapter<TMsaglGraph>`
- `MsaglBridge` static entry points for export/import

Do not introduce a direct compile-time dependency on MSAGL assemblies in this phase.

## Consequences

Positive:

- Preserves a clean core dependency graph.
- Allows integration package evolution without core package churn.
- Keeps testability high via fake adapters.

Tradeoff:

- Users must provide adapters until a first-party concrete MSAGL adapter is added.
