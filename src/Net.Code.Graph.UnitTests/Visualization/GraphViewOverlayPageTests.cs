using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.UnitTests.Visualization;

/// <summary>
/// The page side of overlays. The tests have no browser, so they check the data the page gets and the script's
/// contract in its source; the drawing itself is checked by hand in both renderers and the live view.
/// </summary>
public sealed class GraphViewOverlayPageTests
{
    [Test]
    public async Task Overlays_become_views_keyed_by_name_and_the_page_opens_on_the_first()
    {
        var html = GraphView.ToHtml(Graph.CreateDirected<int>([(1, 2)]));

        await Assert.That(html).Contains("key: `overlay:${o.name}`");
        await Assert.That(html).Contains("let lens = overlays.length ? overlays[0].key : \"structure\";");
    }

    [Test]
    public async Task Fragment_names_the_plain_view_when_the_page_has_overlays()
    {
        var html = GraphView.ToHtml(Graph.CreateDirected<int>([(1, 2)]));

        // #view=overlay:<name> goes through setLens like every other view key; with overlays, view=structure is kept.
        await Assert.That(html).Contains("if (view) setLens(view);");
        await Assert.That(html).Contains("if (state.view !== \"structure\" || overlays.length) params.set(\"view\", state.view);");
    }

    [Test]
    public async Task Hostile_overlay_names_labels_and_messages_stay_data()
    {
        const string evil = "</script><script>alert(1)</script>";
        var graph = Graph.CreateDirected<string>([("a", "b")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays =
            [
                new(evil, GraphOverlayKind.Highlight, ["a"], [])
                {
                    VertexLabels = new Dictionary<string, string> { ["a"] = evil },
                    Verification = new(CertificateClaim.Optimal, [new GraphOverlayViolation<string, Edge<string>>(evil, ["b"], [])]),
                },
            ],
        };

        var html = GraphView.ToHtml(graph, options);

        await Assert.That(html).DoesNotContain("<script>alert(1)");
        var overlay = GraphViewTests.Data(html).GetProperty("overlays")[0];
        await Assert.That(overlay.GetProperty("name").GetString()).IsEqualTo(evil);
        // Everything user-written reaches the page's HTML through escapeHtml.
        await Assert.That(html).Contains("${escapeHtml(l.name)}");
        await Assert.That(html).Contains("<strong>${escapeHtml(o.name)}.</strong>");
        await Assert.That(html).Contains("<li>${escapeHtml(violation.message)}</li>");
        await Assert.That(html).Contains("${escapeHtml(text)}");
    }

    [Test]
    public async Task Verification_shows_a_badge_when_valid_and_the_violations_otherwise()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays =
            [
                new("good", GraphOverlayKind.Path, ["a", "b"], []) { Verification = new(CertificateClaim.Optimal, []) },
                new("bad", GraphOverlayKind.Path, ["a", "b"], [])
                {
                    Verification = new(CertificateClaim.Optimal, [new GraphOverlayViolation<string, Edge<string>>("too short", [], [graph.Edges[0]])]),
                },
            ],
        };

        var html = GraphView.ToHtml(graph, options);
        var overlays = GraphViewTests.Data(html).GetProperty("overlays");

        await Assert.That(overlays[0].GetProperty("verification").GetProperty("valid").GetBoolean()).IsTrue();
        await Assert.That(overlays[1].GetProperty("verification").GetProperty("valid").GetBoolean()).IsFalse();
        await Assert.That(overlays[1].GetProperty("verification").GetProperty("violations")[0].GetProperty("edges")[0].GetInt32()).IsEqualTo(0);
        await Assert.That(html).Contains("verification.valid && verification.claim !== \"unverifiable\"");
        await Assert.That(html).Contains("class=\"badge\">verified: ${escapeHtml(verification.claim)}");
        await Assert.That(html).Contains("layers.push({ list: overlay.alarmEdges, color: ALARM");
    }

    [Test]
    public async Task Number_keys_beyond_the_views_do_nothing()
    {
        var html = GraphView.ToHtml(Graph.CreateDirected<int>([(1, 2)]));

        await Assert.That(html).Contains("/^[1-9]$/.test(ev.key) && lenses[+ev.key - 1]");
    }
}
