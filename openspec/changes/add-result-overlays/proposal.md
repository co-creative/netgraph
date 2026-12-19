## Why

In the agent-and-human workflow the agent does the work and the human checks it. A certificate makes the check sound,
and a picture makes it fast. Today the graph viewer shows only its own precomputed lenses (components, PageRank,
cut vertices, layers, spanning tree, colors, communities) and the route from one vertex to another. Nobody can show it
a specific result: the path the agent found, the min cut behind a flow value, the cycle that blocks a build order, or
the edge where a verification failed. So the human ends up reading JSON.

## What Changes

- **Overlays in the library:** `GraphViewOptions.Overlays` takes a list of `GraphOverlay<TVertex, TEdge>`. An overlay
  has a name, a kind (`Path`, `Cycle`, `Cut`, `Partition`, `Highlight`), the vertices and edges it marks, optional
  groups (for partitions), optional per-vertex labels (for example distances or potentials), and an optional
  verification status. Factory methods build overlays from results: `GraphOverlay.FromPath`, `FromCycle`,
  `FromMaxFlow` (min cut and the two sides), `FromPartition` (components, bipartition, communities),
  `FromSpanningForest`, and `FromVerification` (marks the vertices and edges named in violations).
- **Viewer:** each overlay is a lens in the view picker, drawn over the graph with the existing styling and listed in
  the legend with its labels. A verified overlay shows a "verified: optimal" (or feasible, or witnessed) badge, and a
  failed one shows the violations, highlighted. The deep link `#view=overlay:<name>` opens an overlay.
- **CLI:**
  - `graph view --input <file> --overlay <result.json>` reads a JSON payload written by `graph run` or `graph solve`
    and turns it into an overlay. `--overlay -` reads it from stdin. `--overlay` can be repeated.
  - `graph view --highlight A,B,A->B` marks vertices and edges by hand, without running an algorithm first.
  - `--view` on `graph run` and `graph solve` opens the viewer with the result as an overlay, in one step.
  - The live view (`--live`) supports overlays too.
- **Docs:** a "Checking a result visually" section in `VISUALIZATION.md`, and an example in `CHECKING_RESULTS.md`.

**Public API:** additive in `Net.Code.Graph.Visualization` (`GraphOverlay`, `GraphOverlayKind`,
`GraphOverlayVerification`, `GraphOverlayViolation`, `Overlays` option).
**CLI:** `--overlay` on `view`, `--view` on `run` and `solve`. **Site:** the docs' ```dot live blocks are unchanged.
**Playground:** no change in this change (it highlights its own answers already). **Non-breaking.**

**QuikGraph divergence:** none (QuikGraph has no viewer).

**Non-goals:** editing graphs in the viewer; overlays in the playground; animation of algorithm steps (a separate
idea); image export of overlays beyond what `render` already does.

## Capabilities

### New Capabilities

- `result-overlays`: the overlay model and factories, how the viewer shows overlays and verification, and the CLI
  options that produce overlays from result payloads.

### Modified Capabilities

(none)

## Impact

- `src/Net.Code.Graph.Visualization`: `GraphOverlay.cs`, `GraphViewOptions.Overlays`, `ViewModel` and
  `ViewModelBuilder` carry overlays (vertex and edge indices, never labels, so duplicates stay unambiguous),
  `Assets/viewer.html` lens, legend, badge and deep link.
- `src/Net.Code.Graph.Tool`: payload-to-overlay mapping for each `run` and `solve` payload kind; `--overlay` and
  `--view` options.
- Docs: `VISUALIZATION.md`, `CHECKING_RESULTS.md`, `GRAPH_CLI.md`, release notes.
- Size: an overlay adds O(marked vertices + edges) to the page's embedded model.

## Order

Depends on `add-cli-json-contract` (versioned payloads and edge references), `add-result-certificates`
(`VerificationResult`, the `certificate` payload field) and `add-problem-catalog` (`solve`, which gets `--view`).
