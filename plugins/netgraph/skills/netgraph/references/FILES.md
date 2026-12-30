<!-- Generated from docs/FILES.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

# Reading and writing files

The library reads and writes graphs in five text formats: GraphML, the Extensible Markup Language (XML) format that yEd, Gephi and NetworkX exchange; DOT, the language of Graphviz; Graph Modelling Language (GML); JSON Graph Format (JGF), a JavaScript Object Notation (JSON) format of the kind web APIs and coding agents produce; and edge lists, tables of comma-separated values (CSV) or tab-separated values (TSV) as databases and spreadsheets export them. All of it is in the `Net.Code.Graph` package, in the namespace `Net.Code.Graph.Serialization`. The `graph` tool and the playground read files with the same code, so a file that the tool opens also opens in your application.

There are two ways in. `GraphReader` and `GraphWriter` work with any file: they detect the format, keep every attribute, and give a graph with string vertex ids. The serializers per format, `GraphMlSerializer`, `DotSerializer` and `GmlSerializer`, write a graph of your own vertex and edge types, with the attributes you select. JGF and edge lists are read and written through `GraphReader` and `GraphWriter` only.

## Read any file

`GraphReader.Read` takes the text of a file and, optionally, its name, whose extension decides the format (`.graphml` or `.xml`, `.dot` or `.gv`, `.gml`, `.json`, `.csv` or `.tsv`); without one, the reader recognises the format from the text. `GraphReader.ReadFile` reads a path. The result is a `GraphDocument`: the graph, directed or undirected as the file says, with `string` vertices and `AttributedEdge` edges, and the attributes of the vertices and of the graph.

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

`GraphWriter.Write(document, format)` writes a document in any of the five formats, with its attributes, so reading and writing converts a file:

```csharp
using Net.Code.Graph.Serialization;

var document = GraphReader.Read("graph { a -- b [weight=2]; b -- c }");

var gml = GraphWriter.Write(document, GraphFormat.Gml);
var copy = GraphReader.Read(gml, GraphFormat.Gml);

Console.WriteLine(copy.Edges[0].Attributes["weight"]); // 2
Console.WriteLine(gml.Split('\n')[1].Trim()); // directed 0
```

The `graph` tool does the same with `graph convert --input roads.dot --to graphml`. An edge list holds only edges, so a conversion to it loses the graph's attributes, the vertex attributes and vertices without edges unless the vertex table is written too, as [Edge lists](#edge-lists) shows.

## JSON Graph Format

A JGF document is one JSON object with a `graph` property. Every key of `graph.nodes` is a vertex, every item of `graph.edges` an edge from its `source` to its `target`, and `graph.directed` says whether the graph is directed, which it is when the property is left out. A node's `label` becomes the vertex attribute `label`, an edge's `id`, `label` and `relation` become edge attributes of those names, and every `metadata` entry becomes an attribute of its vertex or edge. Attributes are strings: a number or a boolean keeps its JSON text, so `"weight": 3` reads as `3`, and a nested object or array is kept as its JSON text. Text that starts with `{` and has a top-level `graph` property is recognised as JGF without a file name.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Serialization;

var document = GraphReader.Read("""
    {
      "graph": {
        "label": "Office network",
        "directed": false,
        "nodes": {
          "Core": { "label": "Core switch" },
          "Server": { "metadata": { "room": "server room" } },
          "Laptop": {}
        },
        "edges": [
          { "source": "Core", "target": "Server", "metadata": { "weight": 1 } },
          { "source": "Core", "target": "Laptop", "metadata": { "weight": 3 } }
        ]
      }
    }
    """);

Console.WriteLine($"{document.Format}, directed: {document.IsDirected}"); // Json, directed: False
Console.WriteLine(document.VertexAttributes["Core"]["label"]); // Core switch
Console.WriteLine(document.InferWeightAttribute()); // weight

