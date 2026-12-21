#!/usr/bin/env bash
# The checks of this repository that the library kit's CI does not run; ci.yml and release.yml run it after the build
# and the tests (see the kit's RELEASING.md). Run it from the repository root: bash tools/ci-extra.sh
set -euo pipefail

# Tool smoke test. The tool exits with 129 after --help, as 1.0.0 did, so it runs a real command.
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -c Release --no-build -- inspect --input docs/graph-theory/dot/route-map.dot
