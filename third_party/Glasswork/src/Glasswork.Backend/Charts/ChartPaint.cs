using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Charts;

namespace Glasswork.Backend.Charts;

internal static partial class ChartPaint
{
    private const TextRole LabelRole = TextRole.Caption;
    private const float DotRadiusInStrokes = 2f;
    private const float LegendDotFraction = 0.5f;

    // Bars of one group stand half the extra small spacing apart; a band's hover wash leaves a quarter of the gap between groups on each side.
    private const float BarGapFraction = 0.5f;
    private const float WashInsetFraction = 0.25f;

    // A tick a thousandth of a step past the shown range still draws, so float rounding never drops the end gridlines.
    private const float TickSlack = 1e-3f;

    private static readonly TextStyle CardTitle = new(TextRole.Footnote, FontWeight.Semibold);
    private static readonly TextStyle CardValue = new(TextRole.Caption, FontWeight.Semibold);

    public static float Stroke(Look look, float scale) => look.FocusRingThickness * scale;

    public static ChartLayout Layout(Rect bounds, in ChartStyle style, ReadOnlySpan<ChartSeries> series, Look look, float scale)
    {
        var lineHeight = TextPaint.LineHeight(LabelRole, look, scale);
        var gap = look.SpaceSmall * scale;
        var top = style.Axes ? lineHeight * 0.5f : look.SpaceExtraSmall * scale;
        var categoryRow = style.Axes && !style.Categories.IsEmpty ? gap + lineHeight : 0f;
        var legendLines = style.Legend && series.Length > 1 ? LegendLines(series, look, scale, bounds.Width) : 0;
        var legendRow = legendLines > 0 ? gap + legendLines * lineHeight : 0f;
        var bottom = MathF.Max(categoryRow + legendRow, top);
        return new ChartLayout(lineHeight, gap, top, bottom, categoryRow, legendLines);
    }

    public static Rect Plot(Rect bounds, in ChartLayout layout, in ChartPicture picture, Look look, float scale)
    {
        var style = picture.Style;
        var leading = style.Axes ? ValueColumn(picture.Ticks, style.ValueFormat.Span, look, scale) + layout.Gap : 0f;
        var trailing = look.SpaceExtraSmall * scale;
        var inner = new Rect(bounds.Min, new Vector2(MathF.Max(bounds.Max.X - trailing, bounds.X), bounds.Max.Y));
        return ChartGeometry.Plot(inner, leading, layout.Top, layout.Bottom);
    }

    public static int HoveredCategory(in ChartPicture picture, Rect plot)
    {
        if (!picture.Hovered || !picture.Style.Hover || picture.Stride <= 0 || plot.IsEmpty)
        {
            return -1;
        }

        var x = picture.Pointer.X;
        return picture.Banded
            ? ChartHitTest.Band(plot.X, plot.Width, picture.Stride, x)
            : ChartHitTest.NearestPoint(plot.X, plot.Width, picture.Stride, x);
    }

    public static void Chart(ImDrawListPtr drawList, Rect bounds, in ChartLayout layout, in ChartPicture picture, Look look, float scale)
    {
        var plot = Plot(bounds, in layout, in picture, look, scale);
        var values = ChartScale.Vertical(picture.Minimum, picture.Maximum, plot);
        var hovered = HoveredCategory(in picture, plot);
        DrawGrid(drawList, bounds, plot, values, in layout, in picture, look, scale);
        if (picture.Banded && hovered >= 0)
        {
            DrawBandWash(drawList, plot, picture.Stride, hovered, look, scale);
        }

        var stroke = Stroke(look, scale);
        var reach = new Vector2(stroke * DotRadiusInStrokes);
        drawList.PushClipRect(plot.Min - reach, plot.Max + reach, true);
        DrawSeries(drawList, plot, values, in picture, look, scale);
        drawList.PopClipRect();
        if (!picture.Banded && hovered >= 0)
        {
            DrawGuide(drawList, plot, values, in picture, hovered, look, scale);
        }

        DrawCategoryLabels(drawList, bounds, plot, in layout, in picture, hovered, look, scale);
        DrawLegend(drawList, bounds, plot, in layout, in picture, look, scale);
        if (hovered >= 0)
        {
            DrawCard(drawList, bounds, plot, values, in picture, hovered, look, scale);
        }
    }

