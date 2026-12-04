using System;

namespace Glasswork.Backend;

internal readonly record struct ContentRowLayout(float TitleX, float TitleWidth, float ValueX, float ValueWidth, float ChevronX, float ContentRight)
{
    public bool ShowsValue => ValueWidth > 0f;

    public static ContentRowLayout Compute(float left, float width, float padding, float iconWidth, float gap, float valueWidth, float chevronWidth, float minTitleWidth)
    {
        var contentLeft = left + padding;
        var contentRight = MathF.Max(contentLeft, left + width - padding);
        var titleX = iconWidth > 0f ? MathF.Min(contentLeft + iconWidth + gap, contentRight) : contentLeft;
        var chevronX = chevronWidth > 0f ? MathF.Max(titleX, contentRight - chevronWidth) : contentRight;
        var trailingRight = chevronWidth > 0f ? MathF.Max(titleX, chevronX - gap) : contentRight;
        var available = trailingRight - titleX;
        var fittedValue = valueWidth > 0f ? MathF.Min(valueWidth, MathF.Max(0f, available - minTitleWidth - gap)) : 0f;
        var valueX = trailingRight - fittedValue;
        var titleRight = fittedValue > 0f ? valueX - gap : trailingRight;
        return new ContentRowLayout(titleX, MathF.Max(0f, titleRight - titleX), valueX, fittedValue, chevronX, contentRight);
    }
}

internal static class ContentRowText
{
    public const int MaxSubtitleLines = 2;

    public static int SubtitleLines(ReadOnlySpan<char> subtitle, float width, ITextMeasurer measurer)
    {
        if (subtitle.IsEmpty)
        {
            return 0;
        }

        Span<Range> lines = stackalloc Range[MaxSubtitleLines];
        return Math.Min(MaxSubtitleLines, TextLayout.BreakLines(subtitle, width, measurer, lines));
    }

    public static float Height(float rowHeight, float titleLineHeight, float subtitleLineHeight, int subtitleLines, float tileHeight, float padding) =>
        MathF.Max(rowHeight, MathF.Max(titleLineHeight + subtitleLines * subtitleLineHeight, tileHeight) + 2f * padding);
}

internal static class ContentPopupPlacement
{
    public static float Top(float anchorTop, float anchorBottom, float height, float gap, float workTop, float workBottom)
    {
        var below = anchorBottom + gap;
        if (below + height <= workBottom)
        {
            return below;
        }

        var above = anchorTop - gap - height;
        if (above >= workTop)
        {
            return above;
        }

        return MathF.Max(workTop, workBottom - height);
    }
}
