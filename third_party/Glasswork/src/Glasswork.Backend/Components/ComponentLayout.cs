using System;

namespace Glasswork.Backend.Components;

internal static class ComponentLayout
{
    public static float SearchFieldWidth(float rowWidth, float padding, float iconSize, float spacing, float clearWidth)
    {
        var width = rowWidth - 2f * padding - iconSize - spacing;
        if (clearWidth > 0f)
        {
            width -= clearWidth + spacing;
        }

        return MathF.Max(1f, width);
    }

    public static float ComposerFieldWidth(float barWidth, float padding, float spacing, float buttonWidth, bool attach)
    {
        var width = barWidth - 2f * padding - buttonWidth - spacing;
        if (attach)
        {
            width -= buttonWidth + spacing;
        }

        return MathF.Max(1f, width);
    }

    public static int ComposerLines(ReadOnlySpan<char> text, int maxLines) =>
        Math.Clamp(ControlsText.LineCount(text), 1, Math.Max(1, maxLines));

    public static bool HasContent(ReadOnlySpan<char> text) => !text.IsWhiteSpace();

    public static bool SubmitsOnEnter(bool enterPressed, bool shiftHeld) => enterPressed && !shiftHeld;

    public static float KnownWidth(float lastWidth, float fallback) => lastWidth > 0f ? lastWidth : MathF.Max(1f, fallback);
}
