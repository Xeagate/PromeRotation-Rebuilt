using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Effects;

namespace Glasswork.Backend;

public static partial class Paint
{
    // The band's mesh stays half a pixel inside the fill's outline, where the fill's anti-aliased fringe is still opaque.
    private const float ShimmerInset = 0.5f;

    /// <summary>
    /// A placeholder block: the rounded rectangle filled with <paramref name="baseColor"/>, with a soft
    /// <paramref name="highlight"/> band leaning like a forward slash that sweeps across it on
    /// <see cref="Glasswork.Effects.ShimmerMath"/>'s period at <paramref name="time"/> seconds. The band is a second,
    /// vertex-shaded fill cut to the block's outline, so it needs no clip and costs nothing while it is off the block.
    /// With <paramref name="sweepSpan"/> above zero the sweep crosses that many pixels from the left edge of the draw
    /// list's current clip rectangle (the window's visible left, for a window's own draw list) and runs down its height,
    /// so every block drawn under one clip shares one wave; at zero or less each block sweeps on its own. The band is
    /// three tenths of the span wide. Under reduced motion, call <see cref="Fill"/> with the base colour instead, or pass a
    /// time of 0: a period starts with the band waiting before the span, so the block draws as a still placeholder.
    /// </summary>
    public static void Shimmer(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, Color baseColor, Color highlight, double time, float sweepSpan)
    {
        if (!CanDraw(drawList, rect))
        {
            return;
        }

        var area = rect;
        if (sweepSpan > 0f)
        {
            var clipMin = ImGui.GetClipRectMin(drawList);
            var clipMax = ImGui.GetClipRectMax(drawList);
            area = new Rect(clipMin, new Vector2(clipMin.X + sweepSpan, MathF.Max(clipMin.Y, clipMax.Y)));
        }

        var band = ShimmerBand.Across(area, time);
        Shimmer(drawList, rect, radius, style, baseColor, highlight, in band);
    }

    internal static int Shimmer(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, Color baseColor, Color highlight, in ShimmerBand band)
    {
        if (!CanDraw(drawList, rect))
        {
            return 0;
        }

        if (Inspector.Recording)
        {
            InspectorRecorder.Paint(InspectorRole.Fill, baseColor, rect);
        }

        Fill(drawList, rect, radius, style, baseColor);
        var shape = rect.Inset(ShimmerInset);
        if (shape.IsEmpty || !highlight.IsVisible || !band.Reaches(shape))
        {
            return 0;
        }

        Span<Vector2> outline = stackalloc Vector2[RoundedOutline.MaxPoints];
        var count = RoundedOutline.Build(outline, shape, Shrink(radius, ShimmerInset), style);
        return ShimmerMesh.Paint(drawList, outline[..count], highlight, in band);
    }
}
