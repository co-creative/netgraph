## 1. Library (test first)

- [x] 1.1 `ExactSearchOptions` and the limits: `ExactSearchTests`
- [x] 1.2 `MinimumColoring`, its facade method and `Verify`: `ExactSearchTests` (brute-force oracle, known graphs, limits, cancellation, self-loop)
- [x] 1.3 `HamiltonianCycle`, directed and undirected: `ExactSearchTests` (brute-force oracle, known graphs, small sizes, limits)
- [x] 1.4 `OptimalTravelingSalesmanTour`: `ExactSearchTests` (brute-force oracle, circle, limits, invalid input)
- [x] 1.5 Public API baseline

## 2. Tool

- [x] 2.1 The three commands with text and JSON output, limits, errors and overlays: `CliExactSearchTests`
- [x] 2.2 `--verify` and `graph verify` for `minimum-coloring`; schemas and snapshots
- [x] 2.3 Catalogue questions and `PROBLEMS.md` rows

## 3. Documentation and finish

- [x] 3.1 `EXACT_ANSWERS.md` and navigation; the chapter on hard problems; tours, coloring, catalog, complexity, checking, tool and QuikGraph pages; release notes; roadmap
- [x] 3.2 `dotnet build` and `dotnet test` green
