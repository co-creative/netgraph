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
