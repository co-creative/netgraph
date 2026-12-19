## Context

`docs/PROBLEMS.md` maps 31 practical problems to graph questions, algorithms and links, and 12 rows link to the
playground. The playground's `Analyses` class hard-codes 13 ask keys (path, routes, bfs, dfs, order, components,
cycles, weak, tree, matching, rank, coloring, communities). The playground already embeds `docs/graph-theory/dot/*.dot`
as resources, so it can embed files from `docs/`. `AGENTS.md` says `PROBLEMS.md` must stay in step with chapters,
reference pages and playground questions.

## Goals / Non-Goals

**Goals:** one machine-readable source of graph questions; deterministic and explainable algorithm choice; the
tool, playground and docs kept in step by tests.

**Non-Goals:** natural-language parsing; generating `PROBLEMS.md`; a public selection API in the library (yet).

## Decisions

### Catalogue as data in `docs/`, not code
A JSON file is readable by agents straight from the site (`/questions.json`), embeddable in the tool and the
playground, and reviewable in a diff. Alternative: a C# table in the tool. Rejected because the site and outside
agents couldn't read it without running the tool. Alternative: generate `PROBLEMS.md` from the catalogue. Rejected
because that page is hand-written prose with practical problem wording. A consistency test keeps the two aligned
without making one the template of the other.

### Rules in code, catalogue lists candidates
The catalogue says which commands can answer a question. Choosing between them depends on measured facts and is
logic, so it lives in `AlgorithmAdvisor`, one small rule method per question that returns the choice and its reasons.
A rule table in JSON was considered and rejected: expressing conditions in JSON means inventing a mini-language.

### Shared advisor source
`GraphFacts` and `AlgorithmAdvisor` depend only on `Net.Code.Graph` and the catalogue model. The playground links the
same source files (`<Compile Include="..\Net.Code.Graph.Tool\Catalog\*.cs" Link=...>`), so both use one
implementation and the tool doesn't become a dependency of the browser app. Alternative: a new shared internal
project. Possible if more is shared later, but linking is the smaller step now.

### `solve` nests the `run` payload
`solve` is a new command, so it can use a clean envelope with `result` nested. The nested `result` uses the same
record type as `graph run`, so the schema is shared by reference.

### Facts computed lazily
Each rule asks for the facts it needs. `isBipartite` (one BFS) and `isAcyclic` (one Kahn pass) run only for the
questions that use them. All facts are O(V + E), and memory is O(V) flags.

### Thresholds
`E ≤ V·log₂V` for Kruskal against Prim, and density 0.25 for Floyd–Warshall against Johnson, are starting points
from the usual complexity crossovers. They make no speed claim, and the reason text states the rule, not "faster".
The benchmarks can tune the thresholds later, and the rule text changes with them.

### Question keys in `PROBLEMS.md` (decided)
Each row's "Graph question" cell starts with the key as a code span followed by `graph solve`, for example
`` `graph solve shortest-path` ``, so a reader goes from a problem to a runnable command in one step. The consistency
test reads these keys, which is more robust than matching course links.

### Decided while implementing
- **Which problems get a question.** The catalogue has a question for every `PROBLEMS.md` row that a `graph run`
  command answers on one `--input` graph: 29 questions. Five rows have none: incremental components (a library data
  structure), the center of a graph and implicit search (no command), the assignment problem (`run assignment` reads
  a cost matrix, not a graph) and isomorphism (`run isomorphism` takes two graphs). Their rows keep no key.
- **One ask key per question.** The playground asks breadth-first and depth-first order separately, so they are two
  questions: `reachability` (ask `bfs`) and `depth-first-order` (ask `dfs`). Rows that cover two questions show both
  keys, for example `` `graph solve rank`, `graph solve centrality` ``.
- **Candidate shape.** A candidate is `{ algorithm, command, arguments }`: the algorithm name the advisor reports,
  the command words such as `run shortest-path`, and the fixed options that select the algorithm as separate words.
  An input's `default` is written as the text the option takes (`"3"`, `"weight"`), so one type covers every kind.
