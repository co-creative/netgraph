## 1. Model

- [x] 1.1 Tests: overlay validation (unique names, unknown vertex or edge), factories from each result type
  (`GraphOverlayTests`); implement `GraphOverlay`, `GraphOverlayKind` and `GraphViewOptions.Overlays`
- [x] 1.2 Tests: the view model carries overlays as indices, labels and verification (`ViewModelOverlayTests`);
  implement in `ViewModelBuilder`

## 2. Viewer

- [ ] 2.1 `viewer.html`: overlay lenses, legend, badge, violations, `#view=overlay:<name>`; tests on the emitted
  model and fragment handling (`GraphViewOverlayPageTests`); manual check in both renderers and the live view
  - Code and tests are done (commit "feat(viewer): overlay views…"). The manual browser check is still open: the
    browser automation refused `file://` pages and blocked `http://127.0.0.1` by policy, so neither the written pages
    nor the live view could be opened.

## 3. CLI

- [x] 3.1 Tests: payload-to-overlay mapping for every supported `run` and `solve` payload, and an unsupported payload
  error (`CliOverlayMappingTests`); implement
- [x] 3.2 Tests: `view --overlay <file|->`, repeated; `view --highlight` with vertices, edges and unknown items; `run --view`, `solve --view` with `--no-open --output`
  (`CliViewOverlayTests`); implement

## 4. Docs and finish

- [x] 4.1 `VISUALIZATION.md` section with a runnable C# example, `CHECKING_RESULTS.md` example, `GRAPH_CLI.md`,
  release notes, `docs/ROADMAP.md` drops the viewer sentence
- [x] 4.2 `dotnet build` and `dotnet test` green
