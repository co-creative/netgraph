# `graph` Console Tool Plan

## Purpose
Define an implementation plan for a first-party .NET console tool named `graph` that helps users visualize and transform graph data, with GraphML as the primary input.

## Scope
1. Deliver a `dotnet` CLI tool project in this repository.
2. Support GraphML-driven visualization and conversion workflows.
3. Keep behavior deterministic and script-friendly (stable output and exit codes).

## Non-Goals (Initial Version)
1. No interactive GUI.
2. No layout engine implementation in core library.
3. No broad importer set beyond GraphML and DOT in the first slice.

## Command Surface (MVP)
1. `graph render`
   - Input: GraphML file.
   - Output: DOT, SVG, or PNG.
   - Behavior:
     - Reads GraphML via `Net.Code.Graph` serializer.
     - Emits DOT via `Net.Code.Graph.Graphviz`.
     - For `svg`/`png`, shells out to local Graphviz `dot` executable.
2. `graph convert`
   - Input: GraphML or DOT.
   - Output: GraphML or DOT.
   - Behavior:
     - GraphML -> DOT supported in MVP.
     - DOT -> GraphML deferred unless a robust parser is added.
3. `graph inspect`
   - Input: GraphML.
   - Output: Summary counts (`vertices`, `edges`, `isDirected`) in text or JSON.

## UX and Reliability Rules
1. Deterministic output ordering for generated DOT and JSON.
2. Clear, non-zero exit codes for validation and runtime failures.
3. Error messages include actionable remediation (missing file, malformed GraphML, missing `dot` binary).
4. Cross-platform path handling for Windows/Linux/macOS.

## Technical Design
1. Project structure
   - New project: `src/Net.Code.Graph.Tool`.
   - Framework: `net10.0`.
   - Package type: executable + `PackAsTool=true` for `dotnet tool` support.
2. Dependencies
   - Reference `Net.Code.Graph`.
   - Reference `Net.Code.Graph.Graphviz`.
   - Use `System.CommandLine` for parsing and help output.
3. Internal modules
   - `Commands/RenderCommand.cs`
   - `Commands/ConvertCommand.cs`
   - `Commands/InspectCommand.cs`
   - `Infrastructure/ProcessRunner.cs` (Graphviz invocation)
   - `Infrastructure/JsonOutput.cs`
4. Validation model
   - Command-level options validation before file I/O.
   - Graph parsing validation with explicit exception mapping.
5. Testability
   - Abstract process execution behind interface for `dot` invocation tests.
   - Snapshot-like string tests for DOT/text output.
   - JSON output contract tests.

## Pragmatic TDD Execution Plan
1. Slice 1: scaffold tool + help output + root command tests.
2. Slice 2: `inspect` command with text and JSON output.
3. Slice 3: `render` GraphML -> DOT.
4. Slice 4: `render` GraphML -> SVG/PNG via `dot`.
5. Slice 5: `convert` GraphML -> DOT command.
6. Slice 6: packaging/docs/CI smoke checks.

Each slice follows:
1. Write failing tests.
2. Implement minimum code to pass.
3. Refactor with tests green.
4. Run `dotnet build` and `dotnet test`.
5. Commit.
6. Execute `/compact`.

## Acceptance Criteria
1. Tool is invokable as `graph` after local `dotnet tool install --local`.
2. `graph inspect sample.graphml --json` returns valid deterministic JSON.
3. `graph render sample.graphml --format dot` generates deterministic DOT.
4. `graph render sample.graphml --format svg` works when Graphviz is installed and returns clear error when not.
5. Command docs include copy/paste examples and expected outputs.

## Risks and Mitigations
1. Risk: Graphviz binary not installed.
   - Mitigation: preflight detection + clear install guidance.
2. Risk: DOT import complexity.
   - Mitigation: keep MVP conversion one-way (GraphML -> DOT), track reverse conversion separately.
3. Risk: CLI API churn.
   - Mitigation: freeze command names/options in tests before broader rollout.

## Future Extensions
1. `graph convert` DOT -> GraphML with parser integration.
2. Additional import/export formats (`gexf`, `json`).
3. Layout option presets and style templates.
