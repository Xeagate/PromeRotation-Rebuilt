using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Effects;

namespace Glasswork.Backend;

public static partial class Gw
{
    // A text placeholder's bar is this share of its line: about as tall as the role's letters with their ascenders.
    private const float SkeletonBarShare = 0.6f;

    // Glyph quads blend their colour across four vertices, so a band narrower than a few glyphs would light them in blocks.
    private const float TextBandLines = 3f;

    /// <summary>
    /// A placeholder block for content still loading, reserving one item of <paramref name="size"/> logical units the
    /// way <c>ImGui.Dummy</c> does: a width of zero or less fills the available width, a height of zero or less takes
    /// the Look's row height, and a radius below zero takes its small radius. It fills with the Look's
    /// <c>SecondaryFill</c> while a soft <c>Label</c> highlight sweeps across it on
    /// <see cref="Glasswork.Effects.ShimmerMath"/>'s period, read from <see cref="Frame.Time"/>. Every skeleton in one
    /// window (a child window counts as its own) shares one sweep across that window, so a page of placeholders
    /// shimmers as one wave. Under reduced motion it is a still fill.
    /// </summary>
    public static void Skeleton(Vector2 size, float radius = -1f)
    {
        var look = Frame.Look;
        var width = size.X > 0f ? Px(size.X) : MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var height = size.Y > 0f ? Px(size.Y) : Px(look.RowHeight);
        DrawSkeleton(new Vector2(width, height), Corners.All(Px(radius < 0f ? look.RadiusSmall : radius)), look.CornerStyle, nameof(Skeleton));
    }

    /// <summary>A round placeholder <paramref name="diameter"/> logical units across, for an avatar or an icon still loading; it shimmers and holds still as <see cref="Skeleton"/> does.</summary>
    public static void SkeletonCircle(float diameter)
    {
        var pixels = MathF.Max(Px(diameter), 1f);
        DrawSkeleton(new Vector2(pixels), Corners.All(pixels * 0.5f), CornerStyle.Circular, nameof(SkeletonCircle));
    }

    /// <summary>
    /// A paragraph placeholder: <paramref name="lines"/> bars (at least one) spaced at the line height of
    /// <paramref name="role"/>, each about as tall as the role's letters and as wide as the available width, the last
    /// one <paramref name="lastLineFraction"/> of that width, in one item as tall as the lines. The bars take the
    /// Look's small radius, at most half their height, and shimmer and hold still as <see cref="Skeleton"/> does.
    /// </summary>
    public static void SkeletonText(int lines = 3, float lastLineFraction = 0.6f, TextRole role = TextRole.Body)
    {
        var look = Frame.Look;
        var count = Math.Max(1, lines);
        var lineHeight = TextPaint.LineHeight(role, look, Frame.Scale);
        var width = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var size = new Vector2(width, lineHeight * count);
        var origin = ImGui.GetCursorScreenPos();
        var visible = ImGui.IsRectVisible(size);
        ImGui.Dummy(size);
        if (!visible)
        {
            return;
        }

        var bar = MathF.Max(1f, MathF.Round(lineHeight * SkeletonBarShare));
        var top = MathF.Round((lineHeight - bar) * 0.5f);
        var radius = Corners.All(MathF.Min(Px(look.RadiusSmall), bar * 0.5f));
        var lastShare = float.IsNaN(lastLineFraction) ? 1f : Math.Clamp(lastLineFraction, 0f, 1f);
        var drawList = ImGui.GetWindowDrawList();
        for (var line = 0; line < count; line++)
        {
            var lineWidth = line == count - 1 ? MathF.Round(width * lastShare) : width;
            var rect = Rect.FromSize(new Vector2(origin.X, origin.Y + line * lineHeight + top), new Vector2(lineWidth, bar));
            PaintSkeleton(drawList, rect, radius, look.CornerStyle);
        }

        Inspected(nameof(SkeletonText));
    }