    public static void Sparkline(ImDrawListPtr drawList, Rect bounds, ReadOnlySpan<float> shown, Color color, bool fill, Look look, float scale)
    {
        if (!ChartData.Extent(shown, out var minimum, out var maximum))
        {
            return;
        }

        var stroke = Stroke(look, scale);
        var plot = bounds.Inset(new Vector2(stroke * 0.5f, stroke));
        if (plot.IsEmpty)
        {
            return;
        }

        var values = ChartScale.Vertical(minimum, maximum, plot);
        if (fill)
        {
            FillAreas(drawList, plot, values, shown, plot.Max.Y, color, look.SecondaryFill.A);
        }

        DrawLine(drawList, plot, values, shown, color, stroke);
    }

    private static void DrawSeries(ImDrawListPtr drawList, Rect plot, ChartScale values, in ChartPicture picture, Look look, float scale)
    {
        var stroke = Stroke(look, scale);
        switch (picture.Kind)
        {
            case ChartKind.Bar:
                DrawBars(drawList, plot, values, in picture, look, scale);
                return;
            case ChartKind.StackedBar:
                DrawStacks(drawList, plot, values, in picture, look, scale);
                return;
            case ChartKind.Area:
                var baseline = values.Map(Baseline(in picture));
                for (var seriesIndex = picture.Series.Length - 1; seriesIndex >= 0; seriesIndex--)
                {
                    FillAreas(drawList, plot, values, picture.ShownOf(seriesIndex), baseline, Ink(in picture, seriesIndex), look.SecondaryFill.A);
                }

                break;
        }

        for (var seriesIndex = picture.Series.Length - 1; seriesIndex >= 0; seriesIndex--)
        {
            DrawLine(drawList, plot, values, picture.ShownOf(seriesIndex), Ink(in picture, seriesIndex), stroke);
        }
    }

    private static void DrawLine(ImDrawListPtr drawList, Rect plot, ChartScale values, ReadOnlySpan<float> shown, Color color, float stroke)
    {
        if (!color.IsVisible)
        {
            return;
        }

        var packed = color.ToAbgr();
        var cursor = 0;
        while (ChartGeometry.NextRun(shown, ref cursor, out var start, out var length))
        {
            if (length == 1)
            {
                Paint.Circle(drawList, PointAt(plot, values, shown, start), stroke, color);
                continue;
            }

            var points = ChartScratch.Points(length);
            for (var index = 0; index < length; index++)
            {
                points[index] = PointAt(plot, values, shown, start + index);
            }

            drawList.AddPolyline(ref points[0], length, packed, ImDrawFlags.None, stroke);
        }
    }

    private static void FillAreas(ImDrawListPtr drawList, Rect plot, ChartScale values, ReadOnlySpan<float> shown, float baseline, Color color, float topAlpha)
    {
        if (!color.IsVisible || topAlpha <= 0f)
        {
            return;
        }

        var cursor = 0;
        while (ChartGeometry.NextRun(shown, ref cursor, out var start, out var length))
        {
            if (length < 2)
            {
                continue;
            }

            var points = ChartScratch.Points(length);
            for (var index = 0; index < length; index++)
            {
                points[index] = PointAt(plot, values, shown, start + index);
            }

            ChartArea.Fill(drawList, points, baseline, color, topAlpha);
        }
    }

    private static void DrawBars(ImDrawListPtr drawList, Rect plot, ChartScale values, in ChartPicture picture, Look look, float scale)
    {
        var seriesCount = picture.Series.Length;
        var categories = picture.Stride;
        var gap = BarGap(look, scale);
        var width = ChartGeometry.BarWidth(plot.Width, categories, seriesCount, gap, look.ControlHeightLarge * scale);
        var zero = values.Map(Baseline(in picture));
        var radius = look.RadiusSmall * scale;
        for (var seriesIndex = 0; seriesIndex < seriesCount; seriesIndex++)
        {
            var shown = picture.ShownOf(seriesIndex);
            var color = Ink(in picture, seriesIndex);
            for (var category = 0; category < categories; category++)
            {
                var value = shown[category];
                if (!float.IsFinite(value))
                {
                    continue;
                }

                var left = ChartGeometry.BarLeft(plot.X, plot.Width, category, categories, seriesIndex, seriesCount, width, gap);
                DrawBar(drawList, left, width, zero, values.Map(value), radius, true, look, color);
            }
        }
    }

