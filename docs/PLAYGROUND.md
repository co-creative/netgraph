# The playground

The [playground](https://co-creative.github.io/netgraph/playground/) runs Net.Code.Graph in your browser. Type or paste a graph, ask a question about it, and the page shows the answer, the same graph with the answer drawn on it, and the C# and the `graph` command that give that answer. Nothing is installed and nothing is uploaded: the library runs in the page, in WebAssembly.

## Open a graph

The **Sample graph** list holds small graphs from this documentation; `city-routes` opens first. Edit the text, or replace it with your own. The playground reads the text as [`graph view`](VISUALIZATION.md) does: GraphML, DOT, GML, JSON Graph Format, or a CSV or TSV edge list with a header row. It recognizes the format from the text.

The line under the text says what was read, such as the number of vertices and edges, whether the graph is directed, and which edge attribute counts as the weight. When the text cannot be read, it says why. **Download** saves the text under a name with the right extension for the `graph` command.

## Ask a question

The **Question** list has the questions of `graph solve`, such as the shortest path, the connected components, a topological order or a maximum flow. [Typical graph problems](PROBLEMS.md) helps you find the one behind a practical problem. A question that does not apply to the graph is disabled, and its tooltip says why.

Some questions start at a vertex, or go from one vertex to another. Choose them in the lists, or click them in the view.

## Check the answer

Where the library chooses between algorithms, the page names the one it used and why. For the answers that can be checked, a separate checker compares the answer with the graph, and the page shows `verified` with what it proved. See [Checking results](CHECKING_RESULTS.md).

The view beside it is the [interactive graph view](VISUALIZATION.md#what-you-can-do-in-the-view), with the same controls.

## Take it with you

- **C#** is the code that asks this question about this graph, and **Command line** the `graph` command for the downloaded file. **Copy** copies the one you see.
- **Copy link** copies an address that opens the same graph, question and vertices. A graph you typed is inside the address itself, so whoever has the link can read it.
