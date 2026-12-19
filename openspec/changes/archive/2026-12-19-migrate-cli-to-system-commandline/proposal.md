## Why

The `graph` tool is built on Cocona 2.2.0. Cocona builds commands from lambda parameters through the .NET Generic
Host, has seen little maintenance, and hides the command tree behind reflection. Every agent-support change after this
one needs to work with the command tree as data:
- the JSON contract adds `--json`, `--input-format` and stdin input to every command, and generates a schema per
  command;
- the catalogue checks that every `graph run` command it names exists;
- the MCP server mirrors each command as a tool with a typed input schema;
- the skill and guide tests check the commands they name.

System.CommandLine 3.0 is Microsoft's own parser, used by the .NET SDK. It is maintained and trimmable, it models
commands, options and arguments as objects that can be listed, and it brings shell completion and response files.
netpdf already uses it, so both tools behave alike. Migrating first means each later change is written once,
against the new parser.

## What Changes

- Replace Cocona with System.CommandLine 3.0.0 in `src/Net.Code.Graph.Tool`. All commands, subcommands, option names,
  aliases, defaults, descriptions and positional arguments stay as they are, and so do the exit codes 0–6.
- **Exit code 129 stays** for help and for an unknown option, and an unknown command or a missing or invalid value
  keeps exit code 1, so scripts written against 1.0 behave the same. `GRAPH_CLI.md` drops the sentence that the code comes from Cocona.
- **One command tree as data:** a `GraphCommandLine` class builds the `RootCommand` and exposes the tree. Tests, schema
  generation, the catalogue checks and the MCP tool list read it, instead of each keeping its own list of commands.
- **Cancellation:** Ctrl+C cancels the action's token, which replaces Cocona's `ICoconaAppContextAccessor`.
  `GraphCli.RunAsync(args, console, …)` keeps its signature, so the existing tests run unchanged.
- **Shell completion and response files** come with the parser. `GRAPH_CLI.md` documents `dotnet-suggest` setup and
  `@args.rsp`.

**Public library API:** unchanged. **CLI surface:** unchanged, apart from help text layout, added completion support
and the command-line mistakes that are now errors (listed under "Divergences from 1.0.0" in `design.md`).
**Non-breaking** for every invocation that 1.0.0 read as written. **QuikGraph divergence:** none.

**Non-goals:** renaming or regrouping commands; new options (they come with the later changes); native AOT
publishing of the tool (possible after this, measured first).

## Capabilities

### New Capabilities

- `cli-command-surface`: the command tree, as data, that parsing, help, completion and every later contract derive
  from, and its compatibility with 1.0.0.

### Modified Capabilities

(none)

## Impact

- `src/Net.Code.Graph.Tool`:
  - the package reference changes from `Cocona` to `System.CommandLine` 3.0.0;
  - `GraphCli.cs` and its partials (`Cliques`, `Generate`, `Heuristics`, `Reachability`, `Trees`, `View`) build
    `Command` objects instead of `app.AddCommand` lambdas;
  - the `CommandRuntime` methods are unchanged.
- Dependencies: Cocona and the Generic Host packages it pulls in are removed. System.CommandLine (MIT, managed-only)
  is added.
- Docs: `GRAPH_CLI.md` (exit-code note, completion, response files), `dev/ARCHITECTURE.md`, release notes.
- `AGENTS.md` and `openspec/config.yaml` already name System.CommandLine as the CLI framework.

## Order

First. `add-cli-json-contract` and every later CLI change depend on it.