    /// <summary>
    /// A line of text with a highlight sweeping across its glyphs, for a "Loading" label: measured, reserved and drawn
    /// as <see cref="Text"/> draws it (newlines start new lines, nothing wraps), in the Look's secondary label ink
    /// unless a colour is given. The glyphs the band passes over are lifted toward the Look's <c>Label</c>, brightened
    /// toward white in a dark appearance and toward the accent in a light one. The band crosses the text's own width
    /// on <see cref="Glasswork.Effects.ShimmerMath"/>'s period, read from <see cref="Frame.Time"/>, and is at least
    /// three lines wide, so it always spans several glyphs. Under reduced motion the text is drawn plain.
    /// </summary>
    public static void ShimmerText(ImU8String text, TextRole role = TextRole.Body, Color? color = null)
    {
        var look = Frame.Look;
        Span<char> stack = stackalloc char[ContentChars.StackLength];
        using var chars = new ContentChars(text.Span, stack);
        text.Recycle();
        var size = TextPaint.Measure(chars.Span, role, look, Frame.Scale);
        var origin = ImGui.GetCursorScreenPos();
        var disabled = IsDisabled();
        var visible = ImGui.IsRectVisible(size);
        ImGui.Dummy(size);
        if (!visible)
        {
            return;
        }

        var drawList = ImGui.GetWindowDrawList();
        var firstVertex = drawList.VtxBuffer.Size;
        TextPaint.Draw(drawList, origin, chars.Span, role, Dimmed(color ?? ShimmerInk.TextBase(look), disabled), look, Frame.Scale);
        if (!look.ReduceMotion)
        {
            var area = Rect.FromSize(origin, size);
            var bandWidth = MathF.Max(TextPaint.LineHeight(role, look, Frame.Scale) * TextBandLines, area.Width * ShimmerBand.WidthShare);
            var band = ShimmerBand.Across(area, Frame.Time, bandWidth);
            ShimmerShade.Lift(drawList, firstVertex, Dimmed(ShimmerInk.TextHighlight(look), disabled), in band);
        }

        Inspected(nameof(ShimmerText));
    }

    /// <summary>
    /// Fades a scrolling child's content out at its top and bottom edges while there is more to scroll past them. Call
    /// it inside the child, after its content and before <c>ImGui.EndChild</c>: the content's vertices drawn into the
    /// child's draw list so far (not the child's own background, border and scrollbar, which ImGui draws into the same
    /// list when the parent has drawn nothing yet) have their alpha multiplied by
    /// <see cref="Glasswork.Effects.EdgeFadeMath.Alpha"/> across the child's visible height (its inner clip rectangle),
    /// over <paramref name="top"/> logical units below the top edge while the child is scrolled down and
    /// <paramref name="bottom"/> above the bottom edge while it can scroll further. Each edge eases in over the Look's large spacing of scroll, so a fade never
    /// pops; a negative length takes twice the Look's large spacing, and zero leaves that edge sharp. Vertices fade one
    /// by one: text fades glyph by glyph, and a fill taller than the fade shades across its whole height, so keep tall
    /// backgrounds outside the child. Glass draws are callbacks rather than vertices and do not fade, so keep glass away
    /// from the edges. Close sections and cards before the call (they split the draw list). Under increased contrast
    /// nothing fades.
    /// </summary>
    public static void EdgeFade(float top = -1f, float bottom = -1f)
    {
        var look = Frame.Look;
        if (look.IncreaseContrast)
        {
            return;
        }

        var window = ImGuiP.GetCurrentWindow();
        var visible = new Rect(window.InnerClipRect.Min, window.InnerClipRect.Max);
        var scroll = ImGui.GetScrollY();
        var fallback = look.SpaceLarge * 2f;
        var length = new Insets(Px(top < 0f ? fallback : top), 0f, Px(bottom < 0f ? fallback : bottom), 0f);
        var room = new Insets(scroll, 0f, ImGui.GetScrollMaxY() - scroll, 0f);
        var area = new EdgeFadeArea(visible, length, room, Px(look.SpaceLarge));
        if (visible.IsEmpty || !area.IsActive)
        {
            return;
        }

        var drawList = ImGui.GetWindowDrawList();
        EdgeFadeVertices.Apply(drawList, EdgeFadeVertices.FirstContentVertex(drawList, visible), in area);
    }

    private static void DrawSkeleton(Vector2 size, Corners radius, CornerStyle style, string kind)
    {
        var origin = ImGui.GetCursorScreenPos();
        var visible = ImGui.IsRectVisible(size);
        ImGui.Dummy(size);
        if (!visible)
        {
            return;
        }

        PaintSkeleton(ImGui.GetWindowDrawList(), Rect.FromSize(origin, size), radius, style);
        Inspected(kind);
    }

    private static void PaintSkeleton(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style)
    {
        var look = Frame.Look;
        var disabled = IsDisabled();
        var fill = Dimmed(ShimmerInk.Base(look), disabled);
        if (look.ReduceMotion)
        {
            Paint.Fill(drawList, rect, radius, style, fill);
            return;
        }

        var band = ShimmerBand.Across(WindowRect(), Frame.Time);
        Paint.Shimmer(drawList, rect, radius, style, fill, Dimmed(ShimmerInk.Highlight(look), disabled), in band);
    }

    private static Rect WindowRect() => Rect.FromSize(ImGui.GetWindowPos(), ImGui.GetWindowSize());
}
