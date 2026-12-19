# cli-command-surface Specification

## Purpose
TBD - created by archiving change migrate-cli-to-system-commandline. Update Purpose after archive.
## Requirements
### Requirement: Compatible command surface
The tool SHALL accept every command, subcommand, option name and alias, positional argument and default value of
`graph` 1.0.0 with the same meaning after the migration. A snapshot of the 1.0.0 surface, taken from the Cocona build
before the switch, SHALL be committed, and a test SHALL compare the new command tree against it. The frozen surface is
the names, aliases, option and argument types, defaults, required-ness and arguments; the descriptions shown in help
are not part of it and MAY change, so that help text can name new formats and behaviour. The snapshot SHALL NOT be
regenerated to follow such a change.

#### Scenario: Same surface
- **WHEN** the surface test lists every command with its options, arguments and defaults
- **THEN** every command, option, alias and argument of the committed 1.0.0 snapshot is listed with the same type,
  default and required-ness, and no 1.0.0 command has a new required option or argument

#### Scenario: Changed description
- **WHEN** a command, option or argument of the 1.0.0 snapshot has a different description in the current tree, such
  as `convert` naming JSON Graph Format and edge lists
- **THEN** the surface test passes

#### Scenario: Changed default with a new description
- **WHEN** an option of the 1.0.0 snapshot has another default, type or required-ness, whether or not its description
  changed too
- **THEN** the surface test fails and names the option

#### Scenario: Existing invocation
- **WHEN** `graph run shortest-path --input route-map.dot --source A --target F --algorithm astar --heuristic-key h`
  runs
- **THEN** the output and exit code equal those of 1.0.0

### Requirement: Exit codes kept
The exit codes 0–6 SHALL keep their 1.0.0 meaning. Showing help and an unknown option SHALL exit with 129, and an
unknown command, a missing required option or argument, a missing option value and a value of the wrong type SHALL
exit with 1, as in 1.0.0. The tool or a command group typed without a command SHALL list its commands and exit with 0.

#### Scenario: Unknown option
- **WHEN** `graph inspect --input g.dot --colour` runs
- **THEN** the tool prints the parse error and suggestions to stderr and exits with 129

#### Scenario: Help
- **WHEN** `graph run --help` runs
- **THEN** the subcommands are listed and the exit code is 129

#### Scenario: Unknown command
- **WHEN** `graph frobnicate` runs
- **THEN** the tool prints the parse error to stderr and exits with 1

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

