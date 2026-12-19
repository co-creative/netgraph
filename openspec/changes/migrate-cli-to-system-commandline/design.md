## Context

`GraphCli.RunAsync` creates a `CoconaApp` and registers about 40 commands as lambdas in `GraphCli.cs` and six
partials. Cocona derives option names from parameter names (`noOpen` becomes `--no-open`) and positional arguments
from `[Argument]`. One command (`view`) gets Ctrl+C through `ICoconaAppContextAccessor`. The commands' work lives in
`CommandRuntime` methods that take plain values, and 96 tests call `GraphCli.RunAsync(args, console, …)`. The
migration can therefore stay at the binding layer. netpdf uses System.CommandLine 3.0.0 with a `NetPdfCommandLine`
builder class.

## Goals / Non-Goals

**Goals:** the same surface and exit codes as 1.0.0; a command tree that later changes can list and test; no change
to `CommandRuntime` or the tests' entry point.

**Non-Goals:** new options; regrouping; AOT.

## Decisions

### Freeze the surface before switching
Task 1 writes a dump of the Cocona surface (commands, options, arguments, defaults), taken from
Cocona's command provider in a test-only helper, and commits it as `CliSurface.1.0.0.json`. After the switch, the same
dump comes from `GraphCommandLine`'s tree and must match. This catches a renamed option or a changed default, which
the behaviour tests could miss on a rarely used option.

### Builder per command group
`GraphCommandLine` builds the root from one static method per group, mirroring today's partials (`Generate`,
`Reachability`, `Trees`, `Cliques`, `Heuristics`, `View`). Each option is an `Option<T>` field with an explicit name
(no name derived from a parameter), its default and its description. Actions call the existing `CommandRuntime`
methods. Alternative: a source generator or attributes over methods. Rejected because it brings Cocona's indirection
back.

### Exit code 129 for parse errors and help
System.CommandLine returns 1 for parse errors and 0 for help by default. 1 already means "missing option or file"
in the tool's own table, and scripts may compare against 129. The invocation configuration maps parse errors and help
to 129. Changing help to 0 is reasonable for a 2.0, but not for a minor version.

### Cancellation via the action token
`SetAction(async (parseResult, token) => …)` receives a token that the parser cancels on SIGINT and SIGTERM.
`RunAsync` links it with the caller's token, which replaces the `view`-only special case and gives every command
Ctrl+C.

### Invariant culture stays
`RunAsync` keeps setting `CultureInfo.CurrentCulture` to invariant for the duration of the call, so `--damping 0.85`
parses on every machine.

## Risks / Trade-offs

- [Help text layout changes] → help isn't part of the contract. Docs that quote help output are checked by the
  snippet and docs tests.
- [Option parsing differences (`--flag=true`, repeated options, `--` separator)] → the surface dump covers the shape,
  and tests for boolean flags and repeated options cover the parsing.
- [System.CommandLine 3.0 API changes in later versions] → pinned version, and the same pin as netpdf.

## Migration Plan

Additive for users. The release notes mention completion and response files. Rollback means reverting the package
reference and the builder, because `CommandRuntime` is untouched.

## Open Questions

(none)
