## MODIFIED Requirements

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
