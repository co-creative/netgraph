## 1. Freeze the 1.0.0 surface

- [x] 1.1 Test-only dump of the Cocona command surface (commands, options, aliases, arguments, defaults); commit
  `CliSurface.1.0.0.json` (`CliSurfaceTests`, green on Cocona)
- [x] 1.2 Tests for the 1.0.0 exit codes of help and unknown options (129) and unknown commands (1), and for Ctrl+C
  cancellation of `view --live` (`CliCompatibilityTests`, green on Cocona)

## 2. Switch

- [x] 2.1 `GraphCommandLine` with one builder per group, `System.CommandLine` 3.0.0, Cocona removed; `CliSurfaceTests`
  now reads the new tree and matches the snapshot; all existing CLI tests green
- [x] 2.2 Exit code mapping for help and unknown options (129) and other parse errors (1), and action tokens linked with the caller's token;
  `CliCompatibilityTests` green
- [x] 2.3 Tests: response file and boolean, repeated and `--`-separated options (`CliParsingTests`)

## 3. Docs and finish

- [x] 3.1 `GRAPH_CLI.md` (exit code 129 without the Cocona sentence, shell completion, response files),
  `dev/ARCHITECTURE.md`, release notes
- [x] 3.2 Pack and install dry run of the tool; `dotnet build` and `dotnet test` green
