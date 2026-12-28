# Install

Net.Code.Graph ships as NuGet packages for your .NET projects and as `graph`, a .NET global tool for graph files. Both need the .NET 11 SDK. To try the library without installing anything, the [playground](https://co-creative.github.io/netgraph/playground/) runs it in your browser.

## Add the package

Add the core package to a project:

```bash
dotnet add package Net.Code.Graph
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
| [Net.Code.Graph](https://www.nuget.org/packages/Net.Code.Graph) | Graph types, algorithms, implicit search, and reading and writing GraphML, DOT, GML, JSON Graph Format and edge lists. |
| [Net.Code.Graph.Visualization](https://www.nuget.org/packages/Net.Code.Graph.Visualization) | The interactive HTML graph view, for applications that show their own graphs. |
| [Net.Code.Graph.Msagl](https://www.nuget.org/packages/Net.Code.Graph.Msagl) | Layouts computed by Microsoft Automatic Graph Layout (MSAGL), read back as vertex positions and edge routes, and a Scalable Vector Graphics (SVG) writer. See [Layout with MSAGL](MSAGL.md). |

## The graph command

The `graph` tool reads GraphML, DOT, GML and JSON Graph Format files and edge lists, and can inspect them, convert them, run algorithms on them and open them as an interactive page. The install scripts check for the .NET 11 SDK, then install the tool, or update it when it is already installed:

```powershell tab="Windows"
irm https://co-creative.github.io/netgraph/install.ps1 | iex
```

```bash tab="Linux and macOS"
curl -fsSL https://co-creative.github.io/netgraph/install.sh | bash
```

```bash tab=".NET CLI"
dotnet tool install --global Net.Code.Graph.Tool
```

The scripts run the .NET CLI command shown in the last tab, so you can also run it yourself. Read [install.ps1](install.ps1) or [install.sh](install.sh) before piping them into a shell.

Check the installation with `graph --help`, then open your first graph:

```bash
graph view route-map.dot
```

[route-map.dot](graph-theory/dot/route-map.dot) is one of the sample graphs of the [graph theory course](graph-theory/README.md); every sample can be downloaded from the chapter that uses it. The [graph command page](CLI.md) lists every command.

## Versions

Net.Code.Graph follows semantic versioning from 1.0.0 on: a minor or patch version never breaks code that compiles against an earlier 1.x version, and a change that does needs a new major version. The [release notes](RELEASE_NOTES.md) say what each version contains and list every change that affects existing code. This site describes the latest version.

## Where to go next

The [quickstart](QUICKSTART.md) builds a graph and runs the common algorithms. If graphs are new to you, the [graph theory course](graph-theory/README.md) explains each concept from a concrete question.
