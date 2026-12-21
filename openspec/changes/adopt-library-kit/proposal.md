## Why

The co-creative .NET libraries each had their own copy of the build properties, the site builder, the workflows and the
release script, and they drifted. The shared library kit (`co-creative/library-kit`: the `kit` tool and the
`CoCreative.DocSite` package) now holds those parts, and `kit check` in CI fails when a library drifts from it. This
repository also moved from `jhgbrt/graph` to `co-creative/netgraph`.

## What Changes

- **Build.** The version moves to `Directory.Build.props`; `build/Kit.props` and `build/Kit.targets` give the language,
  analyzers, code style, package metadata and package validation. Package versions are central.
- **Tests.** TUnit on Microsoft.Testing.Platform instead of xUnit. Tests of the old site builder that the kit has are
  dropped; the tests of this repository's live graphs, documentation and sample descriptions stay.
- **Site.** `Net.Code.Graph.Site` is a host on `CoCreative.DocSite` with `LiveGraphExtension`; the own builder and theme
  are gone. The site gains a `FOR_AGENTS.md` page and the co-creative header and footer.
- **Workflows and release.** `kit.json` describes the repository; `kit sync` writes the workflows and shared files.
  `tools/ci-extra.sh` keeps the tool smoke test. `kit release` replaces `tools/release.sh`, and `kit site` replaces
  `tools/build-site.sh`.
- **Agents.** `apm.yml` takes the harness package `co-creative-library#v0.7.1`; the rules of this repository move to
  `.apm/instructions/netgraph.instructions.md`, and `AGENTS.md` is compiled.
- **Repository.** Every link points to `github.com/co-creative/netgraph` and `co-creative.github.io/netgraph`.

Not changed: the public API, the file formats, the command surface of the `graph` tool, the package IDs and namespaces,
and the playground's behaviour. The `$id` of the JSON Schemas and the links the tool prints use the new address.
