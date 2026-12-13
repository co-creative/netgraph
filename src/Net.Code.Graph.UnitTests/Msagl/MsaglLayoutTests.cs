using System.Globalization;
using System.Xml.Linq;
using Microsoft.Msagl.Layout.MDS;
using Microsoft.Msagl.Miscellaneous;
using Net.Code.Graph.Msagl;

namespace Net.Code.Graph.UnitTests.Msagl;

public sealed class MsaglLayoutTests
{
    private const double Tolerance = 1.5;

    private readonly record struct StructVertex(int Id, string Name);

    private readonly record struct StructEdge(StructVertex Source, StructVertex Target) : IEdge<StructVertex>;

    private sealed record ClassVertex(string Name);

    private sealed class ClassEdge(ClassVertex source, ClassVertex target) : IEdge<ClassVertex>
    {
        public ClassVertex Source { get; } = source;

        public ClassVertex Target { get; } = target;
    }

    public static TheoryData<MsaglLayoutAlgorithm, MsaglEdgeRouting> Combinations()
    {
        var data = new TheoryData<MsaglLayoutAlgorithm, MsaglEdgeRouting>();
        foreach (var algorithm in Enum.GetValues<MsaglLayoutAlgorithm>())
        {
            foreach (var routing in Enum.GetValues<MsaglEdgeRouting>())
            {
                data.Add(algorithm, routing);
            }
        }

        return data;
    }

    private static DirectedAdjacencyGraph<string, Edge<string>> Dag() =>
        Graph.CreateDirected<string, Edge<string>>(
        [
            new("a", "b"),
            new("a", "c"),
            new("b", "d"),
            new("c", "d"),
            new("d", "e"),
        ]);

    [Theory]
    [MemberData(nameof(Combinations))]
    public void Every_vertex_and_edge_is_placed_inside_the_layout(MsaglLayoutAlgorithm algorithm, MsaglEdgeRouting routing)
    {
        // Parallel edges and a self-loop on top of the DAG.
        var graph = Dag();
        graph.AddEdge(new Edge<string>("a", "b"));
        graph.AddEdge(new Edge<string>("e", "e"));

        var layout = graph.ComputeLayout(new MsaglLayoutOptions<string> { Algorithm = algorithm, EdgeRouting = routing });

        Assert.True(layout.IsDirected);
        Assert.Equal(graph.Vertices, layout.Vertices.Select(vertex => vertex.Vertex));
        Assert.Equal(graph.Edges, layout.Edges.Select(edge => edge.Edge));
        Assert.True(layout.Size.Width > 0 && layout.Size.Height > 0);
        foreach (var vertex in layout.Vertices)
        {
            AssertInside(layout.Size, vertex.TopLeft);
            AssertInside(layout.Size, new LayoutPoint(vertex.TopLeft.X + vertex.Size.Width, vertex.TopLeft.Y + vertex.Size.Height));
        }

        foreach (var edge in layout.Edges)
        {
            Assert.NotEmpty(edge.Route);
            for (var i = 1; i < edge.Route.Count; i++)
            {
                AssertNear(edge.Route[i - 1].End, edge.Route[i].Start);
            }

            foreach (var piece in edge.Route)
            {
                AssertInside(layout.Size, piece.Start);
                AssertInside(layout.Size, piece.End);
            }

            AssertOnBoundary(layout.GetVertex(edge.Edge.Source), edge.Start);
            AssertOnBoundary(layout.GetVertex(edge.Edge.Target), edge.End);
        }
    }

