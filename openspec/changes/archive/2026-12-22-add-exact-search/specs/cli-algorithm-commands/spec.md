## ADDED Requirements

### Requirement: Exact search commands
`graph run minimum-coloring`, `graph run hamiltonian-cycle` and `graph run optimal-tour` SHALL run the exact searches on a
graph file, with `--time-limit <seconds>` (default 10) and `--max-steps <n>` (default none). Reaching a limit SHALL NOT
be an error: the output SHALL say whether the answer is proved, and the exit code is 0. A limit that is negative or not
a number SHALL be a usage error. Coloring and tours SHALL read a directed file as undirected; the Hamiltonian cycle SHALL
follow the directions of a directed file. `--verify` SHALL check a minimum coloring.

#### Scenario: Limit reached
- **WHEN** `graph run hamiltonian-cycle --max-steps 0 --json` runs on a graph
- **THEN** `status` is `undecided` and the exit code is 0

#### Scenario: Verified optimum
- **WHEN** `graph run minimum-coloring --verify --json` runs on a complete graph of four vertices
- **THEN** `colorCount` is 4, `optimal` is true and `verification.claim` is `optimal`

### Requirement: Exact search questions
The question catalogue SHALL hold `fewest-colors`, `hamiltonian-cycle` and `shortest-tour`, each answered by its command.

#### Scenario: Solve a question
- **WHEN** `graph solve fewest-colors --input exams.dot` runs
- **THEN** it runs `graph run minimum-coloring` and prints its result
