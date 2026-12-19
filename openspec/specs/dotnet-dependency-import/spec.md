# dotnet-dependency-import Specification

## Purpose
TBD - created by archiving change add-graph-adapters. Update Purpose after archive.
## Requirements
### Requirement: Import a .NET solution
`graph import dotnet <path>` SHALL accept a `.sln`, `.slnx`, `.csproj`, `.fsproj` or `.vbproj` file. For a
solution it SHALL include every project the solution lists. For a project it SHALL include that project and, through
`ProjectReference` items, every project it reaches. Each project SHALL become a vertex named by its file name without
extension (or by its path relative to the input when two names collide), with the attributes `path` (relative to the
input, with forward slashes), `targetFrameworks`, `outputType`, `isPackable` and `isTest` (true when the project
references `Microsoft.NET.Test.Sdk` or sets `IsTestProject`). Each `ProjectReference` SHALL become a directed edge
from the referencing project to the referenced one, with `kind` `project`.

#### Scenario: This repository
- **WHEN** `graph import dotnet Net.Code.Graph.slnx` runs in this repository
- **THEN** the output contains an edge from `Net.Code.Graph.Tool` to `Net.Code.Graph`, and `Net.Code.Graph.UnitTests`
  has `isTest` true

#### Scenario: Build order
- **WHEN** the imported graph is piped to `graph solve order --input - --json`
- **THEN** `result.order` lists each project before the projects it references, because edges point from the
  referencing project to the referenced one, and the order read backwards is a valid build order

### Requirement: Package references
With `--packages`, every `PackageReference` SHALL add a vertex named after the package id, with `kind` `package` and a
`version` attribute, and an edge from the project with `kind` `package` and the `version`. The version SHALL come from
the item's `Version` attribute or metadata, or else from a `PackageVersion` item in the nearest
`Directory.Packages.props`, or else be `unknown`.

#### Scenario: Central package version
- **WHEN** a project references `System.CommandLine` without a version and `Directory.Packages.props` sets 3.0.0
- **THEN** the edge to `System.CommandLine` has `version` `3.0.0`

### Requirement: Output and limits
The command SHALL write DOT by default, `--to graphml|gml|json|edge-list` otherwise, to stdout or to `--output`.
With `--json` it SHALL return the counts, the graph text, and `warnings`. It SHALL read the files as XML without
running MSBuild. Properties set inside conditions, imports other than `Directory.Packages.props`, and
`$(Property)` values it can't resolve from the project and `Directory.Build.props` SHALL be reported as warnings
naming the file and element, and never silently guessed. A missing referenced project SHALL be a warning, and its
vertex SHALL get `missing` true.

#### Scenario: Unresolved property
- **WHEN** a `ProjectReference` path contains `$(SharedRoot)` that no props file defines
- **THEN** the reference is kept as a vertex with `missing` true and a warning names the project file and the property

