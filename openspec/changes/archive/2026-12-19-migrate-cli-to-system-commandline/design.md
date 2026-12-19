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

The snapshot stays frozen: later changes add commands and options without editing it. The test therefore checks that
every command, option, alias and argument of the snapshot still exists with the same type, default, required flag and
description, and that no 1.0.0 command gained a required option or argument. New commands and new optional options
pass, because they break no invocation that worked with 1.0.0.

### Builder per command group
`GraphCommandLine` builds the root from one static method per group, mirroring today's partials (`Generate`,
`Reachability`, `Trees`, `Cliques`, `Heuristics`, `View`). Each option is an `Option<T>` field with an explicit name
(no name derived from a parameter), its default and its description. Actions call the existing `CommandRuntime`
methods. Alternative: a source generator or attributes over methods. Rejected because it brings Cocona's indirection
back.

### Exit codes of 1.0.0 for command-line errors
Measured on the Cocona build, 1.0.0 exits with 129 for help (`--help`, `-h`) and for an unknown option, and with 1 for
an unknown command, a missing required option or argument, a missing option value and a value of the wrong type.
Typed without a command, the tool and its groups list their commands and exit with 0. System.CommandLine returns 0
for help and 1 for every parse error, and has no error kinds, so `GraphCli.RunAsync` maps the result itself: help
gives 129; a parse error gives 129 when an unmatched word before `--` starts with `-`, and 1 otherwise. Help typed
after an unknown command (`graph frob --help`) reports the command and exits with 1, as before. Changing help to 0
is reasonable for a 2.0, but not for a minor version.

### Cancellation via the action token
`SetAction(async (parseResult, token) => …)` receives a token that the parser cancels on SIGINT and SIGTERM.
`RunAsync` passes the caller's token to `InvokeAsync`, which links the two. This replaces the `view`-only special
case: every command whose `CommandRuntime` method takes a token (`view`, `render`, `k-shortest-paths`, `cliques`,
`tour`, `bisection`) gets the linked token. The tests cancel the caller's token; the signal path is the parser's own.

### Invariant culture stays
`RunAsync` keeps setting `CultureInfo.CurrentCulture` to invariant for the duration of the call, so `--damping 0.85`
parses on every machine.

## Risks / Trade-offs

- [Help text layout changes] → help isn't part of the contract. Docs that quote help output are checked by the
  snippet and docs tests.
- [Option parsing differences (`--flag=true`, repeated options, `--` separator)] → the surface dump covers the shape,
  and tests for boolean flags and repeated options cover the parsing. A repeated option keeps its last value, as in
  1.0.0, through a custom parser on every valued option.

## Divergences from 1.0.0

These invocations behave differently after the switch. Each was a mistake on the command line that 1.0.0 accepted
silently.
- A word that no command or option takes, such as `graph run topological-sort --input g.dot extra` or a word after
  `--`, is an error with exit code 1. 1.0.0 ignored it and exited with 0.
- `--flag false` sets the flag to false. 1.0.0 set it to true and ignored the word `false`. `--flag=false` was and is
  false.
- Error messages, help layout and `--version` output (now the version alone) follow System.CommandLine.

A word that starts with `@` is read as a response file only when that file exists, so a value such as
`--graph-name @G` stays a value, as in 1.0.0.
- [System.CommandLine 3.0 API changes in later versions] → pinned version, and the same pin as netpdf.

## Migration Plan

Additive for users. The release notes mention completion and response files. Rollback means reverting the package
reference and the builder, because `CommandRuntime` is untouched.

## Open Questions

(none)
