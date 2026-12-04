using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Charts;

namespace Glasswork.Backend.Charts;

internal static partial class ChartPaint
{
    private static void DrawCard(ImDrawListPtr drawList, Rect bounds, Rect plot, ChartScale values, in ChartPicture picture, int category, Look look, float scale)
    {
        var categories = picture.Style.Categories.Span;
        var title = category < categories.Length ? categories[category] : null;
        var padding = look.SpaceSmall * scale;
        var lineHeight = TextPaint.LineHeight(LabelRole, look, scale);
        var titleHeight = string.IsNullOrEmpty(title) ? 0f : TextPaint.LineHeight(CardTitle, look, scale);
        var titleWidth = string.IsNullOrEmpty(title) ? 0f : TextPaint.Measure(title, CardTitle, look, scale).X;
        var dot = lineHeight * LegendDotFraction;
        var inner = look.SpaceExtraSmall * scale;
        var columnGap = look.SpaceMedium * scale;
        var maximumRows = Math.Max((int)((bounds.Height - padding * 2f - titleHeight) / lineHeight), 0);
        var format = picture.Style.ValueFormat.Span;
        Span<char> text = stackalloc char[ChartFormat.MaxLength];
        var labelWidth = 0f;
        var valueWidth = 0f;
        var rows = 0;
        for (var seriesIndex = 0; seriesIndex < picture.Series.Length && rows < maximumRows; seriesIndex++)
        {
            var length = ChartFormat.Value(TargetAt(in picture, seriesIndex, category), format, text);
            if (length == 0)
            {
                continue;
            }

            rows++;
            labelWidth = MathF.Max(labelWidth, LabelWidth(picture.Series[seriesIndex].Label, look, scale));
            valueWidth = MathF.Max(valueWidth, TextPaint.Measure(text[..length], CardValue, look, scale).X);
        }

        if (rows == 0 && titleHeight <= 0f)
        {
            return;
        }

        var content = MathF.Max(titleWidth, rows > 0 ? dot + inner + labelWidth + columnGap + valueWidth : 0f);
        var size = new Vector2(MathF.Min(MathF.Ceiling(content + padding * 2f), bounds.Width), titleHeight + rows * lineHeight + padding * 2f);
        var card = Rect.FromSize(CardOrigin(bounds, plot, in picture, category, size, look, scale), size);
        DrawCardSurface(drawList, card, look, scale);
        var top = card.Y + padding;
        var right = card.Max.X - padding;
        if (titleHeight > 0f)
        {
            var titleBox = new Rect(new Vector2(card.X + padding, top), new Vector2(right, top + titleHeight));
            TextPaint.DrawInBox(drawList, titleBox, title, CardTitle, look.Label, look, scale);
            top += titleHeight;
        }

        var emphasised = EmphasisedSeries(plot, values, in picture, category, look, scale);
        var drawn = 0;
        for (var seriesIndex = 0; seriesIndex < picture.Series.Length && drawn < rows; seriesIndex++)
        {
            var length = ChartFormat.Value(TargetAt(in picture, seriesIndex, category), format, text);
            if (length == 0)
            {
                continue;
            }

            var y = top + drawn * lineHeight;
            var left = card.X + padding;
            Paint.Circle(drawList, new Vector2(left + dot * 0.5f, y + lineHeight * 0.5f), dot * 0.5f, picture.Colors[seriesIndex]);
            var valueBox = new Rect(new Vector2(right - valueWidth, y), new Vector2(right, y + lineHeight));
            var labelBox = new Rect(new Vector2(left + dot + inner, y), new Vector2(MathF.Max(valueBox.X - columnGap, left + dot + inner), y + lineHeight));
            var labelInk = seriesIndex == emphasised ? look.Label : look.SecondaryLabel;
            TextPaint.DrawInBox(drawList, labelBox, picture.Series[seriesIndex].Label, LabelRole, labelInk, look, scale);
            TextPaint.DrawInBox(drawList, valueBox, text[..length], CardValue, look.Label, look, scale, TextAlign.End);
            drawn++;
        }
    }

    private static Vector2 CardOrigin(Rect bounds, Rect plot, in ChartPicture picture, int category, Vector2 size, Look look, float scale)
    {
        var anchor = CategoryX(in picture, plot, category);
        var reach = look.SpaceSmall * scale + (picture.Banded ? plot.Width / picture.Stride * 0.5f : 0f);
        var left = anchor + reach;
        if (left + size.X > bounds.Max.X)
        {
            left = anchor - reach - size.X;
        }

        left = MathF.Max(MathF.Min(left, bounds.Max.X - size.X), bounds.X);
        var top = MathF.Max(MathF.Min(plot.Y, bounds.Max.Y - size.Y), bounds.Y);
        return new Vector2(MathF.Round(left), MathF.Round(top));
    }

    private static void DrawCardSurface(ImDrawListPtr drawList, Rect card, Look look, float scale)
    {
        var radius = Corners.All(MathF.Min(look.RadiusMedium * scale, MathF.Min(card.Width, card.Height) * 0.5f));
        var blur = look.SpaceSmall * scale;
        Paint.Shadow(drawList, card, radius, look.CornerStyle, look.ShadowColor, blur, new Vector2(0f, look.SpaceExtraSmall * scale));
        Paint.Fill(drawList, card, radius, look.CornerStyle, Accessible.Surface(look, look.SecondaryBackground));
        var border = Accessible.BorderThickness(look);
        if (border > 0f)
        {
            Paint.Stroke(drawList, card, radius, look.CornerStyle, Accessible.Border(look), border * scale);
            return;
        }

        Paint.Stroke(drawList, card, radius, look.CornerStyle, look.Separator, Hairline(scale));
    }

    private static int EmphasisedSeries(Rect plot, ChartScale values, in ChartPicture picture, int category, Look look, float scale)
    {
        switch (picture.Kind)
        {
            case ChartKind.Bar:
                var seriesCount = picture.Series.Length;
                var gap = BarGap(look, scale);
                var width = ChartGeometry.BarWidth(plot.Width, picture.Stride, seriesCount, gap, look.ControlHeightLarge * scale);
                return ChartHitTest.Bar(plot.X, plot.Width, picture.Stride, seriesCount, width, gap, picture.Pointer.X, out _);
            case ChartKind.StackedBar:
                return StackedSeriesAt(in picture, category, values.Invert(picture.Pointer.Y));
            default:
                return -1;
        }
    }

    private static int StackedSeriesAt(in ChartPicture picture, int category, float value)
    {
        var above = 0f;
        var below = 0f;
        for (var seriesIndex = 0; seriesIndex < picture.Series.Length; seriesIndex++)
        {
            var shown = picture.ShownOf(seriesIndex)[category];
            if (!float.IsFinite(shown) || shown == 0f)
            {
                continue;
            }

            var from = shown > 0f ? above : below;
            var to = from + shown;
            if (value >= MathF.Min(from, to) && value <= MathF.Max(from, to))
            {
                return seriesIndex;
            }

            if (shown > 0f)
            {
                above = to;
                continue;
            }

            below = to;
        }

        return -1;
    }

    private static float TargetAt(in ChartPicture picture, int seriesIndex, int category) =>
        ChartData.ValueAt(picture.Series[seriesIndex].Values.Span, category);
}
