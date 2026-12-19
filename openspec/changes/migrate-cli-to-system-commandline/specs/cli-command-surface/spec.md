## ADDED Requirements

### Requirement: Compatible command surface
The tool SHALL accept every command, subcommand, option name and alias, positional argument and default value of
`graph` 1.0.0 with the same meaning after the migration. A snapshot of the 1.0.0 surface, taken from the Cocona build
before the switch, SHALL be committed, and a test SHALL compare the new command tree against it.

#### Scenario: Same surface
- **WHEN** the surface test lists every command with its options, arguments and defaults
- **THEN** the list equals the committed 1.0.0 snapshot, apart from entries the snapshot marks as added later

#### Scenario: Existing invocation
- **WHEN** `graph run shortest-path --input route-map.dot --source A --target F --algorithm astar --heuristic-key h`
  runs
- **THEN** the output and exit code equal those of 1.0.0

### Requirement: Exit codes kept
The exit codes 0–6 SHALL keep their 1.0.0 meaning. Showing help, an unknown command or option, and a missing required
option value detected by the parser SHALL exit with 129, as in 1.0.0.

#### Scenario: Unknown option
- **WHEN** `graph inspect --input g.dot --colour` runs
- **THEN** the tool prints the parse error and suggestions to stderr and exits with 129

#### Scenario: Help
- **WHEN** `graph run --help` runs
- **THEN** the subcommands are listed and the exit code is 129

### Requirement: Command tree as data
`GraphCommandLine` SHALL build the `RootCommand` once and SHALL expose the tree, so that tests and later features can
list commands with their options, arguments, descriptions and defaults without parsing help text.

#### Scenario: List run commands
- **WHEN** a test enumerates the `run` command's subcommands from `GraphCommandLine`
- **THEN** it gets every algorithm command with its options and their default values

### Requirement: Cancellation
Ctrl+C (SIGINT or SIGTERM) SHALL cancel the running command's cancellation token, and `GraphCli.RunAsync` SHALL link
that token with the one passed by the caller.

#### Scenario: Live view stops
- **WHEN** `graph view --input g.dot --live` is running and the caller's token is cancelled
- **THEN** the server stops and the command exits with 0

### Requirement: Completion and response files
The tool SHALL support System.CommandLine's shell completion (`dotnet-suggest`) and response files (`graph @args.rsp`).

#### Scenario: Response file
- **WHEN** `args.rsp` holds `run topological-sort --input deps.dot --json` and `graph @args.rsp` runs
- **THEN** the output equals that of the same command typed in full
