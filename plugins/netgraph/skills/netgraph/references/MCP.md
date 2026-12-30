<!-- Generated from docs/MCP.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

# The graph MCP server

An agent host that speaks the Model Context Protocol (MCP), such as Claude Code, Visual Studio Code with GitHub Copilot, or Codex, can call the tool directly instead of through a shell. `graph mcp` runs the server: the host starts it, lists its tools with their inputs, and calls them with JSON. Each tool matches a command and returns the JSON object that command prints with `--json`, so everything in [Using the graph command from an agent](AI_AGENTS.md) applies unchanged: `questions`, `inspect`, `solve`, `run`, `verify`, `convert`, `generate` and `schema`, and `view` when writing is allowed. A tool takes the graph as `graph` text, which spares the agent a temporary file, or as the `path` of a file in the workspace, and an error comes back as the same `error` object with its code and hint. The server also offers the command reference, the question catalogue, the JSON schemas and [Checking results](CHECKING_RESULTS.md) as resources, and a prompt, `analyze-graph`, that sets the loop of that page.

## Configure a host

For Claude Code, register the installed tool with `claude mcp add graph -- graph mcp`, or commit a `.mcp.json` file at the root of the repository so that everyone who works on it gets the server:

```json
{
  "mcpServers": {
    "graph": {
      "type": "stdio",
      "command": "graph",
      "args": ["mcp", "--root", "."]
    }
  }
}
```

For Visual Studio Code, the same server goes into `.vscode/mcp.json`:

```json
{
  "servers": {
    "graph": {
      "type": "stdio",
      "command": "graph",
      "args": ["mcp", "--root", "${workspaceFolder}"]
    }
  }
}
```

## What the agent can and cannot do

The server reads only below `--root`, by default the directory it starts in, and refuses a path that leads outside it, through `..` or through a link. It writes nothing unless `--allow-write` is given; then the `view` tool writes HTML pages under the root and replaces an existing file only when the call sets `force`. It never opens a browser: the agent gives the person the page's path. `--max-vertices` (100,000 by default) refuses larger graphs before any algorithm runs, and `--timeout` (30 seconds) ends a call that takes longer with a `runtime-error`. [The graph command](https://co-creative.github.io/netgraph/CLI.md#mcp) lists the options.
