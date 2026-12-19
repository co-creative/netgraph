## 1. Safety net

- [ ] 1.1 Snapshot tests of the current `--json` output of `inspect` and every `run` command on the sample graphs
  (`CliJsonSnapshotTests`), green before any refactoring

## 2. Output path

- [ ] 2.1 Test: every payload has `schemaVersion` 1 and `command` (`CliJsonContractTests.EveryPayloadIsVersioned`);
  then move payloads to `Json/` as records, add `GraphCliJsonContext` and one `WriteJson` helper; snapshot tests
  stay green apart from the two new fields
- [ ] 2.2 Test: map keys sorted, byte-identical repeated runs (`CliJsonContractTests.OutputIsDeterministic`);
  implement sorted map serialization

## 3. Errors

- [ ] 3.1 Tests per error code, with exit code, message, hint and parse location (`CliJsonErrorTests`); implement
  the JSON error payload in `ExecuteCommon` and fold the inline try/catch blocks into it
- [ ] 3.2 Test: every hinted command exists (`CliJsonErrorTests.HintsNameRealCommands`)

## 4. Coverage and input

- [ ] 4.1 Tests for `--json` on `generate`, `convert`, `render`, `view` (`CliJsonCoverageTests`); implement
- [ ] 4.2 Tests for `-` stdin input and `--input-format` (`CliStdinTests`, with a fake console input); implement in
  `LoadGraph` and `IGraphToolConsole`

## 5. Schemas

- [ ] 5.1 Test: committed schemas equal generated ones, and every payload validates against its schema
  (`CliJsonSchemaTests`); implement generation, commit `docs/schemas/v1/*.json`
- [ ] 5.2 `graph schema <command>` and `--list`, with tests

## 6. Docs and finish

- [ ] 6.1 `docs/GRAPH_CLI.md`: JSON contract section (fields, versioning promise, errors, stdin), `schema` command;
  `docs/site.json` publishes `schemas/`; release notes
- [ ] 6.2 `dotnet build` and `dotnet test` green
