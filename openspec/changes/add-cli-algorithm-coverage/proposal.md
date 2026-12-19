## Why

An agent that works through the `graph` tool (or, later, its MCP server) can only use what the tool exposes. Several
first-wave algorithms with strong certificates are library-only today: maximum flow and minimum cut, minimum
spanning trees, maximum bipartite matching (Hopcroft–Karp) and all-pairs shortest paths. These are the answers that
benefit most from verification, and from being one command away. An agent shouldn't have to write and compile a C#
program to get a min cut.

## What Changes

- `graph run max-flow --input <file> --source <s> --target <t> [--capacity-key capacity]`: the flow value, the
  flow per edge, and the minimum cut (both sides and the cut edges).
- `graph run spanning-tree --input <file> [--algorithm kruskal|prim] [--weight-key weight]`: the forest edges,
  the total weight, the number of components, and whether the forest is a single tree.
- `graph run bipartite-matching --input <file> [--left-key <attribute>]`: a maximum matching (Hopcroft–Karp)
  with its König vertex cover. Without `--left-key`, the sides come from the bipartition test, and a graph that is
  not bipartite is an algorithm error whose hint names the odd cycle.
- `graph run all-pairs --input <file> [--algorithm floyd-warshall|johnson] [--weight-key weight] [--max-vertices 500]`:
  the distance matrix (vertices in order, `null` for unreachable), or the negative cycle. Inputs above
  `--max-vertices` are a usage error, because the output is quadratic.
- Every new command supports `--json` (versioned, with a schema) and `--verify`.
- `maximal-matching` keeps its meaning (greedy). Its row in `GRAPH_CLI.md` points to `bipartite-matching` for a
  maximum matching.

**Public API:** unchanged. **CLI:** four new `run` subcommands. **Docs:** `GRAPH_CLI.md`, the algorithm pages and
the graph-theory chapters on flows, trees and matchings get CLI walkthroughs, and `docs/PROBLEMS.md` gets the
corresponding rows. **Playground:** no change (it already has `tree` and `matching`). **Non-breaking.**

**QuikGraph divergence:** none (CLI only).

**Non-goals:** assignment (Hungarian) in the CLI, because it takes a cost matrix and not a graph file (a possible
follow-up with a CSV matrix input); minimum-cost flow; streaming the all-pairs matrix.

## Capabilities

### New Capabilities

- `cli-algorithm-commands`: the four new `run` commands, their options, output and limits.

### Modified Capabilities

(none)

## Impact

- `src/Net.Code.Graph.Tool`: four commands (a new partial `GraphCli.Flows.cs` and additions to `Trees`), payload
  records and schemas, `--verify` wiring.
- Docs: `GRAPH_CLI.md`, `ALGORITHMS.md`, graph-theory chapters (flows, spanning trees, matchings) with versioned DOT
  inputs, `PROBLEMS.md`, release notes.
- Performance: all-pairs is O(V³) (Floyd–Warshall) or O(V·E log V) (Johnson), with O(V²) output, so the default cap
  of 500 vertices protects agents from huge outputs.

## Order

Depends on `add-cli-json-contract` (payloads and schemas) and `add-result-certificates` (`--verify`, König cover,
bipartition, negative-cycle witness).
