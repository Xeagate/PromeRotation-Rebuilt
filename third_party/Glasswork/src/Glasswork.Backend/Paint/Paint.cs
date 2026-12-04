using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

/// <summary>
/// Stateless drawing into an ImGui draw list, in screen pixels: rounded fills, vertical gradients, strokes, soft
/// shadows, hairlines, circles and the Look's materials. Every rounded shape goes through one outline, so fills,
/// strokes, shadows and glass agree on the corner curve. Nothing here allocates once the corner tables are built.
/// </summary>
public static partial class Paint
{
    /// <summary>The most points <see cref="Outline"/> writes for any rectangle: four corners of up to sixteen segments each.</summary>
    public const int MaxOutlinePoints = RoundedOutline.MaxPoints;

    private const float MinVisibleAlpha = 1f / 510f;

    /// <summary>
    /// Writes the rounded outline of <paramref name="rect"/> as a convex polygon, clockwise on screen, starting where the
    /// top-left corner leaves the left edge. Each corner's points lie on the superellipse of
    /// <see cref="CornerCurve.Exponent"/> for the style, spread evenly along the arc, with as many segments as the radius
    /// in pixels needs to keep the chord error under half a pixel (three to sixteen). Radii are clamped to half the short
    /// side, a corner that large is an exact circle, and a box without area yields its four corners. Returns the number
    /// of points written; a span of <see cref="MaxOutlinePoints"/> accepts any input.
    /// </summary>
    public static int Outline(Span<Vector2> points, Rect rect, Corners radius, CornerStyle style) =>
        RoundedOutline.Build(points, rect, radius, style);

    /// <summary>Fills a rounded rectangle.</summary>
    public static void Fill(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, Color color)
    {
        if (!CanDraw(drawList, rect) || !color.IsVisible)
        {
            return;
        }

        if (Inspector.Recording)
        {
            InspectorRecorder.Paint(InspectorRole.Fill, color, rect);
        }

        FillPolygon(drawList, rect, radius, style, color.ToAbgr());
    }

    /// <summary>Fills a rounded rectangle with a vertical gradient, <paramref name="top"/> at the top edge and <paramref name="bottom"/> at the bottom edge, opacity included.</summary>
    public static void FillGradient(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, Color top, Color bottom)
    {
        if (!CanDraw(drawList, rect) || (!top.IsVisible && !bottom.IsVisible))
        {
            return;
        }

        if (Inspector.Recording)
        {
            InspectorRecorder.Paint(InspectorRole.Fill, Color.Lerp(top, bottom, 0.5f), rect);
        }

        ref var vertices = ref drawList.VtxBuffer;
        var firstVertex = vertices.Size;
        FillPolygon(drawList, rect, radius, style, Color.White.ToAbgr());
        var inverseHeight = 1f / rect.Height;
        var lastVertex = vertices.Size;
        for (var index = firstVertex; index < lastVertex; index++)
        {
            ref var vertex = ref vertices.Ref(index);
            vertex.Col = GradientShade.Shade(top, bottom, (vertex.Pos.Y - rect.Min.Y) * inverseHeight, vertex.Col);
        }
    }

    /// <summary>Strokes a rounded rectangle. The stroke lies inside the rectangle, its corners concentric with a fill of the same radius; a stroke thicker than the box becomes a fill.</summary>
    public static void Stroke(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, Color color, float thickness)
    {
        if (!CanDraw(drawList, rect) || !color.IsVisible || thickness <= 0f)
        {
            return;
        }

        if (Inspector.Recording)
        {
            InspectorRecorder.Paint(InspectorRole.Border, color, rect);
        }

        var half = thickness * 0.5f;
        var inner = rect.Inset(half);
        if (inner.IsEmpty)
        {
            FillPolygon(drawList, rect, radius, style, color.ToAbgr());
            return;
        }

        Span<Vector2> points = stackalloc Vector2[RoundedOutline.MaxPoints];
        var count = RoundedOutline.Build(points, inner, Shrink(radius, half), style);
        drawList.AddPolyline(ref MemoryMarshal.GetReference(points), count, color.ToAbgr(), ImDrawFlags.Closed, thickness);
    }

    /// <summary>
    /// A soft shadow under a rounded rectangle: concentric rings stepping outward over <paramref name="blur"/> pixels
    /// with falling opacity, the whole moved by <paramref name="offset"/>. At most six rings, so a card can afford one
    /// every frame; draw it before the fill that sits on top.
    /// </summary>
    public static void Shadow(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, Color color, float blur, Vector2 offset)
    {
        if (!CanDraw(drawList, rect) || !color.IsVisible)
        {
            return;
        }

        Span<float> inflations = stackalloc float[ShadowRings.MaxRings];
        Span<float> alphas = stackalloc float[ShadowRings.MaxRings];
        var rings = ShadowRings.Plan(blur, color.A, inflations, alphas);
        var moved = rect.Translate(offset);
        if (Inspector.Recording)
        {
            InspectorRecorder.Paint(InspectorRole.Shadow, color, moved);
        }

        for (var ring = rings - 1; ring >= 0; ring--)
        {
            if (alphas[ring] < MinVisibleAlpha)
            {
                continue;
            }

            var inflation = inflations[ring];
            FillPolygon(drawList, moved.Inflate(inflation), Grow(radius, inflation), style, color.WithAlpha(alphas[ring]).ToAbgr());
        }
    }

    /// <summary>A straight line, one pixel wide unless told otherwise.</summary>
    public static void Hairline(ImDrawListPtr drawList, Vector2 from, Vector2 to, Color color, float thickness = 1f)
    {
        if (drawList.IsNull || !color.IsVisible || thickness <= 0f)
        {
            return;
        }

        if (Inspector.Recording)
        {
            InspectorRecorder.Line(color, from, to);
        }

        drawList.AddLine(from, to, color.ToAbgr(), thickness);
    }

