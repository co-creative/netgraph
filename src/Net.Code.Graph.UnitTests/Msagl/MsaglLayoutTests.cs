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

    public static IEnumerable<(MsaglLayoutAlgorithm, MsaglEdgeRouting)> Combinations()
    {
        var data = new List<(MsaglLayoutAlgorithm, MsaglEdgeRouting)>();
        foreach (var algorithm in Enum.GetValues<MsaglLayoutAlgorithm>())
        {
            foreach (var routing in Enum.GetValues<MsaglEdgeRouting>())
            {
                data.Add((algorithm, routing));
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

    [Test]
    [MethodDataSource(nameof(Combinations))]
    public async Task Every_vertex_and_edge_is_placed_inside_the_layout(MsaglLayoutAlgorithm algorithm, MsaglEdgeRouting routing)
    {
        // Parallel edges and a self-loop on top of the DAG.
        var graph = Dag();
        graph.AddEdge(new Edge<string>("a", "b"));
        graph.AddEdge(new Edge<string>("e", "e"));

        var layout = graph.ComputeLayout(new MsaglLayoutOptions<string> { Algorithm = algorithm, EdgeRouting = routing });

        await Assert.That(layout.IsDirected).IsTrue();
        await Assert.That(layout.Vertices.Select(vertex => vertex.Vertex)).IsEquivalentTo(graph.Vertices.Cast<object>(), CollectionOrdering.Matching);
        await Assert.That(layout.Edges.Select(edge => edge.Edge)).IsEquivalentTo(graph.Edges, CollectionOrdering.Matching);
        await Assert.That(layout.Size.Width > 0 && layout.Size.Height > 0).IsTrue();
        foreach (var vertex in layout.Vertices)
        {
            await AssertInside(layout.Size, vertex.TopLeft);
            await AssertInside(layout.Size, new LayoutPoint(vertex.TopLeft.X + vertex.Size.Width, vertex.TopLeft.Y + vertex.Size.Height));
        }

        foreach (var edge in layout.Edges)
        {
            await Assert.That(edge.Route).IsNotEmpty();
            for (var i = 1; i < edge.Route.Count; i++)
            {
                await AssertNear(edge.Route[i - 1].End, edge.Route[i].Start);
            }

            foreach (var piece in edge.Route)
            {
                await AssertInside(layout.Size, piece.Start);
                await AssertInside(layout.Size, piece.End);
            }

            await AssertOnBoundary(layout.GetVertex(edge.Edge.Source), edge.Start);
            await AssertOnBoundary(layout.GetVertex(edge.Edge.Target), edge.End);
        }
    }

    [Test]
    [Arguments(LayoutDirection.TopToBottom)]
    [Arguments(LayoutDirection.LeftToRight)]
    [Arguments(LayoutDirection.BottomToTop)]
    [Arguments(LayoutDirection.RightToLeft)]
    public async Task Layered_layout_places_every_source_before_its_target_in_the_chosen_direction(LayoutDirection direction)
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
            await Assert.That(progress > 0).IsTrue().Because($"{edge.Source} -> {edge.Target} does not point {direction}.");
        }
    }

    [Test]
    [Arguments(MsaglLayoutAlgorithm.Layered)]
    [Arguments(MsaglLayoutAlgorithm.MultidimensionalScaling)]
    [Arguments(MsaglLayoutAlgorithm.ForceDirected)]
    public async Task Same_graph_and_options_give_the_same_layout(MsaglLayoutAlgorithm algorithm)
    {
        var graph = RandomGraph();
        foreach (var routing in new[] { MsaglEdgeRouting.Automatic, MsaglEdgeRouting.StraightLines, MsaglEdgeRouting.Rectilinear })
        {
            var options = new MsaglLayoutOptions<int> { Algorithm = algorithm, EdgeRouting = routing };

            await Assert.That(graph.ComputeLayout(options).ToSvg()).IsEqualTo(graph.ComputeLayout(options).ToSvg());
        }
    }

    [Test]
    [Arguments(MsaglLayoutAlgorithm.Layered)]
    [Arguments(MsaglLayoutAlgorithm.MultidimensionalScaling)]
    [Arguments(MsaglLayoutAlgorithm.ForceDirected)]
    public async Task Spline_routing_keeps_the_vertex_positions(MsaglLayoutAlgorithm algorithm)
    {
        var graph = RandomGraph();
        var options = new MsaglLayoutOptions<int> { Algorithm = algorithm, EdgeRouting = MsaglEdgeRouting.Splines };

        await Assert.That(graph.ComputeLayout(options).Vertices).IsEquivalentTo(graph.ComputeLayout(options).Vertices, CollectionOrdering.Matching);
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

    [Test]
    public async Task Seed_changes_the_layered_ordering_and_is_repeatable()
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

        await Assert.That(graph.ComputeLayout(new MsaglLayoutOptions<int> { Seed = 1 }).ToSvg()).IsEqualTo(svgs[0]);
        await Assert.That(svgs.Distinct().Count() > 1).IsTrue();
    }

    [Test]
    public async Task Undirected_graph_is_laid_out_without_arrowheads()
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

        await Assert.That(layout.IsDirected).IsFalse();
        await Assert.That(layout.Vertices.Count).IsEqualTo(4);
        await Assert.That(layout.GetVertex(lonely).Label).IsEqualTo("lonely");
        await Assert.That(layout.Edges[0].Edge).IsSameReferenceAs(graph.Edges.First());
        await Assert.That(layout.ToSvg()).DoesNotContain("marker");
    }

    [Test]
    public async Task Record_struct_vertices_and_edges_keep_parallel_edges_apart()
    {
        StructVertex x = new(1, "x"), y = new(2, "y");
        var graph = Graph.CreateDirected<StructVertex, StructEdge>([new(x, y), new(x, y)]);

        var layout = graph.ComputeLayout(new MsaglLayoutOptions<StructVertex> { VertexLabel = vertex => vertex.Name });

        await Assert.That(layout.Edges.Count).IsEqualTo(2);
        foreach (var edge in layout.Edges)
        {
            await Assert.That(edge.Edge).IsEqualTo(new StructEdge(x, y));
        }
        await Assert.That(layout.Edges[1].Route).IsNotEquivalentTo(layout.Edges[0].Route, CollectionOrdering.Matching);
        await Assert.That(layout.GetVertex(new StructVertex(2, "y")).Label).IsEqualTo("y");
    }

    [Test]
    public async Task Vertex_size_and_label_come_from_the_selectors()
    {
        var graph = Graph.CreateDirected<int, Edge<int>>([new(1, 2)]);

        var layout = graph.ComputeLayout(new MsaglLayoutOptions<int>
        {
            VertexLabel = vertex => $"v{vertex}",
            VertexSize = vertex => new LayoutSize(40 * vertex, 20),
        });

        await Assert.That(layout.GetVertex(1).Size).IsEqualTo(new LayoutSize(40, 20));
        await Assert.That(layout.GetVertex(2).Size).IsEqualTo(new LayoutSize(80, 20));
        await Assert.That(layout.GetVertex(2).Label).IsEqualTo("v2");
    }

    [Test]
    public async Task Default_vertex_box_fits_the_label()
    {
        var graph = Graph.CreateDirected<string, Edge<string>>([new("a", "a much longer label")]);

        var layout = graph.ComputeLayout();

        await Assert.That(layout.GetVertex("a").Size.Height).IsEqualTo(MsaglLayoutOptions<string>.DefaultVertexHeight);
        await Assert.That(layout.GetVertex("a much longer label").Size.Width > layout.GetVertex("a").Size.Width).IsTrue();
    }

    [Test]
    public async Task Empty_and_single_vertex_graphs_are_laid_out()
    {
        var empty = Graph.CreateDirected<int, Edge<int>>().ComputeLayout();
        await Assert.That(empty.Vertices).IsEmpty();
        await Assert.That(empty.Size).IsEqualTo(default);

        var single = Graph.CreateDirected<int, Edge<int>>();
        single.AddVertex(7);
        var layout = single.ComputeLayout();
        var vertex = await Assert.That(layout.Vertices).HasSingleItem();
        await Assert.That(vertex.Center).IsEqualTo(new LayoutPoint(layout.Size.Width / 2, layout.Size.Height / 2));
    }

    [Test]
    public async Task Expert_path_runs_msagl_on_the_geometry_graph_and_reads_it_back()
    {
        var graph = Dag();
        var geometry = graph.ToGeometryGraph();

        await Assert.That(geometry.Nodes.Count).IsEqualTo(5);
        await Assert.That(geometry.Nodes.Select(node => node.UserData)).IsEquivalentTo(graph.Vertices.Cast<object>(), CollectionOrdering.Matching);

        LayoutHelpers.CalculateLayout(geometry, new MdsLayoutSettings { RemoveOverlaps = true }, null);
        var layout = MsaglLayout.ReadLayout<string, Edge<string>>(geometry, isDirected: true, vertex => vertex.ToUpperInvariant());

        await Assert.That(layout.GetVertex("a").Label).IsEqualTo("A");
        await Assert.That(layout.Edges.Select(edge => edge.Edge)).IsEquivalentTo(graph.Edges, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Reading_a_geometry_graph_that_was_not_laid_out_fails()
    {
        var geometry = Dag().ToGeometryGraph();

        var exception = Assert.ThrowsExactly<ArgumentException>(() => MsaglLayout.ReadLayout<string, Edge<string>>(geometry, isDirected: true));
        await Assert.That(exception.ParamName).IsEqualTo("geometryGraph");
        Assert.ThrowsExactly<ArgumentException>(() => MsaglLayout.ReadLayout<int, Edge<int>>(geometry, isDirected: true));
    }

    [Test]
    public async Task Svg_draws_every_vertex_and_edge_with_invariant_numbers()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("nl-BE");
        try
        {
            var graph = Graph.CreateDirected<string, Edge<string>>([new("<a>", "b & c")]);
            var svg = graph.ComputeLayout(new MsaglLayoutOptions<string> { VertexSize = _ => new LayoutSize(30.25, 20.5) }).ToSvg();

            var document = XDocument.Parse(svg);
            XNamespace ns = "http://www.w3.org/2000/svg";
            await Assert.That(document.Descendants(ns + "rect").Count()).IsEqualTo(2);
            await Assert.That(document.Descendants(ns + "text").Select(text => text.Value)).IsEquivalentTo(["<a>", "b & c"], CollectionOrdering.Matching);
            var path = await Assert.That(document.Descendants(ns + "g").Descendants(ns + "path")).HasSingleItem();
            await Assert.That(path.Attribute("marker-end")?.Value).IsEqualTo("url(#arrow)");
            await Assert.That(document.Descendants(ns + "rect").First().Attribute("width")?.Value).IsEqualTo("30.25");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Test]
    public void Cancelled_token_stops_the_layout()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.ThrowsExactly<OperationCanceledException>(() => Dag().ComputeLayout(cancellationToken: cancellation.Token));
        Assert.ThrowsExactly<OperationCanceledException>(() =>
            Graph.CreateUndirected<int, Edge<int>>([new(1, 2)]).ComputeLayout(cancellationToken: cancellation.Token));
    }

    [Test]
    [Arguments(MsaglLayoutAlgorithm.Layered)]
    [Arguments(MsaglLayoutAlgorithm.MultidimensionalScaling)]
    [Arguments(MsaglLayoutAlgorithm.ForceDirected)]
    public async Task Cancelling_during_the_layout_stops_it(MsaglLayoutAlgorithm algorithm)
    {
        var random = new Random(1);
        var graph = Graph.CreateDirected<int, Edge<int>>();
        for (var i = 0; i < 12000; i++)
        {
            int source = random.Next(6000), target = random.Next(6000);
            if (source != target)
            {
                graph.AddEdge(new Edge<int>(source, target));
            }
        }

        // MSAGL starts some time after the last vertex is measured, and nothing tells when. A token cancelled too early,
        // on a busy machine, is seen by the check before MSAGL starts (no inner exception): then wait longer.
        OperationCanceledException exception;
        var delay = TimeSpan.FromMilliseconds(100);
        do
        {
            exception = CancelAfter(delay);
            delay *= 2;
        }
        while (exception.InnerException is null && delay < TimeSpan.FromSeconds(10));

        await Assert.That(exception.InnerException).IsNotNull(); // MSAGL stopped, rather than the check before it started.

        OperationCanceledException CancelAfter(TimeSpan delay)
        {
            // A thread of its own: a timer needs a thread-pool thread, which can come after the layout has finished.
            using var cancellation = new CancellationTokenSource();
            var canceller = new Thread(() =>
            {
                Thread.Sleep(delay);
                cancellation.Cancel();
            });
            var measured = 0;
            LayoutSize Measure(int vertex)
            {
                if (++measured == graph.VertexCount)
                {
                    canceller.Start();
                }

                return new LayoutSize(30, 20);
            }

            var thrown = Assert.Throws<OperationCanceledException>(() =>
                graph.ComputeLayout(new MsaglLayoutOptions<int> { Algorithm = algorithm, VertexSize = Measure }, cancellation.Token));
            canceller.Join();
            return thrown.CancellationToken == cancellation.Token
                ? thrown
                : throw new InvalidOperationException("The exception carries another token.");
        }
    }

    [Test]
    [Arguments(LayoutDirection.TopToBottom)]
    [Arguments(LayoutDirection.LeftToRight)]
    [Arguments(LayoutDirection.BottomToTop)]
    [Arguments(LayoutDirection.RightToLeft)]
    public async Task Wide_boxes_keep_their_size_and_do_not_overlap_in_every_direction(LayoutDirection direction)
    {
        var size = new LayoutSize(90, 20);

        var layout = RandomGraph().ComputeLayout(new MsaglLayoutOptions<int> { Direction = direction, VertexSize = _ => size });

        foreach (var vertex in layout.Vertices)
        {
            await Assert.That(vertex.Size).IsEqualTo(size);
        }
        for (var a = 0; a < layout.Vertices.Count; a++)
        {
            for (var b = a + 1; b < layout.Vertices.Count; b++)
            {
                var dx = Math.Abs(layout.Vertices[a].Center.X - layout.Vertices[b].Center.X);
                var dy = Math.Abs(layout.Vertices[a].Center.Y - layout.Vertices[b].Center.Y);
                await Assert.That(dx < size.Width - 0.01 && dy < size.Height - 0.01).IsFalse().Because($"Vertices {a} and {b} overlap.");
            }
        }

        foreach (var edge in layout.Edges)
        {
            await AssertOnBoundary(layout.GetVertex(edge.Edge.Source), edge.Start);
            await AssertOnBoundary(layout.GetVertex(edge.Edge.Target), edge.End);
        }
    }

    [Test]
    public async Task Arguments_are_validated()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<int, Edge<int>>)null!).ComputeLayout());
        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyUndirectedGraph<int, Edge<int>>)null!).ComputeLayout());
        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<int, Edge<int>>)null!).ToGeometryGraph());
        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyUndirectedGraph<int, Edge<int>>)null!).ToGeometryGraph());
        Assert.ThrowsExactly<ArgumentNullException>(() => MsaglLayout.ReadLayout<int, Edge<int>>(null!, isDirected: true));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MsaglLayoutOptions<int> { Algorithm = (MsaglLayoutAlgorithm)3 });
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MsaglLayoutOptions<int> { Direction = (LayoutDirection)(-1) });
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MsaglLayoutOptions<int> { EdgeRouting = (MsaglEdgeRouting)4 });

        var graph = Graph.CreateDirected<int, Edge<int>>([new(1, 2)]);
        var exception = Assert.ThrowsExactly<ArgumentException>(() => graph.ComputeLayout(new MsaglLayoutOptions<int> { VertexSize = _ => new LayoutSize(0, 10) }));
        await Assert.That(exception.ParamName).IsEqualTo("options");
        Assert.ThrowsExactly<ArgumentException>(() => graph.ComputeLayout(new MsaglLayoutOptions<int> { VertexSize = _ => new LayoutSize(10, double.NaN) }));

        var layout = graph.ComputeLayout();
        Assert.ThrowsExactly<KeyNotFoundException>(() => layout.GetVertex(3));
        await Assert.That(layout.TryGetVertex(3, out _)).IsFalse();
        Assert.ThrowsExactly<ArgumentNullException>(() => Dag().ComputeLayout().GetVertex(null!));
    }

    [Test]
    public void Layout_lists_are_read_only()
    {
        var layout = Dag().ComputeLayout();

        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<VertexLayout<string>>)layout.Vertices)[0] = default);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<EdgeLayout<string, Edge<string>>>)layout.Edges).Clear());
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<BezierSegment>)layout.Edges[0].Route).Clear());
    }

    private static async Task AssertInside(LayoutSize size, LayoutPoint point)
    {
        await Assert.That(double.IsFinite(point.X) && double.IsFinite(point.Y)).IsTrue().Because($"{point} is not finite.");
        await Assert.That(point.X).IsBetween(-Tolerance, size.Width + Tolerance).Inclusive();
        await Assert.That(point.Y).IsBetween(-Tolerance, size.Height + Tolerance).Inclusive();
    }

    private static async Task AssertNear(LayoutPoint expected, LayoutPoint actual) =>
        await Assert.That(Math.Abs(expected.X - actual.X) < 0.01 && Math.Abs(expected.Y - actual.Y) < 0.01).IsTrue().Because($"{actual} is not at {expected}.");

    // A route ends on the edge of the vertex box, give or take the padding MSAGL leaves around it.
    private static async Task AssertOnBoundary<TVertex>(VertexLayout<TVertex> vertex, LayoutPoint point)
        where TVertex : notnull
    {
        var dx = Math.Abs(point.X - vertex.Center.X) - (vertex.Size.Width / 2);
        var dy = Math.Abs(point.Y - vertex.Center.Y) - (vertex.Size.Height / 2);
        var outside = Math.Max(dx, dy);
        await Assert.That(outside).IsBetween(-Tolerance, 6).Inclusive();
    }
}