    [Theory]
    [InlineData(LayoutDirection.TopToBottom)]
    [InlineData(LayoutDirection.LeftToRight)]
    [InlineData(LayoutDirection.BottomToTop)]
    [InlineData(LayoutDirection.RightToLeft)]
    public void Layered_layout_places_every_source_before_its_target_in_the_chosen_direction(LayoutDirection direction)
    {
        var graph = Dag();

        var layout = graph.ComputeLayout(new MsaglLayoutOptions<string> { Direction = direction });

        foreach (var edge in graph.Edges)
        {
            var source = layout.GetVertex(edge.Source).Center;
            var target = layout.GetVertex(edge.Target).Center;
            var progress = direction switch
            {
                LayoutDirection.TopToBottom => target.Y - source.Y,
                LayoutDirection.BottomToTop => source.Y - target.Y,
                LayoutDirection.LeftToRight => target.X - source.X,
                _ => source.X - target.X,
            };
            Assert.True(progress > 0, $"{edge.Source} -> {edge.Target} does not point {direction}.");
        }
    }

    [Theory]
    [InlineData(MsaglLayoutAlgorithm.Layered)]
    [InlineData(MsaglLayoutAlgorithm.MultidimensionalScaling)]
    [InlineData(MsaglLayoutAlgorithm.ForceDirected)]
    public void Same_graph_and_options_give_the_same_layout(MsaglLayoutAlgorithm algorithm)
    {
        var graph = RandomGraph();
        foreach (var routing in new[] { MsaglEdgeRouting.Automatic, MsaglEdgeRouting.StraightLines, MsaglEdgeRouting.Rectilinear })
        {
            var options = new MsaglLayoutOptions<int> { Algorithm = algorithm, EdgeRouting = routing };

            Assert.Equal(graph.ComputeLayout(options).ToSvg(), graph.ComputeLayout(options).ToSvg());
        }
    }

    [Theory]
    [InlineData(MsaglLayoutAlgorithm.Layered)]
    [InlineData(MsaglLayoutAlgorithm.MultidimensionalScaling)]
    [InlineData(MsaglLayoutAlgorithm.ForceDirected)]
    public void Spline_routing_keeps_the_vertex_positions(MsaglLayoutAlgorithm algorithm)
    {
        var graph = RandomGraph();
        var options = new MsaglLayoutOptions<int> { Algorithm = algorithm, EdgeRouting = MsaglEdgeRouting.Splines };

        Assert.Equal(graph.ComputeLayout(options).Vertices, graph.ComputeLayout(options).Vertices);
    }

    private static DirectedAdjacencyGraph<int, Edge<int>> RandomGraph()
    {
        var random = new Random(3);
        var graph = Graph.CreateDirected<int, Edge<int>>();
        for (var i = 0; i < 40; i++)
        {
            graph.AddVertex(i);
        }

        for (var i = 0; i < 80; i++)
        {
            int source = random.Next(40), target = random.Next(40);
            if (source != target)
            {
                graph.AddEdge(new Edge<int>(source, target));
            }
        }

        return graph;
    }

    [Fact]
    public void Seed_changes_the_layered_ordering_and_is_repeatable()
    {
        var random = new Random(5);
        var graph = Graph.CreateDirected<int, Edge<int>>();
        for (var i = 0; i < 60; i++)
        {
            int source = random.Next(30), target = random.Next(30);
            if (source < target)
            {
                graph.AddEdge(new Edge<int>(source, target));
            }
        }

        var svgs = Enumerable.Range(1, 4).Select(seed => graph.ComputeLayout(new MsaglLayoutOptions<int> { Seed = seed }).ToSvg()).ToList();

        Assert.Equal(svgs[0], graph.ComputeLayout(new MsaglLayoutOptions<int> { Seed = 1 }).ToSvg());
        Assert.True(svgs.Distinct().Count() > 1);
    }

