# json-graph-format Specification

## Purpose
TBD - created by archiving change add-graph-adapters. Update Purpose after archive.
## Requirements
### Requirement: Read JSON Graph Format
`GraphReader.Read(text, GraphFormat.Json)` SHALL read a JSON Graph Format v2 document with a single `graph` object.
Every key of `graph.nodes` SHALL become a vertex. A node's `label` SHALL become the vertex attribute `label`, and each
scalar `metadata` entry SHALL become a vertex attribute (nested values are kept as their JSON text). Every item of
`graph.edges` SHALL become an edge from `source` to `target`, with `relation` and the scalar `metadata` entries as edge
attributes. `graph.directed` SHALL select a directed graph (default true). An edge that names a node not in `nodes`
SHALL be a parse error that names the edge index and the missing node.

#### Scenario: Weighted directed graph
- **WHEN** a JGF document has nodes `a`, `b` and an edge from `a` to `b` with `metadata.weight` 3
- **THEN** the document is directed with one edge whose `weight` attribute is `"3"`, and the shortest-path command
  reads it with `--weight-key weight`

#### Scenario: Undirected document
- **WHEN** `graph.directed` is false
- **THEN** `IsDirected` is false

### Requirement: Write JSON Graph Format
`GraphWriter.Write(document, GraphFormat.Json)` SHALL write a JGF v2 document that reads back to the same vertices,
edges, attributes and direction, with nodes in vertex order and edges in edge order.

#### Scenario: Round trip from DOT
- **WHEN** a DOT file with vertex and edge attributes is converted to JSON and read back
- **THEN** the vertices, edges, attributes and direction are equal

### Requirement: Detect JSON
`GraphReader.DetectFormat` SHALL return `Json` for a `.json` file name, or for content whose first non-whitespace
character is `{` and that has a top-level `graph` property.

#### Scenario: Piped JSON
- **WHEN** JGF text is piped to `graph inspect --input - --json` without `--input-format`
- **THEN** the format is detected as JSON