    private static void DrawStacks(ImDrawListPtr drawList, Rect plot, ChartScale values, in ChartPicture picture, Look look, float scale)
    {
        var categories = picture.Stride;
        var width = ChartGeometry.BarWidth(plot.Width, categories, 1, 0f, look.ControlHeightLarge * scale);
        var radius = look.RadiusSmall * scale;
        var seam = Hairline(scale);
        for (var category = 0; category < categories; category++)
        {
            var left = ChartGeometry.BarLeft(plot.X, plot.Width, category, categories, 0, 1, width, 0f);
            OuterSegments(in picture, category, out var outerAbove, out var outerBelow);
            var above = 0f;
            var below = 0f;
            for (var seriesIndex = 0; seriesIndex < picture.Series.Length; seriesIndex++)
            {
                var value = picture.ShownOf(seriesIndex)[category];
                if (!float.IsFinite(value) || value == 0f)
                {
                    continue;
                }

                var from = value > 0f ? above : below;
                var to = from + value;
                var outer = seriesIndex == (value > 0f ? outerAbove : outerBelow);
                var start = values.Map(from);
                var end = values.Map(to);
                if (!outer)
                {
                    end = value > 0f ? MathF.Min(end + seam, start) : MathF.Max(end - seam, start);
                }

                DrawBar(drawList, left, width, start, end, radius, outer, look, Ink(in picture, seriesIndex));
                if (value > 0f)
                {
                    above = to;
                    continue;
                }

                below = to;
            }
        }
    }

    private static void OuterSegments(in ChartPicture picture, int category, out int above, out int below)
    {
        above = -1;
        below = -1;
        for (var seriesIndex = 0; seriesIndex < picture.Series.Length; seriesIndex++)
        {
            var value = picture.ShownOf(seriesIndex)[category];
            if (!float.IsFinite(value) || value == 0f)
            {
                continue;
            }

            if (value > 0f)
            {
                above = seriesIndex;
                continue;
            }

            below = seriesIndex;
        }
    }

    private static void DrawBar(ImDrawListPtr drawList, float left, float width, float from, float to, float radius, bool roundEnd, Look look, Color color)
    {
        var rect = new Rect(new Vector2(left, MathF.Min(from, to)), new Vector2(left + width, MathF.Max(from, to)));
        if (rect.IsEmpty)
        {
            return;
        }

        var corner = roundEnd ? MathF.Min(radius, MathF.Min(rect.Width, rect.Height) * 0.5f) : 0f;
        var corners = to <= from ? Corners.Top(corner) : Corners.Bottom(corner);
        Paint.Fill(drawList, rect, corners, look.CornerStyle, color);
    }

    private static void DrawBandWash(ImDrawListPtr drawList, Rect plot, int categories, int category, Look look, float scale)
    {
        var band = plot.Width / categories;
        var inset = band * (1f - ChartGeometry.BarFill) * WashInsetFraction;
        var left = plot.X + band * category;
        var wash = new Rect(new Vector2(left + inset, plot.Y), new Vector2(left + band - inset, plot.Max.Y));
        var radius = MathF.Min(look.RadiusSmall * scale, wash.Width * 0.5f);
        Paint.Fill(drawList, wash, Corners.All(radius), look.CornerStyle, look.SecondaryFill);
    }

