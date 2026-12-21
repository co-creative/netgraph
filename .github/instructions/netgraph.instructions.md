---
description: Rules specific to netgraph, Net.Code.Graph (owned by this repository; compiled into AGENTS.md with the harness rules)
applyTo: "**"
---

# netgraph (Net.Code.Graph)

A graph library for .NET, inspired by QuikGraph but not constrained by its architecture, with a `graph` command-line
tool, a graph theory course and a playground in the browser. Packages `Net.Code.Graph`,
`Net.Code.Graph.Visualization`, `Net.Code.Graph.Msagl` and `Net.Code.Graph.Tool` on nuget.org, released together with
one version; repository `co-creative/netgraph`.

## Repository

- Library: `src/Net.Code.Graph` (`net11.0`): graph types, algorithms, and the GraphML, DOT, GML, JSON Graph Format and
  edge-list formats. `src/Net.Code.Graph.Visualization`, `.Msagl` and `.Tool` (System.CommandLine) build on it.
- Tests: `src/Net.Code.Graph.UnitTests` (TUnit). `DocumentationSnippetTests` compiles every ```` ```csharp ```` block in
  `docs/` as a complete program and checks its `// expected output` comments; mark deliberate excerpts
  ```` ```csharp fragment ````.
- Benchmarks: `src/Net.Code.Graph.Benchmarks` (BenchmarkDotNet; QuikGraph is the comparison).
- Site host: `src/Net.Code.Graph.Site` (`DocSite.Run` with `LiveGraphExtension`: ```` ```dot live ```` blocks become
  interactive graph views with an "Open in playground" link; options `view=`, `from=`, `to=`, `ask=`, `height=`,
  `bare`). Playground: `src/Net.Code.Graph.Playground` (Blazor WebAssembly); keep its logic in plain, unit-tested
  classes that read files through the same readers (`src/Net.Code.Graph/Serialization`) as the `graph` tool.
- `tools/ci-extra.sh`, run by CI and the release: a smoke test of the tool. `tools/check-viewer.mjs` checks a
  `graph view` page in a headless browser.
- `dev/` holds planning history (read only) plus `ARCHITECTURE.md` and `RELEASE_CHECKLIST.md`, which stay maintained.
  `dev/decisions/` is read only; new decisions go in an OpenSpec change's `design.md`.

## Rules

- Top priority: the best .NET graph library on two axes at once, measured performance and API ergonomics.
- Test first: a failing test for the smallest behaviour (for a bug, one that reproduces it), then the code, then the
  refactoring. Mechanical changes may add their tests afterwards, in the same change. A new feature has tests for
  success, failure and edge cases, and a runnable example in the docs.
- Clean, canonical .NET library C#: framework design guidelines naming, `Try*` patterns, `ThrowIfNull`-style argument
  validation, XML docs on every public member, no dead code.
- `net11.0` only: no older target frameworks or compatibility layers unless the user asks.
- QuikGraph is a behavioural reference and test oracle, not a code template. Record every behavioural divergence from
  it, and why, in the OpenSpec change.
- Prefer scenario-first APIs: explicit result objects over delegate-heavy styles, advanced control behind overloads
  and options. Algorithm extension methods live in the `Net.Code.Graph` namespace; result types stay in their
  `Algorithms.*` namespaces. Support value and reference types for vertices and edges.
- Keep behaviour deterministic and allocations predictable in hot paths. State algorithmic complexity. Replaced
  implementations stay as test oracles until the new one has proven parity.
- The conventions fixed for 1.0 (cancellation tokens, deterministic parallelism, views, seeds) are in
  `dev/decisions/0008-conventions-for-1.0.md`.
- No speed claim in the README, the docs or the package metadata without a BenchmarkDotNet result in `docs/`.
- The `graph` command tree is built in one place (`GraphCommandLine`): the source for help, completion, JSON schemas,
  the question catalogue and the MCP tool list. `CliSurface.1.0.0.json` pins the 1.0.0 commands, options and exit codes
  (including 129) and is never regenerated; new commands and optional options are allowed.
- When documentation introduces a concept the tool can reasonably support, add the command in the same change; a
  concept the library does not support yet becomes an OpenSpec change and a plain-language entry in `docs/ROADMAP.md`.

## Documentation

- Paragraph-first prose; lists for checklists, command catalogs and API inventories. Expand acronyms on first use on
  each page and keep shared definitions in `docs/ACRONYMS.md`. No phase IDs or internal process on user pages.
- Graph theory chapters (`docs/graph-theory/`): open with a question only when the chapter answers it on the graph it
  shows (one question), state the result, explain the concept, model it with `Net.Code.Graph`, then solve it in C# and
  with `graph`. Ship the DOT inputs next to them. No invented business framing.
- `docs/PROBLEMS.md` maps practical problems to algorithms, chapter, reference page and playground link; keep it in
  step. `docs/questions.json` is the catalogue `graph questions`, `graph solve` and the playground read;
  `QuestionCatalogConsistencyTests` keeps page, catalogue, playground keys and `run` commands in step.
- Prefer collection-expression graph construction in snippets (`Graph.CreateDirected<T>([ ... ])`).
