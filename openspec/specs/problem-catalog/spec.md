# problem-catalog Specification

## Purpose
TBD - created by archiving change add-problem-catalog. Update Purpose after archive.
## Requirements
### Requirement: Catalogue file
`docs/questions.json` SHALL hold a `version` number and a `questions` array. Each question SHALL have a unique
kebab-case `key`, a `title`, `problems` (one or more plain-language problem statements), `inputs` (each with
`name`, `kind` vertex|attribute|number|seed, `required`, and an optional `default`, written as the text the option
takes), `appliesTo` (directed, undirected or both), `candidates` (the `graph run` commands that can answer it, each
with the `algorithm` name, the `command` words and the fixed `arguments` that select the algorithm), `docs` (relative links to the
course chapter and library page), and an optional `playgroundAsk`. The file SHALL be published on the site at
`/questions.json`.

#### Scenario: Shortest path entry
- **WHEN** the catalogue is loaded
- **THEN** the `shortest-path` question has required inputs `source` and `target`, an optional `weight-key`
  defaulting to `weight`, candidates `run shortest-path` with each of its algorithms, and `playgroundAsk` `path`

### Requirement: Catalogue consistency
Every `docs/PROBLEMS.md` row that a catalogue question answers SHALL show `graph solve <key>` as a code span in
its "Graph question" cell. The test suite SHALL fail when:
- a catalogue question has no row in `docs/PROBLEMS.md` showing its key;
- a row shows a key that is not in the catalogue;
- a `PROBLEMS.md` playground link uses an `ask` key that is not in the catalogue;
- a playground analysis key is not a `playgroundAsk` in the catalogue;
- a candidate names a `graph run` command that doesn't exist;
- a `docs` link is broken.

#### Scenario: Unknown playground key
- **WHEN** a `PROBLEMS.md` row links `?ask=flows` and no question has `playgroundAsk` `flows`
- **THEN** the consistency test fails naming the row

### Requirement: Questions command
`graph questions` SHALL list each question's key and title, and `graph questions <key>` SHALL show one question in
full. With `--json` it SHALL return the catalogue entries as in `docs/questions.json`, plus `schemaVersion` and
`command`.

#### Scenario: List as JSON
- **WHEN** `graph questions --json` runs
- **THEN** the payload's `questions` array equals the published catalogue's array

### Requirement: Playground uses the catalogue
The playground SHALL take the keys and titles of its questions from the embedded catalogue, so that a question
renamed in the catalogue is renamed in the playground.

#### Scenario: Title from catalogue
- **WHEN** the catalogue's `matching` title is "Maximum matching"
- **THEN** the playground lists "Maximum matching"

