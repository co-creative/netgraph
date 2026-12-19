## Why

An agent that gets "find the cheapest route that copes with refunds as negative costs" has to know which algorithm
fits, check its preconditions, run it and say why it chose it. Today that knowledge exists in three places, none of
them machine-readable:
- `docs/PROBLEMS.md`, a prose table of 31 problems;
- the playground's 13 hard-coded "ask" questions;
- the agent's own memory of graph theory.

Agents pick the wrong algorithm in predictable ways: Dijkstra on negative weights, a greedy matching when a maximum
one was asked for, a topological sort on a graph with cycles. The tool already measures the facts that decide this,
such as weights, direction and acyclicity. Turning that into a deterministic recommendation with reasons gives the
agent the right algorithm and gives the human a sentence they can check.

The tool will not parse natural language. The calling agent is the language model. The tool's job is a precise
catalogue and deterministic choices.

## What Changes

- **Question catalogue:** `docs/questions.json` lists each graph question (`shortest-path`, `order`, `cycles`,
  `components`, `bipartite`, `matching`, `max-flow`, `spanning-tree`, `critical-points`, `rank`, `communities`,
  `coloring`, `tour`, `all-pairs`, and so on). Each entry has a title, the practical problems it answers, its inputs,
  the graph kinds it applies to, the candidate `run` commands, the docs pages and the playground ask key. It is
  embedded in the tool and the playground and published on the site.
- **`graph questions [--json]`:** lists the catalogue.
- **`graph solve <question> --input <file> [question inputs]`:**
  - measures the facts that matter for the question (direction, size, weighted, negative weights, acyclic, bipartite,
    heuristic attribute present);
  - chooses the algorithm by fixed rules and explains why, including the rejected candidates and the reason for each;
  - runs it and verifies the result when a checker exists;
  - returns facts, choice, rejected candidates, result, verification and links (the equivalent `graph run` command
    line, the docs page, the playground link when the input is a sample).

  `--explain-only` stops after the choice.
- **`docs/PROBLEMS.md` stays the human page**, and a test keeps it in step with the catalogue: every catalogue entry
  appears in a row, and every row's playground link uses an ask key from the catalogue.
- **Playground:** its question list takes keys and titles from the catalogue, and shows the "why this algorithm"
  sentence next to the answer.

**Public library API:** unchanged (the catalogue and the advisor are internal to the tool and playground). **CLI:**
two new commands, `questions` and `solve`. **Docs/site:** `docs/questions.json` published, a section on `solve` in
`GRAPH_CLI.md`, and a short pointer from `PROBLEMS.md`. **Playground:** catalogue-driven list and a reason line.
**Non-breaking.**

**QuikGraph divergence:** none.

**Non-goals:** natural-language understanding; calling a language model; choosing between heuristics by
benchmarking at runtime; a public library API for algorithm selection (it may follow once the rules have settled).

## Capabilities

### New Capabilities

- `problem-catalog`: the question catalogue, its consistency with `PROBLEMS.md` and the playground, and `graph questions`.
- `algorithm-advice`: fact measurement, selection rules, explanations and `graph solve`.

### Modified Capabilities

(none)

## Impact

- New `docs/questions.json` (data, published), embedded by `src/Net.Code.Graph.Tool` and
  `src/Net.Code.Graph.Playground` the same way the playground embeds `docs/graph-theory/dot/*.dot`.
- `src/Net.Code.Graph.Tool`: `Catalog/` (catalogue model and loader, `GraphFacts`, `AlgorithmAdvisor`), the
  `questions` and `solve` commands, payloads and schemas.
- `src/Net.Code.Graph.Playground`: `Analyses` reads keys and titles from the catalogue and shows the advisor's reason.
  The advisor source file is linked into the playground so both use one implementation.
- Docs: `GRAPH_CLI.md`, `PROBLEMS.md` intro, `docs/site.json` (publish `questions.json`), release notes.

## Order

Depends on `add-cli-json-contract`. It uses `add-result-certificates` (verification in `solve`) and
`add-cli-algorithm-coverage` (flow, MST, matching and all-pairs candidates). Questions whose command doesn't exist yet
are listed without a runnable candidate until it does.
