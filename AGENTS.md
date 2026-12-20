# AGENTS.md

## Mission
Build a modern .NET graph library in this repository (`D:\dev\jhgbrt\graph`), inspired by QuikGraph, but not constrained by QuikGraph's legacy architecture.

Primary reference: `D:\dev\jhgbrt\QuikGraph\SUMMARY.md` (2026-02-10).
Treat QuikGraph as a behavioral reference and test oracle, not as a code template.

## Current Repository State
- Solution: `Net.Code.Graph.slnx`
- Library project: `src/Net.Code.Graph` (`net11.0`, nullable enabled; target framework and language settings live in `Directory.Build.props`)
- Unit tests: `src/Net.Code.Graph.UnitTests` (`xUnit`, `net11.0`)
- Docs folder exists: `docs/`

## Product Direction
- New package identity and API surface.
- Focus on usability first, with expert extensibility second.
- Modern .NET only (`net11.0` baseline, latest C# language version).
- Correct naming and terminology (e.g., Breadth, Condensed, Predicate).

## Non-Goals (for MVP)
- No backward-compatibility layer for QuikGraph.
- No direct architecture port from QuikGraph internals.
- No Graphviz/MSAGL/Petri packages initially.

## API Design Rules
1. Favor scenario-first APIs over low-level ceremony.
2. Keep advanced controls available, but behind overloads/options.
3. Prefer explicit result objects over delegate-heavy return styles.
4. Optimize for "time to first graph" and "time to first algorithm".
5. Keep naming consistent and IntelliSense-friendly.

## Suggested Public Surface (MVP)
- Construction entry points:
  - `Graph.CreateDirected<TVertex>()`
  - `Graph.CreateUndirected<TVertex>()`
  - `Graph.FromEdges(...)`
- Core abstractions:
  - `IEdge<TVertex>`
  - Directed/undirected read-only and mutable graph interfaces
- Core implementations:
  - Directed adjacency graph
  - Undirected graph
- Algorithms (first wave):
  - BFS, DFS
  - Dijkstra, A*
  - Bellman-Ford
  - Topological sort
  - Connected components (strong/weak)
  - Kruskal and/or Prim MST
- Serialization baseline:
  - GraphML

## Engineering Standards
- Keep `<Nullable>enable</Nullable>`.
- Prefer immutable/publicly safe return types where practical.
- Add XML docs for public APIs.
- Keep allocations predictable in hot paths.
- Use deterministic behavior where reasonable (especially tests).

## Testing Strategy
1. Default to pragmatic TDD: red -> green -> refactor.
2. Start with behavior-first tests from day one.
3. Mine QuikGraph tests for contract/edge-case parity where useful.
4. Add ergonomic tests for common user workflows.
5. Add property/invariant tests for graph consistency.
6. Add performance benchmarks after core algorithms stabilize.

## Pragmatic TDD Rules
- Default workflow for feature and bug work:
  1. Write the smallest failing test that describes the behavior.
  2. Implement the minimal code needed to pass.
  3. Refactor with tests green.
- Keep slices small. Prefer one behavior at a time over large speculative implementation.
- For bug fixes, reproduce first with a failing test before fixing when technically feasible.
- Pragmatic exception: for trivial scaffolding/wiring (for example namespace moves, project file wiring, mechanical renames), test-after is acceptable if tests are added in the same change set.
- Run targeted tests during development and run the relevant full test project before considering a slice done.
- If a behavior cannot be tested immediately, document why in the commit message and add a clear follow-up test task.

## Suggested Execution Plan
1. Write `dev/ARCHITECTURE.md` (modules, namespaces, package boundaries).
2. Replace placeholder `Class1` with core abstractions and graph types.
3. Draft API for graph creation + BFS/DFS/Dijkstra/A*.
4. Implement first algorithm slice and tests.
5. Add CI pipeline (build + tests + formatting + API checks).
6. Write quickstart docs in `docs/` with copy/paste examples.

## Working Conventions for Agents
- Preserve repository cleanliness and coherent commits.
- Prefer small vertical slices: test -> API -> implementation -> refactor -> docs.
- If behavior differs from QuikGraph, record the rationale in the OpenSpec change (`design.md`) that introduces it; `dev/decisions/` is read-only history.
- Do not introduce legacy TFMs or compatibility hacks unless explicitly requested.

## User Workflow Overrides (2026-02-10)
- Use `dotnet build` for build validation.
- Use `dotnet test` for test validation.
- Continue implementation work without pausing until a first working implementation exists (at minimum: graph structure + algorithm).
- Ensure the implementation supports both value types and reference types for vertices and edges, including `(record) struct` and class-based models.
- Commit after each completed task group of an OpenSpec change (earlier: after each phase).
- When new user instructions change workflow or constraints, update `AGENTS.md` in the same turn.
- Progress is tracked in the active OpenSpec change's `tasks.md`. `dev/IMPLEMENTATION_CHECKLIST.json` and `dev/POST_MVP_PLAN.md` are frozen history (see the OpenSpec section below).
- Track the `graph` .NET console tool plan in `dev/GRAPH_TOOL_PLAN.md` with implementation phase `P16`.
- Include algorithm execution scenarios in `P16` (starting with `graph run shortest-path` on input GraphML files).
- Keep CLI input format support for GraphML, DOT, GML, JSON Graph Format and CSV/TSV edge lists (including algorithm scenarios).
- Implement and maintain the `graph` tool command surface using System.CommandLine (earlier: Cocona; see the 2026-12-19 CLI override).
- Phase `P16` (`graph` console tooling + algorithm scenarios) is implemented and tracked as completed.
- Phase `P17` (graph-theory coverage in core APIs) is completed; execution focus returns to remaining Phase `P15` release automation/adoption work unless explicitly reprioritized.
- For graph-theory onboarding docs, keep content in linked Markdown files under `docs/graph-theory/`, include practical `Net.Code.Graph` code samples plus `graph` CLI walkthroughs, and version accompanying DOT inputs.
- For graph-theory documentation expansions, use Tutorialspoint's Graph Theory index (`https://www.tutorialspoint.com/graph_theory/index.htm`) and relevant linked pages as secondary source material, and prefer paragraph-style conceptual explanations over terse bullet-only summaries.
- Prefer paragraph-first documentation style across `docs/` for explanatory content; reserve lists primarily for checklists, command catalogs, and compact API inventories.
- Expand acronyms on first use in each documentation page (for example "breadth-first search (BFS)") and keep shared acronym definitions in `docs/ACRONYMS.md`.
- For graph-theory tutorial chapters (`docs/graph-theory/`): open with a question only when the chapter answers it on the graph it shows, ask one question (not two joined ones), and state the actual result where the chapter answers it. Chapters that introduce vocabulary or a concept without such a question open with the concept itself. Then explain the concept, model it with `Net.Code.Graph`, and solve it in C# and with the `graph` tool. Avoid invented business framing and meta phrasing such as "how can a team model...".
- `docs/PROBLEMS.md` ("Typical graph problems") maps practical problems to the graph question, the algorithms, the course chapter, the library page and a playground deep link. It only links; keep it in step when chapters, reference pages or playground questions change. `docs/questions.json` is the machine-readable question catalogue that `graph questions`, `graph solve` and the playground read; a row whose question is in the catalogue shows `` `graph solve <key>` ``, and `QuestionCatalogConsistencyTests` keeps the page, the catalogue, the playground keys and the `run` commands in step.
- For non-theory reference docs (for example CLI, API, architecture, release/process docs), prefer direct task-oriented introductions instead of forcing business-question framing.
- When documentation introduces a concept and the CLI can reasonably support it, implement that CLI capability immediately in the same phase.
- When a documented concept is not yet supported as a first-class core library API, propose it as an OpenSpec change (`openspec/changes/`) and, in plain language without phase IDs, to the user-facing `docs/ROADMAP.md`.
- Keep documentation consolidated with `docs/README.md` as the primary index, updating links as docs evolve.
- Prefer collection-expression graph construction style in docs snippets (for example `Graph.CreateUndirected<T>([ ... ])` and `Graph.CreateDirected<TVertex, TEdge>([ ... ])`) instead of repetitive `AddEdge` setup.

## Definition of Done (per feature)
- Public API shape reviewed and documented.
- Unit tests for success + failure + edge cases.
- Performance considerations assessed for algorithmic complexity.
- Docs updated with at least one runnable example.

## User Workflow Overrides (2026-12-13)
- Target framework is `net11.0` for all projects, set once in `Directory.Build.props`.
- Top priority: make `Net.Code.Graph` the best .NET graph library on two axes at once: measured performance and API ergonomics. Follow `dev/PERFORMANCE_BRIEF.md` (benchmarks first, then id-based cores, then implicit search) and record the outcome in `dev/IMPLEMENTATION_CHECKLIST.json` as phase `P19` (`P18` was already used for advanced theory algorithms).
- Public API breaks were acceptable while the package was `0.x-alpha`; from 1.0.0 on they need a major version (see the 1.0.0 section below). Record every behavioural divergence in the OpenSpec change that introduces it.
- No speed claim in README or package metadata without a BenchmarkDotNet result in `docs/` that backs it.
- Replaced algorithm implementations stay available as test oracles (randomized differential tests) until the new core has proven parity.
- Never release (`tools/release.sh`, a `v*` tag) or publish packages to nuget.org without explicit user approval.
- Code quality bar: clean, canonical .NET library C# (framework design guidelines naming, `Try*` patterns, argument validation with `ArgumentNullException.ThrowIfNull`/`ArgumentOutOfRangeException.Throw*`, no dead code, XML docs on every public member).
- Algorithm extension methods live in the root `Net.Code.Graph` namespace so `using Net.Code.Graph;` is enough for the common path; result types stay in their `Algorithms.*` namespaces.
- Build a super user-friendly graph visualization experience with a strong "wow" factor (interactive, animated, algorithm overlays), reachable from the `graph` tool with one command. Track it as phase `P20`.

## Delivery
- No branches and no pull requests: commit on `master` and push to `master`. Run the tests before every push; a red
  CI run is yours to fix first, with a new commit (never rewrite pushed history).
- Every push to `master` runs CI (`ci.yml`) and deploys the documentation site and the playground (`pages.yml`).
- A release is a separate, explicit step, only when the user asks for it: `bash tools/release.sh <version>`
  (`RELEASING.md`). It sets the version, dates the release notes, tags `v<version>` and pushes; `release.yml` then
  publishes to nuget.org and deploys the site again with the new version.
- Between releases, record every change users notice under `## Unreleased` at the top of `docs/RELEASE_NOTES.md`, in
  the commit that makes it. Never write the package version by hand in `docs/`: write `{{version}}`, which the site
  build replaces with the latest version on nuget.org.

## User Workflow Overrides (2026-12-13, website)
- Publish documentation as a GitHub Pages site built from `docs/` by the .NET site builder `src/Net.Code.Graph.Site` (not Jekyll, not the GitHub wiki), deployed by `.github/workflows/pages.yml` (Pages source: GitHub Actions). Navigation lives in `docs/site.json`; every page must be listed there or marked unlisted, and the build fails on any broken link or anchor.
- The site's live demo is a Blazor WebAssembly playground (`src/Net.Code.Graph.Playground`, served at `/playground/`); keep its logic in plain, unit-tested classes and keep it reading files through the same readers (`src/Net.Code.Graph/Serialization`) as the `graph` tool. `docs/index.md` is the landing page and must serve both as an introduction to graph theory and as library documentation; `docs/README.md` stays the documentation index.
- The landing page carries the CLI install path (`docs/install.ps1`, `docs/install.sh`, wrapping `dotnet tool install --global Net.Code.Graph.Tool`) and links to the NuGet packages. Track the site as checklist item `P15.5`.

## User Workflow Overrides (2026-12-13, documentation)
- `docs/` holds user-facing documentation only. Planning documents (`IMPLEMENTATION_CHECKLIST.json`, `POST_MVP_PLAN.md`, `IMPLEMENTATION_PLAN.md`, `GRAPH_TOOL_PLAN.md`, `PERFORMANCE_BRIEF.md`, `PARITY_MATRIX.md`, `P13_ALGORITHM_PRIORITIZATION.md`, `RELEASE_CHECKLIST.md`) and architecture decision records (`dev/decisions/`) live in `dev/`, which the site does not publish.
- User-facing pages never mention phase or checklist IDs (`P13`, `P19.10`), "MVP", or internal process; planned work is described in plain language in `docs/ROADMAP.md`. A user page may link to a decision record (the site builder turns links that leave `docs/` into GitHub links), but must state the fact itself.
- Every ```csharp block in `docs/` is a complete program that compiles with `using Net.Code.Graph;` (plus a package namespace such as `Net.Code.Graph.Visualization` where needed); `DocumentationSnippetTests` compiles each one and checks `// expected output` comments. Mark deliberate excerpts ```csharp fragment.
- ```dot live blocks render as interactive graph views with an "Open in playground" link; options: `view=`, `from=`, `to=`, `ask=`, `height=`, `bare`.

## User Workflow Overrides (2026-12-13, 1.0.0)
- Complete the open roadmap (`docs/ROADMAP.md`, open items in `dev/IMPLEMENTATION_CHECKLIST.json`), update documentation, samples, site and playground, then publish version 1.0.0. The user approved publishing 1.0.0 to nuget.org once every release gate passes (green CI and Pages on the release commit, local pack/install dry run); any other version still needs explicit approval.
- From 1.0.0 on, public API breaks need a major version. The conventions fixed for 1.0 (formats in the main package, cancellation tokens, deterministic parallelism, views, seeds) are in `dev/decisions/0008-conventions-for-1.0.md`.

## User Workflow Overrides (2026-12-19, OpenSpec)
- Plan and record work with OpenSpec (`openspec/`, CLI `openspec` 1.4+; workflow commands `/opsx:explore`, `/opsx:propose`, `/opsx:apply`, `/opsx:archive`). Project context and per-artifact rules live in `openspec/config.yaml`; keep it in step with this file.
- Every new feature, behaviour change or material decision starts as a change in `openspec/changes/<kebab-name>/` (`proposal.md`, `design.md` when there is a real trade-off, delta specs under `specs/`, `tasks.md`). Trivial fixes, mechanical refactors and doc typos don't need one.
- Decisions that used to be ADRs go in the change's `design.md`. `dev/decisions/` and the planning files in `dev/` (`IMPLEMENTATION_CHECKLIST.json`, `POST_MVP_PLAN.md`, `IMPLEMENTATION_PLAN.md`, `GRAPH_TOOL_PLAN.md`, `PERFORMANCE_BRIEF.md`, `PARITY_MATRIX.md`, `P13_ALGORITHM_PRIORITIZATION.md`) are frozen history: read them, link to them, don't add to them. Where an earlier rule in this file says to record something there, record it in the OpenSpec change instead. `dev/RELEASE_CHECKLIST.md` and `dev/ARCHITECTURE.md` stay maintained.
- `openspec/specs/` holds the current behaviour as requirements with scenarios. It starts empty: specs grow from archived changes, and are not backfilled for the 1.0 surface unless a change touches it.
- Tick tasks in `tasks.md` as they are done and commit with them. When a change is implemented, archive it (`openspec archive <name>`, which merges its delta specs into `openspec/specs/`) in the commit that finishes it; run `openspec validate --all` before committing OpenSpec files.
- `docs/ROADMAP.md` stays the plain-language, user-facing roadmap; keep it in step with open changes, without change names.
- Regenerate the tool files (`.claude/`, `.github/prompts/`, `.github/skills/`, `.codex/`, `.opencode/`) with `openspec update`, never by hand. How other repositories adopt the same setup: `dev/OPENSPEC_ADOPTION.md`.

## User Workflow Overrides (2026-12-19, CLI framework)
- The `graph` tool uses System.CommandLine (3.0.0, the same version as netpdf), not Cocona. The command tree is built in one place (`GraphCommandLine`) and is the single source for help, completion, JSON schemas, the question catalogue checks and the MCP tool list. The switch keeps the 1.0.0 command surface and exit codes (including 129), and is the first OpenSpec change (`migrate-cli-to-system-commandline`). Don't add new Cocona code.
- The frozen 1.0.0 surface (`CliSurface.1.0.0.json`, never regenerated) pins command and option names, aliases, arguments, types, defaults and required-ness. Help descriptions are not part of it and may change (user decision, 2026-12-19). New commands and new optional options are allowed.
