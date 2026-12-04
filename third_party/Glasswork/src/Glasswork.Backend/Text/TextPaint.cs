using System;
using System.Buffers;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

/// <summary>
/// Measures and draws text through the frame's fonts and a Look's type scale. A role's size times the user's text
/// scale times the UI scale picks the font, in the face the type scale gives the role (<see cref="TypeScale.Face"/>);
/// lines advance by the role's line height with the glyphs centred in it; measurements are cached per text, font,
/// size, wrap width and font generation. Everything draws in screen pixels into the draw list it is given, and nothing
/// allocates once the cache is warm.
/// </summary>
public static class TextPaint
{
    private const int MaxWrappedLines = 128;
    private const int StackBufferLength = 512;

    private static readonly TextMeasureCache Cache = new();
    private static readonly ImGuiTextMeasurer Measurer = new(Cache);

    /// <summary>The size the text takes at this scale: the widest line, and the line count times the role's line height.</summary>
    public static Vector2 Measure(ReadOnlySpan<char> text, TextStyle style, in Look look, float scale)
    {
        var measurer = Prepare(style, in look, scale);
        var measured = measurer.Measure(text, 0f);
        return new Vector2(measured.X, TextPlacement.LineCount(measured.Y, measurer.SizePixels) * measurer.Height);
    }

    /// <summary>
    /// The size text takes wrapped to <paramref name="maxWidth"/> pixels with the very line breaking
    /// <see cref="DrawWrapped(ImDrawListPtr, Rect, ReadOnlySpan{char}, TextStyle, Color, in Look, float, int, TextAlign)"/> paints: the widest line, and the line count times the role's line height, the count
    /// capped at <paramref name="maxLines"/> when that is above zero. A width of zero or less breaks at newlines only,
    /// so an unconstrained text measures as its single line.
    /// </summary>
    public static Vector2 MeasureWrapped(ReadOnlySpan<char> text, TextStyle style, in Look look, float scale, float maxWidth, int maxLines)
    {
        var measurer = Prepare(style, in look, scale);
        Span<Range> lines = stackalloc Range[MaxWrappedLines];
        var count = WrapLines(text, maxWidth, measurer, lines);
        if (count > lines.Length)
        {
            var overflow = OverflowSize(text, maxWidth, measurer);
            return maxLines > 0 ? new Vector2(overflow.X, MathF.Min(overflow.Y, maxLines * measurer.Height)) : overflow;
        }

        var shown = maxLines > 0 ? Math.Min(count, maxLines) : count;
        var widest = 0f;
        for (var lineIndex = 0; lineIndex < shown; lineIndex++)
        {
            widest = MathF.Max(widest, measurer.Width(text[lines[lineIndex]]));
        }

        return new Vector2(widest, shown * measurer.Height);
    }