    /// <summary>A filled circle.</summary>
    public static void Circle(ImDrawListPtr drawList, Vector2 center, float radius, Color color)
    {
        if (drawList.IsNull || !color.IsVisible || radius <= 0f)
        {
            return;
        }

        if (Inspector.Recording)
        {
            InspectorRecorder.Circle(InspectorRole.Fill, color, center, radius);
        }

        drawList.AddCircleFilled(center, radius, color.ToAbgr());
    }

    /// <summary>A circle outline lying inside the radius; a stroke thicker than the radius becomes a disc.</summary>
    public static void CircleStroke(ImDrawListPtr drawList, Vector2 center, float radius, Color color, float thickness)
    {
        if (drawList.IsNull || !color.IsVisible || radius <= 0f || thickness <= 0f)
        {
            return;
        }

        if (Inspector.Recording)
        {
            InspectorRecorder.Circle(InspectorRole.Border, color, center, radius);
        }

        var half = thickness * 0.5f;
        if (half >= radius)
        {
            drawList.AddCircleFilled(center, radius, color.ToAbgr());
            return;
        }

        drawList.AddCircle(center, radius - half, color.ToAbgr(), 0, thickness);
    }

    /// <summary>
    /// Draws a material behind a rounded rectangle. Glass kinds go through <paramref name="glass"/> when a layer is
    /// present, as one shape with the largest radius, in the appearance the spec or the Look picks, at the spec's or the
    /// Look's glass amount with the spec's tint, intensity and layering, faded by <paramref name="opacity"/> and scaled
    /// by <paramref name="scale"/>. Without a layer, or when the Look increases contrast, the kind's fill from the Look
    /// draws instead (cards for solid and frosted, a translucent card for glass, the control fill for clear glass), with
    /// a one pixel separator border under increased contrast. Reduced transparency takes the glass to its tinted end and
    /// floors the material's own opacity at three quarters before <paramref name="opacity"/> multiplies in, so a fading
    /// panel still fades. The material's <see cref="MaterialSpec.Shade"/> and <see cref="MaterialSpec.Sheen"/> paint over
    /// either, faded by <paramref name="opacity"/>, except under increased contrast.
    /// </summary>
    public static void Material(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, in MaterialSpec material, in Look look, GlassLayer? glass, float scale, float opacity = 1f)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (!CanDraw(drawList, rect) || material.Kind == MaterialKind.None || opacity <= 0f)
        {
            return;
        }

        if (glass is not null && MaterialMapping.UsesGlass(in material, look))
        {
            if (Inspector.Recording)
            {
                InspectorRecorder.Glass(rect, in material, look, opacity);
            }

            var glassMaterial = MaterialMapping.Glass(in material, look, style, scale, opacity);
            var shape = MaterialMapping.Shape(rect, radius);
            glass.Draw(drawList, in shape, in glassMaterial);
            Light(drawList, rect, radius, style, in material, scale, opacity);
            return;
        }

        Fill(drawList, rect, radius, style, MaterialMapping.Solid(in material, look, opacity));
        if (look.IncreaseContrast)
        {
            var border = look.Separator.MultiplyAlpha(Math.Clamp(opacity, 0f, 1f));
            Stroke(drawList, rect, radius, style, border, MaterialMapping.ContrastBorderThickness);
            return;
        }

        Light(drawList, rect, radius, style, in material, scale, opacity);
    }

    private static void Light(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, in MaterialSpec material, float scale, float opacity)
    {
        var fade = Math.Clamp(opacity, 0f, 1f);
        var shade = material.Shade.MultiplyAlpha(fade);
        if (shade.IsVisible)
        {
            FillGradient(drawList, rect, radius, style, shade.WithAlpha(0f), shade);
        }

        var sheen = material.Sheen.MultiplyAlpha(fade);
        if (!sheen.IsVisible)
        {
            return;
        }

        var start = rect.Min.X + radius.TopLeft;
        var end = rect.Max.X - radius.TopRight;
        if (end <= start)
        {
            return;
        }

        var thickness = MathF.Max(1f, scale);
        var y = rect.Min.Y + thickness * 0.5f;
        Hairline(drawList, new Vector2(start, y), new Vector2(end, y), sheen, thickness);
    }

    private static bool CanDraw(ImDrawListPtr drawList, Rect rect) => !drawList.IsNull && !rect.IsEmpty;

    private static void FillPolygon(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, uint color)
    {
        if (radius.IsZero)
        {
            drawList.AddRectFilled(rect.Min, rect.Max, color);
            return;
        }

        Span<Vector2> points = stackalloc Vector2[RoundedOutline.MaxPoints];
        var count = RoundedOutline.Build(points, rect, radius, style);
        drawList.AddConvexPolyFilled(ref MemoryMarshal.GetReference(points), count, color);
    }

    private static Corners Shrink(Corners radius, float amount) => new(
        MathF.Max(0f, radius.TopLeft - amount),
        MathF.Max(0f, radius.TopRight - amount),
        MathF.Max(0f, radius.BottomRight - amount),
        MathF.Max(0f, radius.BottomLeft - amount));

    private static Corners Grow(Corners radius, float amount) => new(
        MathF.Max(0f, radius.TopLeft) + amount,
        MathF.Max(0f, radius.TopRight) + amount,
        MathF.Max(0f, radius.BottomRight) + amount,
        MathF.Max(0f, radius.BottomLeft) + amount);
}