    private static void DrawGuide(ImDrawListPtr drawList, Rect plot, ChartScale values, in ChartPicture picture, int category, Look look, float scale)
    {
        var hairline = Hairline(scale);
        var x = ControlsLayout.CrispLine(ChartGeometry.PointX(plot.X, plot.Width, category, picture.Stride), hairline);
        Paint.Hairline(drawList, new Vector2(x, plot.Y), new Vector2(x, plot.Max.Y), look.SecondaryLabel, hairline);
        var stroke = Stroke(look, scale);
        var radius = stroke * DotRadiusInStrokes;
        var ring = Accessible.Surface(look, look.SecondaryBackground);
        for (var seriesIndex = 0; seriesIndex < picture.Series.Length; seriesIndex++)
        {
            var shown = picture.ShownOf(seriesIndex);
            if (!float.IsFinite(shown[category]))
            {
                continue;
            }

            var center = PointAt(plot, values, shown, category);
            Paint.Circle(drawList, center, radius + stroke * 0.5f, ring);
            Paint.Circle(drawList, center, radius, Ink(in picture, seriesIndex));
        }
    }

    private static void DrawGrid(ImDrawListPtr drawList, Rect bounds, Rect plot, ChartScale values, in ChartLayout layout, in ChartPicture picture, Look look, float scale)
    {
        var style = picture.Style;
        if (!style.Grid && !style.Axes)
        {
            return;
        }

        var ticks = picture.Ticks;
        var hairline = Hairline(scale);
        var grid = Accessible.Separator(look).MultiplyAlpha(picture.Opacity);
        var ink = look.SecondaryLabel.MultiplyAlpha(picture.Opacity);
        var slack = ticks.Step * TickSlack;
        var low = MathF.Min(picture.Minimum, picture.Maximum) - slack;
        var high = MathF.Max(picture.Minimum, picture.Maximum) + slack;
        var half = layout.LineHeight * 0.5f;
        Span<char> text = stackalloc char[ChartFormat.MaxLength];
        var count = ticks.TickCount;
        for (var index = 0; index < count; index++)
        {
            var value = ticks.Tick(index);
            if (value < low || value > high)
            {
                continue;
            }

            var y = ControlsLayout.CrispLine(values.Map(value), hairline);
            if (style.Grid)
            {
                Paint.Hairline(drawList, new Vector2(plot.X, y), new Vector2(plot.Max.X, y), grid, hairline);
            }

            if (!style.Axes)
            {
                continue;
            }

            var length = ChartFormat.Value(value, style.ValueFormat.Span, text);
            var box = new Rect(new Vector2(bounds.X, y - half), new Vector2(plot.X - layout.Gap, y + half));
            TextPaint.DrawInBox(drawList, box, text[..length], LabelRole, ink, look, scale, TextAlign.End);
        }
    }

    private static float ValueColumn(ChartRange ticks, ReadOnlySpan<char> format, Look look, float scale)
    {
        Span<char> text = stackalloc char[ChartFormat.MaxLength];
        var widest = 0f;
        var count = ticks.TickCount;
        for (var index = 0; index < count; index++)
        {
            var length = ChartFormat.Value(ticks.Tick(index), format, text);
            widest = MathF.Max(widest, TextPaint.Measure(text[..length], LabelRole, look, scale).X);
        }

        return MathF.Ceiling(widest);
    }

    private static void DrawCategoryLabels(ImDrawListPtr drawList, Rect bounds, Rect plot, in ChartLayout layout, in ChartPicture picture, int hovered, Look look, float scale)
    {
        if (layout.CategoryRow <= 0f || picture.Stride <= 0)
        {
            return;
        }

        var labels = picture.Style.Categories.Span;
        var count = Math.Min(labels.Length, picture.Stride);
        var widest = 0f;
        for (var category = 0; category < count; category++)
        {
            widest = MathF.Max(widest, LabelWidth(labels[category], look, scale));
        }

        var spacing = picture.Banded || picture.Stride <= 1 ? plot.Width / picture.Stride : plot.Width / (picture.Stride - 1);
        var stride = ChartGeometry.LabelStride(spacing, widest, layout.Gap);
        var top = plot.Max.Y + layout.Gap;
        for (var category = 0; category < count; category += stride)
        {
            var label = labels[category];
            var width = MathF.Min(LabelWidth(label, look, scale), bounds.Width);
            if (width <= 0f)
            {
                continue;
            }

            var center = CategoryX(in picture, plot, category);
            var left = Math.Clamp(center - width * 0.5f, bounds.X, bounds.Max.X - width);
            var ink = (category == hovered ? look.Label : look.SecondaryLabel).MultiplyAlpha(picture.Opacity);
            var box = new Rect(new Vector2(left, top), new Vector2(left + width, top + layout.LineHeight));
            TextPaint.DrawInBox(drawList, box, label, LabelRole, ink, look, scale, TextAlign.Center);
        }
    }