var route = document.UndirectedGraph!.ShortestPath("Server", "Laptop", edge => edge.TryGetNumber("weight", out var weight) ? weight : 1);
Console.WriteLine(route); // Server -> Core -> Laptop (cost 4)
```

`GraphWriter.Write(document, GraphFormat.Json)` writes the vertices and edges in the order of the document. It writes vertex labels and edge ids, labels and relations as their own properties and every other attribute as `metadata`, with values that are JSON numbers or booleans written as such, so its output reads back to the same attributes. Only one graph per document is read; JGF hypergraphs and documents with a `graphs` array are not supported. [office-network.json](https://co-creative.github.io/netgraph/graph-theory/dot/office-network.json) is a JGF sample that also opens in the [playground](https://co-creative.github.io/netgraph/playground/?sample=office-network).

## Edge lists

An edge list is a table with a header row and one row per edge. The header must have a `source` and a `target` column, matched ignoring case, and every other column is an edge attribute named by its header, such as `weight` or `capacity`; an empty cell leaves the attribute out. The table is tab-separated when its header line has a tab and no comma, and comma-separated otherwise. Cells follow the usual CSV rules, those of Request for Comments (RFC) 4180: a cell with a delimiter, a quote or a line break is written in double quotes, and a quote inside such a cell is doubled. A row with more or fewer cells than the header is a `FormatException` that names its line. Text without a file name is recognised as an edge list when its first line is such a header.

A table cannot say whether its edges have a direction, so `GraphReader` reads an edge list as directed, the usual meaning for dependencies, flows and routes. `GraphReader.ReadEdgeList(edges, directed: false)` reads it as undirected. A second table, the vertex table, adds what one table of edges cannot hold: vertices without edges and vertex attributes. Its header has an `id` column and a column per vertex attribute, its rows give the order of the vertices, and an edge that names a vertex the vertex table lacks is an error.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Serialization;

var edges = """
    source,target,km,road
    Antwerp,Brussels,45,E19
    Brussels,Liège,97,"E40, E25"
    Antwerp,Liège,122,E313
    """;
var vertices = """
    id,province
    Antwerp,Antwerp
    Brussels,Brussels
    Liège,Liège
    Ghent,East Flanders
    """;

var document = GraphReader.ReadEdgeList(edges, vertices, directed: false);

Console.WriteLine($"{document.Format}, directed: {document.IsDirected}"); // EdgeList, directed: False
Console.WriteLine(string.Join(", ", document.Vertices)); // Antwerp, Brussels, Liège, Ghent
Console.WriteLine(document.Edges[1].Attributes["road"]); // E40, E25
Console.WriteLine(document.VertexAttributes["Ghent"]["province"]); // East Flanders
```

`GraphWriter.Write(document, GraphFormat.EdgeList)` writes a comma-separated table with `source`, `target` and the edge attribute names in the order they first appear, quoting cells where needed. `GraphWriter.WriteVertexTable(document)` writes the vertex table that goes with it. Neither records the direction, so pass it again when you read the tables back:

```csharp
using Net.Code.Graph.Serialization;

var document = GraphReader.Read("graph { a -- b [weight=2]; c [color=red] }");

var edges = GraphWriter.Write(document, GraphFormat.EdgeList);
var vertices = GraphWriter.WriteVertexTable(document);
var copy = GraphReader.ReadEdgeList(edges, vertices, directed: document.IsDirected);

Console.WriteLine(edges.Split('\n')[1]); // a,b,2
Console.WriteLine(string.Join(", ", copy.Vertices)); // a, b, c
Console.WriteLine(copy.VertexAttributes["c"]["color"]); // red
```

The `graph` tool reads an edge list with `--input`, as undirected with `--undirected`, and with a vertex table with `--vertices`; `graph convert --to edge-list --vertices-output` writes both tables. [project-references.csv](https://co-creative.github.io/netgraph/graph-theory/dot/project-references.csv), the project reference graph of this library's own solution, is an edge list sample that also opens in the [playground](https://co-creative.github.io/netgraph/playground/?sample=project-references).

## Formats

**GraphML.** The reader handles one `<graph>` per document, with `edgedefault` `directed` or `undirected`, nodes, edges and data keys for the graph, nodes and edges. [GraphML](https://co-creative.github.io/netgraph/GRAPHML.md) describes `GraphMlSerializer`, which reads into your own vertex and edge types.

**DOT.** The reader follows the grammar of Graphviz: `graph` and `digraph`, `strict` (which merges parallel edges), node, edge and attribute statements, chains such as `a -> b -> c`, named and anonymous subgraphs, also as edge ends (`a -> { b c }`), default `node` and `edge` attributes that apply to what follows in their subgraph, ports (ignored), quoted strings joined with `+`, HTML strings and comments. The attributes of subgraphs are not kept. [Graphviz DOT](https://co-creative.github.io/netgraph/GRAPHVIZ.md) describes `DotSerializer`.

**GML.** The reader takes a `graph [ ... ]` record with `directed`, `node [ id ... ]` and `edge [ source ... target ... ]` records and their scalar attributes; the `id` of a node is its vertex id. `GmlSerializer.WriteDirected` and `WriteUndirected` write a graph with the attributes that `GmlWriteOptions` selects. Numbers are written as numbers, other values as quoted strings in which a quote, an ampersand and any non-ASCII character are written as HTML entities, as GML requires. Attribute names must be letters and digits, starting with a letter.

**JSON Graph Format and edge lists.** The two sections above describe them.

Invalid text throws `FormatException`. Text in an unknown format, or a GraphML feature outside the supported subset, such as several graphs in one document or hyperedges, throws `NotSupportedException`.

## See also

- [GraphML](https://co-creative.github.io/netgraph/GRAPHML.md) and [Graphviz DOT](https://co-creative.github.io/netgraph/GRAPHVIZ.md), the serializers for your own types
- [The graph command](https://co-creative.github.io/netgraph/CLI.md), which reads, converts and draws these files, and turns .NET solutions into graphs
