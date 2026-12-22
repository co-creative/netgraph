## ADDED Requirements

### Requirement: Path, trail and random tree commands
`graph run merge-paths --keep-key <attribute>` SHALL merge the paths through vertices whose attribute is not `true` or
`1`. `graph run trail-cover` SHALL print the fewest trails that use every edge once. `graph run random-tree` SHALL print
a random spanning forest of the undirected projection, repeatable with `--seed` and weighted with `--weight-key`.

#### Scenario: Trails of a street map
- **WHEN** `graph run trail-cover --json` runs on a graph with four vertices of odd degree
- **THEN** `trails` has two entries that together use every edge once

### Requirement: Random walk rules
`graph run random-walk` SHALL accept `--vanishing-factor <f>` or `--round-robin`. Both together, or `--round-robin` with
`--seed` or `--weight-key`, SHALL be a usage error.

#### Scenario: Conflicting rules
- **WHEN** `graph run random-walk --round-robin --seed 1` runs
- **THEN** it reports a usage error
