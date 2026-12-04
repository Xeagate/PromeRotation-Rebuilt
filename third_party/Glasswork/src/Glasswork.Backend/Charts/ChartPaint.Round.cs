using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Charts;

namespace Glasswork.Backend.Charts;

internal static partial class ChartPaint
{
    public const float DonutThicknessFraction = 0.14f;
    public const float GaugeThicknessFraction = 0.1f;

    // The gauge opens at the bottom: 240 degrees of track from 150 degrees (lower left) clockwise to 30 degrees (lower right).
    public const float GaugeStart = MathF.PI * 5f / 6f;
    public const float GaugeSweep = MathF.PI * 4f / 3f;

    // The gauge's label sits in the opening under the arc's ends, which reach half the radius below the centre.
    private const float GaugeLabelDrop = 0.82f;
    private const float CapOverlapPixels = 1f;
    private const string PercentFormat = "0%";

    public static DonutRing Ring(Rect bounds, Look look, float scale)
    {
        var lift = look.SpaceSmall * scale;
        var outer = MathF.Max(MathF.Min(bounds.Width, bounds.Height) * 0.5f - lift, 0f);
        var thickness = outer * 2f * DonutThicknessFraction;
        return new DonutRing(bounds.Center, outer, thickness, lift);
    }

    public static void Donut(ImDrawListPtr drawList, Rect bounds, ReadOnlySpan<float> shown, ReadOnlySpan<float> lifts, int hovered, ReadOnlySpan<float> targets, ReadOnlySpan<string> labels, ReadOnlySpan<char> centerText, Look look, float scale, float opacity)
    {
        var ring = Ring(bounds, look, scale);
        if (ring.Outer <= 0f)
        {
            return;
        }

        var count = shown.Length;
        var starts = ChartScratch.First(count);
        var sweeps = ChartScratch.Second(count);
        var gapAngle = ChartGeometry.GapAngle(look.SpaceExtraSmall * scale + ring.Thickness, ring.Middle);
        ChartGeometry.Segments(shown, ChartGeometry.TopAngle, gapAngle, starts, sweeps);
        var total = ChartGeometry.Total(shown, out var positive);
        if (positive == 0)
        {
            Paint.CircleStroke(drawList, ring.Center, ring.Outer, Accessible.SecondaryFill(look).MultiplyAlpha(opacity), ring.Thickness);
        }

        for (var index = 0; index < count; index++)
        {
            if (ChartGeometry.Share(shown[index], total) <= 0f)
            {
                continue;
            }

            var color = ChartPalette.Series(look, index).MultiplyAlpha(opacity);
            var middle = starts[index] + sweeps[index] * 0.5f;
            var center = ring.Center + Direction(middle) * (ring.Lift * Math.Clamp(index < lifts.Length ? lifts[index] : 0f, 0f, 1f));
            if (positive == 1)
            {
                Paint.CircleStroke(drawList, center, ring.Outer, color, ring.Thickness);
                continue;
            }

            if (sweeps[index] <= 0f)
            {
                Paint.Circle(drawList, center + Direction(starts[index]) * ring.Middle, ring.Thickness * 0.5f, color);
                continue;
            }

            Arc(drawList, center, ring.Middle, starts[index], starts[index] + sweeps[index], color, ring.Thickness);
        }

        DonutCenter(drawList, ring, hovered, targets, labels, centerText, look, scale, opacity);
    }

    public static void Gauge(ImDrawListPtr drawList, Rect bounds, float fraction, ReadOnlySpan<char> label, Color color, Look look, float scale, float opacity)
    {
        var diameter = MathF.Min(bounds.Width, bounds.Height);
        if (diameter <= 0f)
        {
            return;
        }

        var thickness = MathF.Min(MathF.Max(diameter * GaugeThicknessFraction, look.SliderTrackHeight * scale), diameter * 0.5f);
        var radius = (diameter - thickness) * 0.5f;
        var center = bounds.Center;
        Arc(drawList, center, radius, GaugeStart, GaugeStart + GaugeSweep, Accessible.SecondaryFill(look).MultiplyAlpha(opacity), thickness);
        var shown = float.IsFinite(fraction) ? Math.Clamp(fraction, 0f, 1f) : 0f;
        if (shown > 0f)
        {
            Arc(drawList, center, radius, GaugeStart, GaugeStart + GaugeSweep * shown, color.MultiplyAlpha(opacity), thickness);
        }

        Span<char> text = stackalloc char[ChartFormat.MaxLength];
        var length = ChartFormat.Value(shown, PercentFormat, text);
        var inner = radius - thickness * 0.5f;
        var valueHeight = TextPaint.LineHeight(TextRole.Title2, look, scale);
        var valueBox = new Rect(new Vector2(center.X - inner, center.Y - valueHeight * 0.5f), new Vector2(center.X + inner, center.Y + valueHeight * 0.5f));
        TextPaint.DrawInBox(drawList, valueBox, text[..length], TextRole.Title2, look.Label.MultiplyAlpha(opacity), look, scale, TextAlign.Center);
        if (label.IsEmpty)
        {
            return;
        }

        var labelHeight = TextPaint.LineHeight(LabelRole, look, scale);
        var labelCenter = new Vector2(center.X, center.Y + radius * GaugeLabelDrop);
        var labelBox = Rect.FromCenter(labelCenter, new Vector2(diameter, labelHeight));
        TextPaint.DrawInBox(drawList, labelBox, label, LabelRole, look.SecondaryLabel.MultiplyAlpha(opacity), look, scale, TextAlign.Center);
    }

