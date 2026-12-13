# Reading and writing files

The library reads and writes graphs in three text formats: GraphML, the Extensible Markup Language (XML) format that yEd, Gephi and NetworkX exchange; DOT, the language of Graphviz; and Graph Modelling Language (GML). All of it is in the `Net.Code.Graph` package, in the namespace `Net.Code.Graph.Serialization`. The `graph` tool and the playground read files with the same code, so a file that the tool opens also opens in your application.

There are two ways in. `GraphReader` and `GraphWriter` work with any file: they detect the format, keep every attribute, and give a graph with string vertex ids. The serializers per format, `GraphMlSerializer`, `DotSerializer` and `GmlSerializer`, write a graph of your own vertex and edge types, with the attributes you select.

## Read any file

`GraphReader.Read` takes the text of a file and, optionally, its name, whose extension decides the format; without one, the reader recognises the format from the text. `GraphReader.ReadFile` reads a path. The result is a `GraphDocument`: the graph, directed or undirected as the file says, with `string` vertices and `AttributedEdge` edges, and the attributes of the vertices and of the graph.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Serialization;

var document = GraphReader.Read("""
    digraph roads {
      node [shape=box]
      Antwerp -> Brussels [km=45]
      Brussels -> Liège [km=97]
      Antwerp -> Liège [km=122]
    }
    """);

Console.WriteLine($"{document.Format}, directed: {document.IsDirected}"); // Dot, directed: True
Console.WriteLine(document.VertexAttributes["Brussels"]["shape"]); // box

var route = document.DirectedGraph!.ShortestPath("Antwerp", "Liège", edge => double.Parse(edge.Attributes["km"]));
Console.WriteLine(route); // Antwerp -> Liège (cost 122)
```

`AttributedEdge.TryGetNumber(name, out value)` reads an attribute as a number written with a dot, whatever the culture of the machine. `GraphDocument.InferWeightAttribute()` returns `weight` when every edge has a numeric `weight` attribute, which is the rule the `graph` tool follows when no weight is named. In GraphML, attributes are named by the `attr.name` of their key, so `<key id="d0" attr.name="weight">` gives an edge a `weight` attribute; the keys themselves are in `DataKeys`.

## Convert between formats

`GraphWriter.Write(document, format)` writes a document in any of the three formats, with its attributes, so reading and writing converts a file:

```csharp
using Net.Code.Graph.Serialization;

var document = GraphReader.Read("graph { a -- b [weight=2]; b -- c }");

var gml = GraphWriter.Write(document, GraphFormat.Gml);
var copy = GraphReader.Read(gml, GraphFormat.Gml);

Console.WriteLine(copy.Edges[0].Attributes["weight"]); // 2
Console.WriteLine(gml.Split('\n')[1].Trim()); // directed 0
```

The `graph` tool does the same with `graph convert --input roads.dot --to graphml`.

## Formats

**GraphML.** The reader handles one `<graph>` per document, with `edgedefault` `directed` or `undirected`, nodes, edges and data keys for the graph, nodes and edges. [GraphML](GRAPHML.md) describes `GraphMlSerializer`, which reads into your own vertex and edge types.

**DOT.** The reader follows the grammar of Graphviz: `graph` and `digraph`, `strict` (which merges parallel edges), node, edge and attribute statements, chains such as `a -> b -> c`, named and anonymous subgraphs, also as edge ends (`a -> { b c }`), default `node` and `edge` attributes that apply to what follows in their subgraph, ports (ignored), quoted strings joined with `+`, HTML strings and comments. The attributes of subgraphs are not kept. [Graphviz DOT](GRAPHVIZ.md) describes `DotSerializer`.

**GML.** The reader takes a `graph [ ... ]` record with `directed`, `node [ id ... ]` and `edge [ source ... target ... ]` records and their scalar attributes; the `id` of a node is its vertex id. `GmlSerializer.WriteDirected` and `WriteUndirected` write a graph with the attributes that `GmlWriteOptions` selects. Numbers are written as numbers, other values as quoted strings in which a quote, an ampersand and any non-ASCII character are written as HTML entities, as GML requires. Attribute names must be letters and digits, starting with a letter.

Invalid text throws `FormatException`. Text in an unknown format, or a GraphML feature outside the supported subset, such as several graphs in one document or hyperedges, throws `NotSupportedException`.

## See also

- [GraphML](GRAPHML.md) and [Graphviz DOT](GRAPHVIZ.md), the serializers for your own types
- [The graph tool](GRAPH_CLI.md), which reads, converts and draws these files
