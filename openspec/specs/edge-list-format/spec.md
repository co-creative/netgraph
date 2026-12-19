# edge-list-format Specification

## Purpose
TBD - created by archiving change add-graph-adapters. Update Purpose after archive.
## Requirements
### Requirement: Read edge lists
`GraphReader.Read(text, GraphFormat.EdgeList)` SHALL read an RFC 4180 table, comma-separated, or tab-separated when
the header line contains a tab and no comma. The header row SHALL contain `source` and `target`, and every other
column SHALL become an edge attribute with that column's name, with empty cells left out. The graph SHALL be directed
unless `GraphReader.ReadEdgeList(text, directed: false)` is used. A row with fewer cells than the header, or a missing
`source` or `target` column, SHALL be a parse error that names the line.

#### Scenario: Capacities from a spreadsheet export
- **WHEN** the text is `source,target,capacity` followed by `s,a,4` and `a,t,"2"`
- **THEN** the graph has edges s→a and a→t with `capacity` attributes `4` and `2`

#### Scenario: Missing column
- **WHEN** the header is `from,to`
- **THEN** reading fails stating that `source` and `target` columns are required, on line 1

### Requirement: Vertex table
`GraphReader.ReadEdgeList(edges, vertices, directed)` SHALL accept a second table whose header contains `id`. Its
rows SHALL add vertices, including vertices without edges, and its other columns SHALL become vertex attributes. An
edge whose endpoint is not in a given vertex table SHALL be a parse error. In the CLI, `--vertices <file>` SHALL
supply the table.

#### Scenario: Isolated vertex
- **WHEN** the vertex table lists `x` and no edge mentions `x`
- **THEN** the graph contains `x` with degree 0

### Requirement: Write edge lists
`GraphWriter.Write(document, GraphFormat.EdgeList)` SHALL write a header of `source`, `target` and the union of edge
attribute names in first-seen order, then one row per edge in edge order, quoting cells as RFC 4180 requires.
Vertex attributes and isolated vertices are not representable in a single table. When the document has either, the
CLI SHALL also write a vertex table if `--vertices-output <file>` is given, and SHALL otherwise print a warning to
stderr.

#### Scenario: Quoting
- **WHEN** a vertex is named `a,b`
- **THEN** the written cell is `"a,b"` and reading the output gives back vertex `a,b`

### Requirement: Detect edge lists
`GraphReader.DetectFormat` SHALL return `EdgeList` for `.csv` and `.tsv` file names. For content without a file name
it SHALL return `EdgeList` when the first line is a delimited header that contains `source` and `target`.

#### Scenario: Undirected CSV in the CLI
- **WHEN** `graph run components --input roads.csv --undirected --json` runs
- **THEN** the input is read as an undirected edge list