    /// <summary>The height of one line of the style at this scale.</summary>
    public static float LineHeight(TextStyle style, in Look look, float scale)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.Type.LineHeight(style.Role) * scale;
    }

    /// <summary>Draws text with its top-left corner at a position; each line advances by the role's line height.</summary>
    public static void Draw(ImDrawListPtr drawList, Vector2 position, ReadOnlySpan<char> text, TextStyle style, Color color, in Look look, float scale)
    {
        if (drawList.IsNull || text.IsEmpty || !color.IsVisible)
        {
            return;
        }

        if (Inspector.Recording)
        {
            InspectorRecorder.Paint(InspectorRole.Ink, color, Rect.FromSize(position, Measure(text, style, in look, scale)));
        }

        var measurer = Prepare(style, in look, scale);
        var packed = color.ToAbgr();
        var top = position.Y + TextPlacement.HalfLeading(measurer.Height, measurer.SizePixels);
        while (true)
        {
            var newline = text.IndexOf('\n');
            var line = newline < 0 ? text : text[..newline];
            if (!line.IsEmpty && line[^1] == '\r')
            {
                line = line[..^1];
            }

            if (!line.IsEmpty)
            {
                drawList.AddText(measurer.Font, measurer.SizePixels, new Vector2(position.X, top), packed, line);
            }

            if (newline < 0)
            {
                return;
            }

            text = text[(newline + 1)..];
            top += measurer.Height;
        }
    }

    /// <summary>
    /// Draws one line inside a box, vertically centred and aligned, shortened with an ellipsis when it is wider than
    /// the box; under <see cref="TextTruncation.None"/> the box clips it instead. A text with line breaks shows its
    /// first line, the one a single-line measure sizes the box for.
    /// </summary>
    public static void DrawInBox(ImDrawListPtr drawList, Rect box, ReadOnlySpan<char> text, TextStyle style, Color color, in Look look, float scale, TextAlign align = TextAlign.Start, TextTruncation truncation = TextTruncation.End) =>
        DrawInBox(drawList, box, text, style, color, in look, scale, align, truncation, Scaling.None, box);

    // The clip is where TextTruncation.None stops the glyphs: the scaled box for a plain draw, wider for a painter that
    // moves the vertices afterwards (a tilt), so the moved glyphs are not cut where the box was.
    internal static void DrawInBox(ImDrawListPtr drawList, Rect box, ReadOnlySpan<char> text, TextStyle style, Color color, in Look look, float scale, TextAlign align, TextTruncation truncation, Scaling scaling, Rect clip)
    {
        text = FirstLine(text);
        if (drawList.IsNull || text.IsEmpty || !color.IsVisible || box.IsEmpty)
        {
            return;
        }

        if (Inspector.Recording)
        {
            InspectorRecorder.Paint(InspectorRole.Ink, color, scaling.Apply(box));
        }

        var measurer = Prepare(style, in look, scale);
        var packed = color.ToAbgr();
        var top = TextPlacement.CenteredTop(box.Y, box.Height, measurer.SizePixels);
        if (truncation == TextTruncation.None)
        {
            drawList.PushClipRect(clip.Min, clip.Max, true);
            DrawAligned(drawList, measurer, box, top, text, align, packed, scaling);
            drawList.PopClipRect();
            return;
        }

        var rented = text.Length > StackBufferLength ? ArrayPool<char>.Shared.Rent(text.Length) : null;
        Span<char> stack = stackalloc char[StackBufferLength];
        var buffer = rented != null ? rented.AsSpan(0, text.Length) : stack[..text.Length];
        var length = TextLayout.Truncate(text, box.Width, truncation, measurer, buffer);
        if (length > 0)
        {
            DrawAligned(drawList, measurer, box, top, buffer[..length], align, packed, scaling);
        }

        if (rented != null)
        {
            ArrayPool<char>.Shared.Return(rented);
        }
    }

    /// <summary>
    /// Draws text wrapped to the box's width from its top, each line aligned, and returns the height used. The box's
    /// height does not clip: size it from the result.
    /// </summary>
    public static float DrawWrapped(ImDrawListPtr drawList, Rect box, ReadOnlySpan<char> text, TextStyle style, Color color, in Look look, float scale, TextAlign align = TextAlign.Start) =>
        DrawWrapped(drawList, box, text, style, color, in look, scale, align, Scaling.None);

    internal static float DrawWrapped(ImDrawListPtr drawList, Rect box, ReadOnlySpan<char> text, TextStyle style, Color color, in Look look, float scale, TextAlign align, Scaling scaling)
    {
        if (Inspector.Recording && !drawList.IsNull)
        {
            RecordWrapped(box, text, style, color, in look, scale, 0, scaling);
        }

        var measurer = Prepare(style, in look, scale);
        Span<Range> lines = stackalloc Range[MaxWrappedLines];
        var count = WrapLines(text, box.Width, measurer, lines);
        var visible = !drawList.IsNull && color.IsVisible;
        var packed = color.ToAbgr();
        var halfLeading = TextPlacement.HalfLeading(measurer.Height, measurer.SizePixels);
        if (count > lines.Length)
        {
            if (visible)
            {
                var position = scaling.Apply(new Vector2(box.X, box.Y + halfLeading));
                drawList.AddText(measurer.Font, measurer.SizePixels * scaling.Factor, position, packed, text, TextPlacement.WidthBucket(box.Width) * scaling.Factor);
            }

            return OverflowSize(text, box.Width, measurer).Y;
        }

        for (var lineIndex = 0; lineIndex < count && visible; lineIndex++)
        {
            var line = text[lines[lineIndex]];
            if (line.IsEmpty)
            {
                continue;
            }

            var top = box.Y + lineIndex * measurer.Height + halfLeading;
            DrawAligned(drawList, measurer, box, top, line, align, packed, scaling);
        }

        return count * measurer.Height;
    }

    /// <summary>
    /// Draws text wrapped to the box's width from its top, at most <paramref name="maxLines"/> lines, the last of them
    /// ending in an ellipsis when more text follows it; returns the height used. The box's height does not clip.
    /// </summary>
    public static float DrawWrapped(ImDrawListPtr drawList, Rect box, ReadOnlySpan<char> text, TextStyle style, Color color, in Look look, float scale, int maxLines, TextAlign align = TextAlign.Start) =>
        DrawWrapped(drawList, box, text, style, color, in look, scale, maxLines, align, Scaling.None);

    internal static float DrawWrapped(ImDrawListPtr drawList, Rect box, ReadOnlySpan<char> text, TextStyle style, Color color, in Look look, float scale, int maxLines, TextAlign align, Scaling scaling)
    {
        var capacity = Math.Clamp(maxLines, 0, MaxWrappedLines);
        if (capacity == 0)
        {
            return 0f;
        }

        if (Inspector.Recording && !drawList.IsNull)
        {
            RecordWrapped(box, text, style, color, in look, scale, capacity, scaling);
        }

        var measurer = Prepare(style, in look, scale);
        Span<Range> lines = stackalloc Range[MaxWrappedLines];
        var count = TextLayout.BreakLines(text, box.Width, measurer, lines[..capacity]);
        var shown = Math.Min(count, capacity);
        if (drawList.IsNull || !color.IsVisible)
        {
            return shown * measurer.Height;
        }

        var packed = color.ToAbgr();
        var halfLeading = TextPlacement.HalfLeading(measurer.Height, measurer.SizePixels);
        for (var lineIndex = 0; lineIndex < shown; lineIndex++)
        {
            var top = box.Y + lineIndex * measurer.Height + halfLeading;
            if (lineIndex == shown - 1 && count > shown)
            {
                DrawCutLine(drawList, measurer, box, top, text[lines[lineIndex].Start..], align, packed, scaling);
                continue;
            }

            var line = text[lines[lineIndex]];
            if (!line.IsEmpty)
            {
                DrawAligned(drawList, measurer, box, top, line, align, packed, scaling);
            }
        }

        return shown * measurer.Height;
    }

    /// <summary>Draws an icon glyph centred on its ink rather than its advance box, so symbols of uneven width sit in the middle of a control.</summary>
    public static void Icon(ImDrawListPtr drawList, Vector2 center, ReadOnlySpan<char> glyph, float sizePixels, Color color, in Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (drawList.IsNull || glyph.IsEmpty || sizePixels <= 0f || !color.IsVisible)
        {
            return;
        }

        var font = Frame.Fonts.Font(look.Type.Face(TextRole.Icon), look.Type.Weight(TextRole.Icon), sizePixels);
        if (font.IsNull || font.FontSize <= 0f)
        {
            return;
        }

        if (Inspector.Recording)
        {
            InspectorRecorder.Paint(InspectorRole.Ink, color, Rect.FromCenter(center, new Vector2(sizePixels, sizePixels)));
        }

        var bounds = GlyphBounds(font, glyph);
        var origin = bounds.Origin(center, sizePixels / font.FontSize, sizePixels);
        drawList.AddText(font, sizePixels, origin, color.ToAbgr(), glyph);
    }

    private static void RecordWrapped(Rect box, ReadOnlySpan<char> text, TextStyle style, Color color, in Look look, float scale, int maxLines, Scaling scaling)
    {
        var height = MeasureWrapped(text, style, in look, scale, box.Width, maxLines).Y;
        InspectorRecorder.Paint(InspectorRole.Ink, color, scaling.Apply(Rect.FromSize(box.Min, new Vector2(box.Width, height))));
    }

    /// <summary>The measurer for a style at this scale, configured on the frame's font. The next call into this class reconfigures it, so use it before.</summary>
    internal static ITextMeasurer MeasurerFor(TextStyle style, in Look look, float scale) => Prepare(style, in look, scale);

    /// <summary>The frame's font for a style at this scale, in the face the Look gives its role: what text ImGui lays out itself (an input field) is pushed with, so it matches what this class measures and draws.</summary>
    internal static ImFontPtr FontFor(TextStyle style, in Look look, float scale)
    {
        ArgumentNullException.ThrowIfNull(look);
        var type = look.Type;
        return Frame.Fonts.Font(type.Face(style.Role), type.Weight(style), type.ScaledSize(style.Role) * scale);
    }

    // A paragraph that fits its line still hides the ones after it, so the ellipsis is appended before the fit; a paragraph that overflows gets its ellipsis where the fit cuts it.
    private static void DrawCutLine(ImDrawListPtr drawList, ImGuiTextMeasurer measurer, Rect box, float top, ReadOnlySpan<char> rest, TextAlign align, uint packed, Scaling scaling)
    {
        var newline = rest.IndexOf('\n');
        var line = FirstLine(rest);
        var length = line.Length + 1;
        var rented = length > StackBufferLength ? ArrayPool<char>.Shared.Rent(length * 2) : null;
        Span<char> stack = stackalloc char[StackBufferLength * 2];
        var buffer = rented != null ? rented.AsSpan(0, length * 2) : stack[..(length * 2)];
        var candidate = buffer[..length];
        line.CopyTo(candidate);
        candidate[line.Length] = TextLayout.Ellipsis;
        if (newline < 0)
        {
            candidate = candidate[..line.Length];
        }

        var written = TextLayout.Truncate(candidate, box.Width, TextTruncation.End, measurer, buffer[length..]);
        if (written > 0)
        {
            DrawAligned(drawList, measurer, box, top, buffer[length..(length + written)], align, packed, scaling);
        }

        if (rented != null)
        {
            ArrayPool<char>.Shared.Return(rented);
        }
    }

    private static ReadOnlySpan<char> FirstLine(ReadOnlySpan<char> text)
    {
        var newline = text.IndexOf('\n');
        if (newline < 0)
        {
            return text;
        }

        var line = text[..newline];
        return !line.IsEmpty && line[^1] == '\r' ? line[..^1] : line;
    }

    private static InkBounds GlyphBounds(ImFontPtr font, ReadOnlySpan<char> glyph)
    {
        var bounds = new InkBounds();
        while (!glyph.IsEmpty)
        {
            var status = Rune.DecodeFromUtf16(glyph, out var rune, out var consumed);
            if (consumed <= 0 || (status != OperationStatus.Done && status != OperationStatus.InvalidData))
            {
                break;
            }

            glyph = glyph[consumed..];
            var found = rune.Value <= ushort.MaxValue ? ImGui.FindGlyph(font, (ushort)rune.Value) : font.FallbackGlyph;
            if (found.IsNull)
            {
                continue;
            }

            bounds.Add(found.X0, found.Y0, found.X1, found.Y1, found.AdvanceX);
        }

        return bounds;
    }

    // The one line breaking measuring and painting share, so a box sized from MeasureWrapped holds exactly the lines DrawWrapped paints.
    private static int WrapLines(ReadOnlySpan<char> text, float maxWidth, ImGuiTextMeasurer measurer, Span<Range> lines) =>
        TextLayout.BreakLines(text, maxWidth, measurer, lines);

    // Past the lines laid out by hand, ImGui wraps the text itself: its size plus the leading above the first and below the last line.
    private static Vector2 OverflowSize(ReadOnlySpan<char> text, float maxWidth, ImGuiTextMeasurer measurer)
    {
        var measured = measurer.Measure(text, TextPlacement.WidthBucket(maxWidth));
        return new Vector2(measured.X, measured.Y + 2f * TextPlacement.HalfLeading(measurer.Height, measurer.SizePixels));
    }

    private static void DrawAligned(ImDrawListPtr drawList, ImGuiTextMeasurer measurer, Rect box, float top, ReadOnlySpan<char> text, TextAlign align, uint packed, Scaling scaling)
    {
        var width = align == TextAlign.Start ? 0f : measurer.Width(text);
        var left = box.X + TextPlacement.AlignOffset(box.Width, width, align);
        drawList.AddText(measurer.Font, measurer.SizePixels * scaling.Factor, scaling.Apply(new Vector2(left, top)), packed, text);
    }

    private static ImGuiTextMeasurer Prepare(TextStyle style, in Look look, float scale)
    {
        ArgumentNullException.ThrowIfNull(look);
        var type = look.Type;
        var sizePixels = type.ScaledSize(style.Role) * scale;
        var fonts = Frame.Fonts;
        Measurer.Configure(fonts.Font(type.Face(style.Role), type.Weight(style), sizePixels), sizePixels, type.LineHeight(style.Role) * scale, fonts.Generation);
        return Measurer;
    }

    // Text is laid out in its unscaled box with the measurer the layout used, so it wraps and truncates exactly as at
    // rest, and only the drawing shrinks toward the anchor: positions scale about it and glyphs draw at Factor their size.
    internal readonly record struct Scaling(Vector2 Anchor, float Factor)
    {
        public static readonly Scaling None = new(Vector2.Zero, 1f);

        public Vector2 Apply(Vector2 point) => Anchor + (point - Anchor) * Factor;

        public Rect Apply(Rect rect) => new(Apply(rect.Min), Apply(rect.Max));
    }
}
