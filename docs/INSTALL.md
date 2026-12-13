# Install

Net.Code.Graph has two parts you can install: the library, a set of NuGet packages for your own .NET projects, and `graph`, a .NET global tool for working with graph files from a terminal. Both need the .NET 11 SDK. Nothing needs installing to try the library: the [playground](https://jhgbrt.github.io/graph/playground/) runs it in your browser.

Net.Code.Graph is 0.x alpha software. Every package is a prerelease and the API can still change between versions; the [release notes](RELEASE_NOTES.md) list every change that affects existing code.

## The library

Add the core package to a project:

```bash
dotnet add package Net.Code.Graph --prerelease
```

Then bring the algorithms into scope with one `using`:

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string>([("build", "test"), ("test", "ship")]);
Console.WriteLine(string.Join(" -> ", graph.TopologicalSort().Order)); // build -> test -> ship
```

The other packages are optional and build on the core package:

| Package | What it contains |
|---|---|
| [Net.Code.Graph](https://www.nuget.org/packages/Net.Code.Graph) | Graph types, algorithms, implicit search, and GraphML reading and writing. |
| [Net.Code.Graph.Visualization](https://www.nuget.org/packages/Net.Code.Graph.Visualization) | The interactive HTML graph view, for applications that show their own graphs. |
| [Net.Code.Graph.Graphviz](https://www.nuget.org/packages/Net.Code.Graph.Graphviz) | Writing graphs as Graphviz DOT. |
This site describes the latest version; the [release notes](RELEASE_NOTES.md) list what each version contains. A bridge to Microsoft Automatic Graph Layout (MSAGL) is planned; see [What's next](ROADMAP.md).

## The graph tool

The `graph` tool reads GraphML, DOT and GML files and can inspect them, convert them, run algorithms on them and open them as an interactive page. The install scripts check for the .NET 11 SDK, then install the tool, or update it when it is already installed:

```powershell tab="Windows"
irm https://jhgbrt.github.io/graph/install.ps1 | iex
```

```bash tab="Linux and macOS"
curl -fsSL https://jhgbrt.github.io/graph/install.sh | bash
```

```bash tab=".NET CLI"
dotnet tool install --global Net.Code.Graph.Tool --prerelease
```

The scripts run the .NET CLI command shown in the last tab, so you can also run it yourself. Read [install.ps1](install.ps1) or [install.sh](install.sh) before piping them into a shell.

To try a change in the tool before it is released, pack and install it from a clone of the repository:

```bash
dotnet pack src/Net.Code.Graph.Tool -c Release -o artifacts
dotnet tool update --global Net.Code.Graph.Tool --prerelease --add-source artifacts
```

Check the installation with `graph --help`, then open your first graph:

```bash
graph view route-map.dot
```

[route-map.dot](graph-theory/dot/route-map.dot) is one of the sample graphs of the [graph theory course](graph-theory/README.md); every sample can be downloaded from the chapter that uses it. The [graph tool reference](GRAPH_CLI.md) lists every command.

## Where to go next

The [quickstart](QUICKSTART.md) builds a graph and runs the common algorithms in a few minutes. If graphs are new to you, the [graph theory course](graph-theory/README.md) explains each concept from a concrete question.
