using System.Globalization;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Core.Routing;
using Microsoft.Msagl.Layout.Incremental;
using Microsoft.Msagl.Layout.Layered;
using Microsoft.Msagl.Layout.MDS;

namespace Net.Code.Graph.Msagl;

/// <summary>
/// Controls how <see cref="MsaglLayout"/> sizes, labels and places the vertices of a graph.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class MsaglLayoutOptions<TVertex>
    where TVertex : notnull
{
    /// <summary>The height of a vertex box when <see cref="VertexSize"/> is not set.</summary>
    public static double DefaultVertexHeight { get; } = 28;

    /// <summary>Gets the algorithm that places the vertices. Defaults to <see cref="MsaglLayoutAlgorithm.Layered"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a defined algorithm.</exception>
    public MsaglLayoutAlgorithm Algorithm
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)value, (uint)MsaglLayoutAlgorithm.ForceDirected, nameof(value));
            field = value;
        }
    }

    /// <summary>
    /// Gets the direction of the edges in a layered layout. Defaults to <see cref="LayoutDirection.TopToBottom"/>.
    /// The other algorithms ignore it.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a defined direction.</exception>
    public LayoutDirection Direction
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)value, (uint)LayoutDirection.RightToLeft, nameof(value));
            field = value;
        }
    }

    /// <summary>Gets how edges are routed. Defaults to <see cref="MsaglEdgeRouting.Automatic"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a defined routing.</exception>
    public MsaglEdgeRouting EdgeRouting
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)value, (uint)MsaglEdgeRouting.Rectilinear, nameof(value));
            field = value;
        }
    }

    /// <summary>Gets the text of a vertex. Defaults to the vertex's culture-invariant string form.</summary>
    public Func<TVertex, string>? VertexLabel { get; init; }

    /// <summary>
    /// Gets the size of a vertex box. When <see langword="null"/>, a box is <see cref="DefaultVertexHeight"/> high and
    /// wide enough for its label in a 12-pixel sans-serif font.
    /// </summary>
    public Func<TVertex, LayoutSize>? VertexSize { get; init; }

    /// <summary>
    /// Gets the seed of the randomized vertex ordering in a layered layout. A different seed can give an ordering with
    /// fewer crossings. When <see langword="null"/>, MSAGL's fixed default seed is used. The other algorithms are not
    /// randomized and ignore it. With or without a seed, the same graph and options give the same layout.
    /// </summary>
    public int? Seed { get; init; }

    /// <summary>
    /// Creates the MSAGL settings these options describe, for callers that run MSAGL on a
    /// <see cref="GeometryGraph"/> themselves and want to adjust settings that these options do not cover.
    /// </summary>
    /// <returns>New settings: <see cref="SugiyamaLayoutSettings"/>, <see cref="MdsLayoutSettings"/> or <see cref="FastIncrementalLayoutSettings"/>.</returns>
    public LayoutAlgorithmSettings CreateLayoutSettings()
    {
        LayoutAlgorithmSettings settings = Algorithm switch
        {
            MsaglLayoutAlgorithm.Layered => CreateLayeredSettings(),
            MsaglLayoutAlgorithm.MultidimensionalScaling => new MdsLayoutSettings(),
            _ => new FastIncrementalLayoutSettings(),
        };

        settings.EdgeRoutingSettings.EdgeRoutingMode = EdgeRouting switch
        {
            MsaglEdgeRouting.StraightLines => EdgeRoutingMode.StraightLine,
            MsaglEdgeRouting.Splines => EdgeRoutingMode.Spline,
            MsaglEdgeRouting.Rectilinear => EdgeRoutingMode.Rectilinear,
            _ when Algorithm == MsaglLayoutAlgorithm.Layered => EdgeRoutingMode.SugiyamaSplines,
            _ => EdgeRoutingMode.StraightLine,
        };
        return settings;
    }

    internal string GetLabel(TVertex vertex) =>
        VertexLabel is { } label ? label(vertex) ?? string.Empty : Convert.ToString(vertex, CultureInfo.InvariantCulture) ?? string.Empty;

    internal LayoutSize GetSize(TVertex vertex, string label)
    {
        if (VertexSize is null)
        {
            // About 7 pixels per character of a 12-pixel sans-serif font, plus padding on both sides.
            return new LayoutSize(Math.Max(DefaultVertexHeight, (label.Length * 7) + 16), DefaultVertexHeight);
        }

        var size = VertexSize(vertex);
        if (!double.IsFinite(size.Width) || !double.IsFinite(size.Height) || size.Width <= 0 || size.Height <= 0)
        {
            throw new ArgumentException($"The size of vertex '{label}' is {size.Width} by {size.Height}; both must be positive and finite.", "options");
        }

        return size;
    }

    private SugiyamaLayoutSettings CreateLayeredSettings()
    {
        var settings = new SugiyamaLayoutSettings
        {
            Transformation = Direction switch
            {
                LayoutDirection.LeftToRight => PlaneTransformation.Rotation(Math.PI / 2),
                LayoutDirection.BottomToTop => PlaneTransformation.Rotation(Math.PI),
                LayoutDirection.RightToLeft => PlaneTransformation.Rotation(-Math.PI / 2),
                _ => PlaneTransformation.UnitTransformation,
            },
        };
        if (Seed is { } seed)
        {
            settings.RandomSeedForOrdering = seed;
        }

        return settings;
    }
}
