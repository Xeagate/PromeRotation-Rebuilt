using System;
using System.Numerics;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Backend.Surfaces;

/// <summary>
/// Measures a surface's text and icon leaves through <see cref="TextPaint"/> with the frame's Look, fonts and scale,
/// so the layout and <see cref="SurfacePainter"/> agree to the pixel. A text proposed no width measures as its single
/// line (newlines still break it); a proposed width wraps it with the line breaking <see cref="TextPaint.DrawWrapped(Dalamud.Bindings.ImGui.ImDrawListPtr, Rect, ReadOnlySpan{char}, TextStyle, Color, in Look, float, int, TextAlign)"/>
/// paints and caps the lines at the leaf's limit; an icon is a square of its size. Anything else is sized by the layout.
/// A text's width is rounded up to a whole pixel: the layout snaps a leaf's edges to whole pixels, which can take most
/// of a pixel off a fractional width wherever the leaf lands, while a whole width comes out of the snapping intact, so
/// a text that hugs its content never loses its last glyph to an ellipsis.
/// </summary>
public sealed class SurfaceTextMeasurer : ILeafMeasurer
{
    // Glyph advances summed in floats land a few ulps over a whole width; that much is no pixel of ink.
    private const float WholePixelSlack = 1f / 64f;

    private readonly Surface surface;

    /// <summary>Measures the leaves of <paramref name="surface"/>, whose leaf records and text it reads while the surface resolves a frame.</summary>
    public SurfaceTextMeasurer(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        this.surface = surface;
    }

    /// <summary>The surface whose leaves are measured.</summary>
    public Surface Surface => surface;

    /// <inheritdoc />
    public Vector2 Measure(int node, in SizeProposal proposal)
    {
        var leaf = surface.Leaf(node);
        switch (leaf.Kind)
        {
            case LeafKind.Icon:
                var side = MathF.Max(0f, leaf.IconSize) * Frame.Scale;
                return new Vector2(side, side);
            case LeafKind.Text:
                var text = surface.Chars.Slice(leaf.TextStart, leaf.TextLength);
                var size = TextPaint.MeasureWrapped(text, leaf.Style, Frame.Look, Frame.Scale, proposal.Width ?? 0f, leaf.MaxLines);
                return new Vector2(WholePixels(size.X), size.Y);
            default:
                return Vector2.Zero;
        }
    }

    internal static float WholePixels(float width) => MathF.Max(0f, MathF.Ceiling(width - WholePixelSlack));
}