    [Fact]
    public void Undirected_graph_is_laid_out_without_arrowheads()
    {
        var graph = Graph.CreateUndirected<ClassVertex, ClassEdge>();
        ClassVertex a = new("a"), b = new("b"), c = new("c"), lonely = new("lonely");
        graph.AddEdge(new ClassEdge(a, b));
        graph.AddEdge(new ClassEdge(b, c));
        graph.AddEdge(new ClassEdge(c, a));
        graph.AddVertex(lonely);

        var layout = graph.ComputeLayout(new MsaglLayoutOptions<ClassVertex>
        {
            Algorithm = MsaglLayoutAlgorithm.MultidimensionalScaling,
            VertexLabel = vertex => vertex.Name,
        });

        Assert.False(layout.IsDirected);
        Assert.Equal(4, layout.Vertices.Count);
        Assert.Equal("lonely", layout.GetVertex(lonely).Label);
        Assert.Same(graph.Edges.First(), layout.Edges[0].Edge);
        Assert.DoesNotContain("marker", layout.ToSvg(), StringComparison.Ordinal);
    }

    [Fact]
    public void Record_struct_vertices_and_edges_keep_parallel_edges_apart()
    {
        StructVertex x = new(1, "x"), y = new(2, "y");
        var graph = Graph.CreateDirected<StructVertex, StructEdge>([new(x, y), new(x, y)]);

        var layout = graph.ComputeLayout(new MsaglLayoutOptions<StructVertex> { VertexLabel = vertex => vertex.Name });

        Assert.Equal(2, layout.Edges.Count);
        Assert.All(layout.Edges, edge => Assert.Equal(new StructEdge(x, y), edge.Edge));
        Assert.NotEqual(layout.Edges[0].Route, layout.Edges[1].Route);
        Assert.Equal("y", layout.GetVertex(new StructVertex(2, "y")).Label);
    }

    [Fact]
    public void Vertex_size_and_label_come_from_the_selectors()
    {
        var graph = Graph.CreateDirected<int, Edge<int>>([new(1, 2)]);

        var layout = graph.ComputeLayout(new MsaglLayoutOptions<int>
        {
            VertexLabel = vertex => $"v{vertex}",
            VertexSize = vertex => new LayoutSize(40 * vertex, 20),
        });

        Assert.Equal(new LayoutSize(40, 20), layout.GetVertex(1).Size);
        Assert.Equal(new LayoutSize(80, 20), layout.GetVertex(2).Size);
        Assert.Equal("v2", layout.GetVertex(2).Label);
    }

    [Fact]
    public void Default_vertex_box_fits_the_label()
    {
        var graph = Graph.CreateDirected<string, Edge<string>>([new("a", "a much longer label")]);

        var layout = graph.ComputeLayout();

        Assert.Equal(MsaglLayoutOptions<string>.DefaultVertexHeight, layout.GetVertex("a").Size.Height);
        Assert.True(layout.GetVertex("a much longer label").Size.Width > layout.GetVertex("a").Size.Width);
    }

    [Fact]
    public void Empty_and_single_vertex_graphs_are_laid_out()
    {
        var empty = Graph.CreateDirected<int, Edge<int>>().ComputeLayout();
        Assert.Empty(empty.Vertices);
        Assert.Equal(default, empty.Size);

        var single = Graph.CreateDirected<int, Edge<int>>();
        single.AddVertex(7);
        var layout = single.ComputeLayout();
        var vertex = Assert.Single(layout.Vertices);
        Assert.Equal(new LayoutPoint(layout.Size.Width / 2, layout.Size.Height / 2), vertex.Center);
    }

    [Fact]
    public void Expert_path_runs_msagl_on_the_geometry_graph_and_reads_it_back()
    {
        var graph = Dag();
        var geometry = graph.ToGeometryGraph();

        Assert.Equal(5, geometry.Nodes.Count);
        Assert.Equal(graph.Vertices, geometry.Nodes.Select(node => node.UserData));

        LayoutHelpers.CalculateLayout(geometry, new MdsLayoutSettings { RemoveOverlaps = true }, null);
        var layout = MsaglLayout.ReadLayout<string, Edge<string>>(geometry, isDirected: true, vertex => vertex.ToUpperInvariant());

        Assert.Equal("A", layout.GetVertex("a").Label);
        Assert.Equal(graph.Edges, layout.Edges.Select(edge => edge.Edge));
    }

