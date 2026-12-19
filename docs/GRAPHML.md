# GraphML

GraphML is an Extensible Markup Language (XML) format for graphs that most graph tools can read and write, such as yEd, Gephi and NetworkX. `GraphMlSerializer`, in the namespace `Net.Code.Graph.Serialization.GraphMl`, writes a graph to a GraphML string and reads one back, with or without the data attached to vertices and edges. To read any GraphML, DOT, GML or JSON Graph Format file, or an edge list, into a graph of strings with all its attributes, use `GraphReader`, described in [Reading and writing files](FILES.md).

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Serialization.GraphMl;

var graph = Graph.CreateDirected<string>([("A", "B"), ("B", "C")]);

var xml = GraphMlSerializer.WriteDirected(graph, vertex => vertex);
var copy = GraphMlSerializer.ReadDirected(xml, id => id, StringComparer.Ordinal);

Console.WriteLine($"{copy.VertexCount} vertices, {copy.EdgeCount} edges"); // 3 vertices, 2 edges
```

## Methods

| Method | Does |
|---|---|
| `WriteDirected(graph, vertexId)`, `WriteUndirected(graph, vertexId)` | Write a graph; `vertexId` turns a vertex into its GraphML id. |
| `WriteDirected(graph, vertexId, options)`, `WriteUndirected(graph, vertexId, options)` | Write a graph with data, described by `GraphMlWriteOptions`. |
| `ReadDirected(xml, vertexFactory, comparer)`, `ReadUndirected(xml, vertexFactory, comparer)` | Read a graph of `Edge<TVertex>` edges; `vertexFactory` turns an id into a vertex. |
| `ReadDirectedWithData(xml, vertexFactory, edgeFactory, comparer)`, `ReadUndirectedWithData(...)` | Read a graph with your own vertex and edge types, built from their data. Returns `GraphMlReadResult<TGraph>`. |

## Data

GraphML attaches data through keys. A `GraphMlDataKey` has an id, a target (`Graph`, `Node`, `Edge` or `All`), an attribute name and an attribute type. To write data, list the keys in `GraphMlWriteOptions.DataKeys` and give the values as dictionaries from key id to text: `GraphData` for the graph, `VertexDataSelector` for each vertex and `EdgeDataSelector` for each edge. Every key a value uses must be declared, for a target that allows it.

To read data, the factories of `ReadDirectedWithData` and `ReadUndirectedWithData` receive each element's values as a dictionary from key id to text, and build the vertex or edge from them. The result holds the `Graph`, the declared `DataKeys` and the `GraphData`.

## Supported GraphML

The serializer handles documents with the root element `<graphml xmlns="http://graphml.graphdrawing.org/xmlns">` and exactly one `<graph>`, whose `edgedefault` is `directed` or `undirected` to match the method. Nodes are `<node id="...">` and edges `<edge source="..." target="...">`; the writer numbers edges `e0`, `e1` and so on.

The writer throws `ArgumentException` when a vertex id is empty or used twice, or when data uses a key that is not declared for its target. The reader throws `FormatException` when the XML is malformed, a node id is missing or repeated, an edge refers to a node that does not exist, a factory returns `null`, or data uses a key that is not declared for its target. It throws `NotSupportedException` for GraphML features outside this subset: several graphs in one document, hyperedges, ports and endpoints.

## See also

- [Reading and writing files](FILES.md), for any format and for converting between them
- [Graphviz DOT](GRAPHVIZ.md), for drawing graphs
- [The graph tool](GRAPH_CLI.md), which reads GraphML, DOT, GML and JSON Graph Format files and edge lists
