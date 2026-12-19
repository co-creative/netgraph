## Why

Real graph questions start from data that isn't in a graph format: an export from a database or a spreadsheet, a JSON
API response, a .NET solution whose build order or dependency cycles you need. Today the agent has to translate that
data into DOT, GraphML or GML first. That is the step where it mislabels vertices, drops attributes, or quotes a name
wrong. The library and the tool should read the formats data actually comes in, and turn the most common .NET graph
(project and package references) into a graph in one command. Then `graph solve order` answers "in which order do my
projects build" directly.

## What Changes

- **JSON Graph Format (JGF) v2:** `GraphFormat.Json`, read and write, in the main package. Nodes become vertices, node
  `label` and `metadata` become vertex attributes, edges with `metadata` become attributed edges, and `directed` picks
  the graph kind. It is detected from `.json` or a leading `{` containing `"graph"`. JSON is what agents and APIs
  produce most naturally.
- **Edge lists:** `GraphFormat.EdgeList`, CSV or TSV with a header row. `source` and `target` columns are required, and
  every other column (for example `weight` or `capacity`) becomes an edge attribute. Vertices that appear only in a
  vertices file are supported through an optional second table (`--vertices <file>` in the CLI, an overload in the
  library). The graph is directed by default, and `--undirected` changes that. It is detected from `.csv` and `.tsv`.
  The writer exports any graph as an edge list.
- **`graph import dotnet <solution-or-project>`:** reads `.sln`, `.slnx` or `.csproj`/`.fsproj`/`.vbproj` files and
  writes the project reference graph:
  - projects become vertices, with `path`, `targetFrameworks`, `outputType`, `isPackable` and `isTest`;
  - `ProjectReference` items become edges;
  - with `--packages`, `PackageReference` items become edges to package vertices (`version`, resolved through
    `Directory.Packages.props` central versions).

  The output is DOT by default, or `--to graphml|gml|json|edge-list`, and `--json` gives the payload. The files are
  read as XML without running MSBuild, and the limits of that are stated in the docs.
- **CLI:** every command that reads a graph accepts the two new formats, and `convert --to json|edge-list` writes
  them.
- **Playground:** accepts pasted JGF and edge lists, and offers a sample of each.

**Public API:** additive (`GraphFormat.Json`, `GraphFormat.EdgeList`, reader overloads for edge lists with a vertex
table and a directed flag, and writer support). Adding enum members is additive. Code with an exhaustive `switch` over
`GraphFormat` gets a compiler warning, not a break. **CLI:** additive (`import dotnet`, new input and output formats). The help descriptions of `graph`, `convert`,
`view` and `run isomorphism` name the new formats; descriptions are not part of the frozen 1.0.0 surface.
**Docs/site/playground:** `FILES.md` (both formats), a new "Graphs from .NET solutions" section in `GRAPH_CLI.md`,
samples, playground samples. **Non-breaking.**

**QuikGraph divergence:** QuikGraph has no JGF or CSV readers. The DOT, GraphML and GML behaviour is unchanged.

**Non-goals:**
- running MSBuild or NuGet restore (transitive package graphs and conditions evaluated by MSBuild);
- readers for other ecosystems (npm, Maven, Cargo), which could follow with the same `import` shape;
- streaming very large CSVs;
- JGF hypergraphs and multi-graph documents beyond the first graph.

## Capabilities

### New Capabilities

- `json-graph-format`: reading and writing JSON Graph Format v2 documents.
- `edge-list-format`: reading and writing CSV and TSV edge lists, with an optional vertex table.
- `dotnet-dependency-import`: `graph import dotnet`, which turns solutions and projects into a project and package
  reference graph.

### Modified Capabilities

- `cli-command-surface`: help descriptions are no longer part of the frozen 1.0.0 surface, so `graph` and `convert`
  can name the new formats; names, aliases, types, defaults, required-ness and arguments stay frozen.
- `cli-json-output`: `--input-format` also takes `json` and `edge-list`.

## Impact

- `src/Net.Code.Graph/Serialization`: `Json/` (`JsonGraphSerializer`, System.Text.Json, no new dependency),
  `EdgeList/` (`EdgeListSerializer`, its own RFC 4180 reader), `GraphFormat` members, and detection in
  `GraphReader.DetectFormat`.
- `src/Net.Code.Graph.Tool`: `import dotnet` (solution and project readers over `System.Xml.Linq`), `--vertices`,
  `--undirected`, and the new `convert` targets.
- `src/Net.Code.Graph.Playground`: format detection for pasted text, two samples.
- Docs: `FILES.md`, `GRAPH_CLI.md`, graph-theory samples (a `.json` and a `.csv` next to the `.dot` files), release
  notes, `docs/ROADMAP.md`.
- Performance: both readers are O(input size), and CSV parsing works on spans without building intermediate strings
  per field.

## Order

The format part depends only on `migrate-cli-to-system-commandline` (CLI options) and can land in parallel with the
agent-support chain. `import dotnet` with `--json` depends on `add-cli-json-contract`. The catalogue gains no new
questions; the imported graphs are inputs to existing ones (`order`, `cycles`, `components`).