    [Fact]
    public void Reading_a_geometry_graph_that_was_not_laid_out_fails()
    {
        var geometry = Dag().ToGeometryGraph();

        var exception = Assert.Throws<ArgumentException>(() => MsaglLayout.ReadLayout<string, Edge<string>>(geometry, isDirected: true));
        Assert.Equal("geometryGraph", exception.ParamName);
        Assert.Throws<ArgumentException>(() => MsaglLayout.ReadLayout<int, Edge<int>>(geometry, isDirected: true));
    }

    [Fact]
    public void Svg_draws_every_vertex_and_edge_with_invariant_numbers()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("nl-BE");
        try
        {
            var graph = Graph.CreateDirected<string, Edge<string>>([new("<a>", "b & c")]);
            var svg = graph.ComputeLayout(new MsaglLayoutOptions<string> { VertexSize = _ => new LayoutSize(30.25, 20.5) }).ToSvg();

            var document = XDocument.Parse(svg);
            XNamespace ns = "http://www.w3.org/2000/svg";
            Assert.Equal(2, document.Descendants(ns + "rect").Count());
            Assert.Equal(["<a>", "b & c"], document.Descendants(ns + "text").Select(text => text.Value));
            var path = Assert.Single(document.Descendants(ns + "g").Descendants(ns + "path"));
            Assert.Equal("url(#arrow)", path.Attribute("marker-end")?.Value);
            Assert.Equal("30.25", document.Descendants(ns + "rect").First().Attribute("width")?.Value);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Cancelled_token_stops_the_layout()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => Dag().ComputeLayout(cancellationToken: cancellation.Token));
        Assert.Throws<OperationCanceledException>(() =>
            Graph.CreateUndirected<int, Edge<int>>([new(1, 2)]).ComputeLayout(cancellationToken: cancellation.Token));
    }

    [Theory]
    [InlineData(MsaglLayoutAlgorithm.Layered)]
    [InlineData(MsaglLayoutAlgorithm.MultidimensionalScaling)]
    [InlineData(MsaglLayoutAlgorithm.ForceDirected)]
    public void Cancelling_during_the_layout_stops_it(MsaglLayoutAlgorithm algorithm)
    {
        var random = new Random(1);
        var graph = Graph.CreateDirected<int, Edge<int>>();
        for (var i = 0; i < 6000; i++)
        {
            int source = random.Next(3000), target = random.Next(3000);
            if (source != target)
            {
                graph.AddEdge(new Edge<int>(source, target));
            }
        }

        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        var exception = Assert.ThrowsAny<OperationCanceledException>(() =>
            graph.ComputeLayout(new MsaglLayoutOptions<int> { Algorithm = algorithm }, cancellation.Token));
        Assert.Equal(cancellation.Token, exception.CancellationToken);
        Assert.NotNull(exception.InnerException); // MSAGL stopped, rather than the check before it started.
    }

    [Theory]
    [InlineData(LayoutDirection.TopToBottom)]
    [InlineData(LayoutDirection.LeftToRight)]
    [InlineData(LayoutDirection.BottomToTop)]
    [InlineData(LayoutDirection.RightToLeft)]
    public void Wide_boxes_keep_their_size_and_do_not_overlap_in_every_direction(LayoutDirection direction)
    {
        var size = new LayoutSize(90, 20);

        var layout = RandomGraph().ComputeLayout(new MsaglLayoutOptions<int> { Direction = direction, VertexSize = _ => size });

        Assert.All(layout.Vertices, vertex => Assert.Equal(size, vertex.Size));
        for (var a = 0; a < layout.Vertices.Count; a++)
        {
            for (var b = a + 1; b < layout.Vertices.Count; b++)
            {
                var dx = Math.Abs(layout.Vertices[a].Center.X - layout.Vertices[b].Center.X);
                var dy = Math.Abs(layout.Vertices[a].Center.Y - layout.Vertices[b].Center.Y);
                Assert.False(dx < size.Width - 0.01 && dy < size.Height - 0.01, $"Vertices {a} and {b} overlap.");
            }
        }

        foreach (var edge in layout.Edges)
        {
            AssertOnBoundary(layout.GetVertex(edge.Edge.Source), edge.Start);
            AssertOnBoundary(layout.GetVertex(edge.Edge.Target), edge.End);
        }
    }

    [Fact]
    public void Arguments_are_validated()
    {
        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<int, Edge<int>>)null!).ComputeLayout());
        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyUndirectedGraph<int, Edge<int>>)null!).ComputeLayout());
        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<int, Edge<int>>)null!).ToGeometryGraph());
        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyUndirectedGraph<int, Edge<int>>)null!).ToGeometryGraph());
        Assert.Throws<ArgumentNullException>(() => MsaglLayout.ReadLayout<int, Edge<int>>(null!, isDirected: true));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MsaglLayoutOptions<int> { Algorithm = (MsaglLayoutAlgorithm)3 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new MsaglLayoutOptions<int> { Direction = (LayoutDirection)(-1) });
        Assert.Throws<ArgumentOutOfRangeException>(() => new MsaglLayoutOptions<int> { EdgeRouting = (MsaglEdgeRouting)4 });

        var graph = Graph.CreateDirected<int, Edge<int>>([new(1, 2)]);
        var exception = Assert.Throws<ArgumentException>(() => graph.ComputeLayout(new MsaglLayoutOptions<int> { VertexSize = _ => new LayoutSize(0, 10) }));
        Assert.Equal("options", exception.ParamName);
        Assert.Throws<ArgumentException>(() => graph.ComputeLayout(new MsaglLayoutOptions<int> { VertexSize = _ => new LayoutSize(10, double.NaN) }));

        var layout = graph.ComputeLayout();
        Assert.Throws<KeyNotFoundException>(() => layout.GetVertex(3));
        Assert.False(layout.TryGetVertex(3, out _));
        Assert.Throws<ArgumentNullException>(() => Dag().ComputeLayout().GetVertex(null!));
    }

    [Fact]
    public void Layout_lists_are_read_only()
    {
        var layout = Dag().ComputeLayout();

        Assert.Throws<NotSupportedException>(() => ((IList<VertexLayout<string>>)layout.Vertices)[0] = default);
        Assert.Throws<NotSupportedException>(() => ((IList<EdgeLayout<string, Edge<string>>>)layout.Edges).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<BezierSegment>)layout.Edges[0].Route).Clear());
    }

    private static void AssertInside(LayoutSize size, LayoutPoint point)
    {
        Assert.True(double.IsFinite(point.X) && double.IsFinite(point.Y), $"{point} is not finite.");
        Assert.InRange(point.X, -Tolerance, size.Width + Tolerance);
        Assert.InRange(point.Y, -Tolerance, size.Height + Tolerance);
    }

    private static void AssertNear(LayoutPoint expected, LayoutPoint actual) =>
        Assert.True(Math.Abs(expected.X - actual.X) < 0.01 && Math.Abs(expected.Y - actual.Y) < 0.01, $"{actual} is not at {expected}.");

    // A route ends on the edge of the vertex box, give or take the padding MSAGL leaves around it.
    private static void AssertOnBoundary<TVertex>(VertexLayout<TVertex> vertex, LayoutPoint point)
        where TVertex : notnull
    {
        var dx = Math.Abs(point.X - vertex.Center.X) - (vertex.Size.Width / 2);
        var dy = Math.Abs(point.Y - vertex.Center.Y) - (vertex.Size.Height / 2);
        var outside = Math.Max(dx, dy);
        Assert.InRange(outside, -Tolerance, 6);
    }
}