- **Linked sources and the test project.** The unit tests see both the tool and the playground, so a linked type
  exists twice (CS0433). The test project references the playground with `Aliases="PlaygroundApp"`, and the
  playground tests name it through `extern alias PlaygroundApp`. The catalogue model has its own source-generated JSON
  context, because the playground runs trimmed.

- **`solve` runs the equivalent command line.** It builds the words of `runCommand` once and runs them in the same
  process through the command tree, with `--json` (and `--verify` when the command has a checker) added, so `result` is
  by construction what `runCommand` prints. The graph is read once: text from standard input is kept and replayed to
  the run, and `runCommand` keeps `--input -`. The run's text output is passed through in text mode, and an error of
  the run becomes the error of `solve` with the same exit code (for example a shortest path on edges without a
  weight). An input that the chosen command does not take, such as `--left-key` when the greedy matching is chosen, is
  left out of `runCommand` and a reason says so.
- **`result` is not the shared record type.** The design said `result` would reuse the `run` record so the schema is
  shared by reference. Each question answers with a different `run` payload, and a `$ref` to a `run` schema would
  require `schemaVersion` and `command`, which `result` drops. `result` is a JSON object in the schema, and its shape is
  the schema of the command `runCommand` names. `certificate` is left out of `result` (and `verification` moves to the
  top level), because `runCommand` has no `--verify`; adding `--verify` to it gives both.
- **Links.** `links.docs` holds the site addresses of the catalogue's pages (`.md` becomes `.html`). `links.playground`
  is set when the input's text equals a documentation sample, which the tool embeds as the playground does; a file
  that is only named like a sample gets no link.
- **Applicability.** A question that applies to directed graphs is an algorithm error (exit code 4) on an undirected
  graph, before anything runs, with a hint naming `graph questions <key>`.
- **Rules beyond the five in the spec.** `components` chooses weak components (strong ones are the `cycles`
  question), `reachability` breadth-first search (depth-first order is its own question), `critical-points` cut
  vertices, with `bridges` rejected as the same question for links (so `solve critical-points` returns the cut
  vertices only, although the question is titled for both), and `communities` Louvain, the default of
  `run communities` and the method the graph view colors by, so the playground's answer and its view agree; Leiden is
  rejected with the advice to ask for it when a community must be connected, and label propagation because it does
  not maximize modularity and depends on the seed. Leiden was considered as the choice and dropped for that reason.
- **What a reason cites.** Where the choice depends on the graph, the deciding reason cites a measured fact. For a
  question with one candidate, or a fixed choice, the reasons state the rule (and, for a directed-only question, that
  the graph is directed).

- **Playground follows the advisor.** Questions with several candidates run what the advisor chooses, and the line
  under the answer names it with the first reason: a shortest path uses Bellman–Ford when a weight is negative (it
  used to report Dijkstra's error), matching uses Hopcroft–Karp on a bipartite graph, the spanning tree uses Prim on a
  dense graph. A shortest path that counts steps has no weights to decide on and shows no reason line, nor do
  questions with one candidate, nor cut vertices and bridges, which the playground answers together. The spanning
  tree's command-line tab still points to `graph view`, whose tree view draws its own tree. On an undirected graph a negative edge is a
  negative cycle, which the answer says instead of running anything. The question list takes keys, titles, inputs and
  the directed-only flag from the catalogue; the graph view of each answer stays in the playground.

## Risks / Trade-offs

- [Catalogue drift as features land] → the consistency test fails on any unknown command, ask key or broken link.
- [A rule that looks authoritative but is weak] → reasons cite facts and rules, never performance claims, and
  heuristic candidates say they are heuristic.
- [Linked source files in the playground surprise contributors] → a comment in both `.csproj` files, and
  `dev/ARCHITECTURE.md` updated.

## Migration Plan

Additive.

## Open Questions

(none)
