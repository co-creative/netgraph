## MODIFIED Requirements

### Requirement: Graph input from stdin
Every command that reads a graph SHALL accept `--input -` and then read the graph from stdin. A
`--input-format graphml|dot|gml|json|edge-list` option SHALL force the input format. Without it the format SHALL be
detected from the content.

#### Scenario: Piped DOT
- **WHEN** `echo "digraph { a -> b }" | graph run topological-sort --input - --json` runs
- **THEN** the payload has `order` `["a","b"]`

#### Scenario: Piped edge list
- **WHEN** a CSV edge list with the header `source,target` and the row `a,b` is piped to
  `graph run topological-sort --input - --input-format edge-list --json`
- **THEN** the payload has `order` `["a","b"]`

#### Scenario: Undetectable content
- **WHEN** stdin holds text whose format can't be detected and `--input-format` is not given
- **THEN** the command fails with `usage-error` and a hint to pass `--input-format`