    private static int LegendLines(ReadOnlySpan<ChartSeries> series, Look look, float scale, float width)
    {
        var lineHeight = TextPaint.LineHeight(LabelRole, look, scale);
        var spacing = look.SpaceMedium * scale;
        var x = 0f;
        var lines = 1;
        for (var seriesIndex = 0; seriesIndex < series.Length; seriesIndex++)
        {
            var itemWidth = LegendItemWidth(series[seriesIndex].Label, lineHeight, look, scale);
            if (x > 0f && x + itemWidth > width)
            {
                lines++;
                x = 0f;
            }

            x += itemWidth + spacing;
        }

        return lines;
    }

    private static void DrawLegend(ImDrawListPtr drawList, Rect bounds, Rect plot, in ChartLayout layout, in ChartPicture picture, Look look, float scale)
    {
        if (layout.LegendLines <= 0)
        {
            return;
        }

        var lineHeight = layout.LineHeight;
        var dot = lineHeight * LegendDotFraction;
        var inner = look.SpaceExtraSmall * scale;
        var spacing = look.SpaceMedium * scale;
        var top = plot.Max.Y + layout.CategoryRow + layout.Gap;
        var ink = look.SecondaryLabel.MultiplyAlpha(picture.Opacity);
        var x = 0f;
        var line = 0;
        for (var seriesIndex = 0; seriesIndex < picture.Series.Length; seriesIndex++)
        {
            var label = picture.Series[seriesIndex].Label;
            var itemWidth = LegendItemWidth(label, lineHeight, look, scale);
            if (x > 0f && x + itemWidth > bounds.Width)
            {
                line++;
                x = 0f;
            }

            var left = bounds.X + x;
            var y = top + line * lineHeight;
            Paint.Circle(drawList, new Vector2(left + dot * 0.5f, y + lineHeight * 0.5f), dot * 0.5f, Ink(in picture, seriesIndex));
            var box = new Rect(new Vector2(left + dot + inner, y), new Vector2(MathF.Min(left + itemWidth, bounds.Max.X), y + lineHeight));
            TextPaint.DrawInBox(drawList, box, label, LabelRole, ink, look, scale);
            x += itemWidth + spacing;
        }
    }

    private static float LegendItemWidth(string? label, float lineHeight, Look look, float scale) =>
        lineHeight * LegendDotFraction + look.SpaceExtraSmall * scale + LabelWidth(label, look, scale);

    private static float LabelWidth(string? label, Look look, float scale) =>
        string.IsNullOrEmpty(label) ? 0f : MathF.Ceiling(TextPaint.Measure(label, LabelRole, look, scale).X);

    private static Vector2 PointAt(Rect plot, ChartScale values, ReadOnlySpan<float> shown, int category) =>
        new(ChartGeometry.PointX(plot.X, plot.Width, category, shown.Length), values.Map(shown[category]));

    private static float CategoryX(in ChartPicture picture, Rect plot, int category) => picture.Banded
        ? ChartGeometry.BandCenter(plot.X, plot.Width, category, picture.Stride)
        : ChartGeometry.PointX(plot.X, plot.Width, category, picture.Stride);

    private static float Baseline(in ChartPicture picture)
    {
        var low = MathF.Min(picture.Minimum, picture.Maximum);
        var high = MathF.Max(picture.Minimum, picture.Maximum);
        return Math.Clamp(0f, low, high);
    }

    private static Color Ink(in ChartPicture picture, int seriesIndex) => picture.Colors[seriesIndex].MultiplyAlpha(picture.Opacity);

    private static float BarGap(Look look, float scale) => look.SpaceExtraSmall * scale * BarGapFraction;

    private static float Hairline(float scale) => MathF.Max(1f, MathF.Round(scale));
}