    private static void DonutCenter(ImDrawListPtr drawList, DonutRing ring, int hovered, ReadOnlySpan<float> targets, ReadOnlySpan<string> labels, ReadOnlySpan<char> centerText, Look look, float scale, float opacity)
    {
        var width = MathF.Max((ring.Outer - ring.Thickness) * 2f - look.SpaceSmall * scale * 2f, 0f);
        var valueHeight = TextPaint.LineHeight(TextRole.Title2, look, scale);
        if (hovered < 0)
        {
            var box = Rect.FromCenter(ring.Center, new Vector2(width, valueHeight));
            TextPaint.DrawInBox(drawList, box, centerText, TextRole.Title2, look.Label.MultiplyAlpha(opacity), look, scale, TextAlign.Center);
            return;
        }

        var total = ChartGeometry.Total(targets, out _);
        var share = total > 0f && hovered < targets.Length && float.IsFinite(targets[hovered]) ? MathF.Max(targets[hovered], 0f) / total : 0f;
        Span<char> text = stackalloc char[ChartFormat.MaxLength];
        var length = ChartFormat.Value(share, PercentFormat, text);
        var labelHeight = TextPaint.LineHeight(LabelRole, look, scale);
        var top = ring.Center.Y - (labelHeight + valueHeight) * 0.5f;
        var left = ring.Center.X - width * 0.5f;
        var label = hovered < labels.Length ? labels[hovered] : null;
        var labelBox = new Rect(new Vector2(left, top), new Vector2(left + width, top + labelHeight));
        TextPaint.DrawInBox(drawList, labelBox, label, LabelRole, look.SecondaryLabel.MultiplyAlpha(opacity), look, scale, TextAlign.Center);
        var valueBox = new Rect(new Vector2(left, top + labelHeight), new Vector2(left + width, top + labelHeight + valueHeight));
        TextPaint.DrawInBox(drawList, valueBox, text[..length], TextRole.Title2, look.Label.MultiplyAlpha(opacity), look, scale, TextAlign.Center);
    }

    // The round caps are half discs beyond each end, reaching one pixel back into the stroke: whole discs would darken
    // a translucent arc (a track, a dimmed chart) where they overlap it, and discs that only touch the stroke leave a
    // hairline seam between the two anti-aliased edges.
    private static void Arc(ImDrawListPtr drawList, Vector2 center, float radius, float from, float to, Color color, float thickness)
    {
        if (!color.IsVisible || radius <= 0f || thickness <= 0f)
        {
            return;
        }

        var packed = color.ToAbgr();
        drawList.PathArcTo(center, radius, from, to);
        drawList.PathStroke(packed, ImDrawFlags.None, thickness);
        var cap = thickness * 0.5f;
        Cap(drawList, center + Direction(to) * radius, cap, to, Direction(to + MathF.PI * 0.5f), packed);
        Cap(drawList, center + Direction(from) * radius, cap, from + MathF.PI, Direction(from - MathF.PI * 0.5f), packed);
    }

    private static void Cap(ImDrawListPtr drawList, Vector2 end, float radius, float startAngle, Vector2 outward, uint color)
    {
        var back = outward * CapOverlapPixels;
        drawList.PathArcTo(end, radius, startAngle, startAngle + MathF.PI);
        drawList.PathLineTo(end + Direction(startAngle + MathF.PI) * radius - back);
        drawList.PathLineTo(end + Direction(startAngle) * radius - back);
        drawList.PathFillConvex(color);
    }

    private static Vector2 Direction(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));
}

internal readonly record struct DonutRing(Vector2 Center, float Outer, float Thickness, float Lift)
{
    public float Middle => Outer - Thickness * 0.5f;

    public float Inner => Outer - Thickness;
}
