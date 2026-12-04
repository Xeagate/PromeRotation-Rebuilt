using System;
using System.Numerics;

namespace Glasswork.Backend;

/// <summary>Measures tooltip text through <see cref="TextPaint"/> at the frame's scale and reports it in logical units.</summary>
internal readonly struct TooltipTextMeasure : ITooltipMeasure
{
    private readonly Look look;
    private readonly float scale;

    /// <summary>Measures with the fonts of <paramref name="look"/> at <paramref name="scale"/>.</summary>
    public TooltipTextMeasure(Look look, float scale)
    {
        this.look = look;
        this.scale = scale > 0f ? scale : 1f;
    }

    /// <inheritdoc />
    public Vector2 Measure(ReadOnlySpan<char> text, TextStyle style, float wrapWidth, int maxLines)
    {
        var pixels = wrapWidth > 0f || maxLines > 0
            ? TextPaint.MeasureWrapped(text, style, look, scale, wrapWidth * scale, maxLines)
            : TextPaint.Measure(text, style, look, scale);
        return pixels / scale;
    }

    /// <inheritdoc />
    public float LineHeight(TextStyle style) => look.Type.LineHeight(style.Role);
}
