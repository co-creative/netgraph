#!/usr/bin/env bash
# Installs or updates the `graph` command-line tool (NuGet package Net.Code.Graph.Tool).
# Usage: curl -fsSL https://jhgbrt.github.io/graph/install.sh | bash
set -euo pipefail

package="Net.Code.Graph.Tool"
required_major=11

if ! command -v dotnet >/dev/null 2>&1; then
  echo "The .NET SDK was not found. Install the .NET ${required_major} SDK from https://dot.net/download and run this script again." >&2
  exit 1
fi

if ! dotnet --list-sdks | awk -F. -v req="$required_major" '$1 >= req { found = 1 } END { exit !found }'; then
  echo "The graph tool needs the .NET ${required_major} SDK or later. Install it from https://dot.net/download and run this script again." >&2
  exit 1
fi

if dotnet tool list --global | grep -qi "^${package}[[:space:]]"; then
  echo "Updating ${package}..."
  dotnet tool update --global "$package" --prerelease
else
  echo "Installing ${package}..."
  dotnet tool install --global "$package" --prerelease
fi

tools_dir="$HOME/.dotnet/tools"
case ":$PATH:" in
  *":$tools_dir:"*) ;;
  *) echo "Add $tools_dir to your PATH (for example in ~/.bashrc or ~/.zshrc) to run 'graph'." ;;
esac
echo "Done. Try: graph --help"
