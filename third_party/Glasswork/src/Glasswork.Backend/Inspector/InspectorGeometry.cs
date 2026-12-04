using System;
using System.Numerics;
using Glasswork.Layout;

namespace Glasswork.Backend;

/// <summary>The overlay's geometry: a node's padding bands, the gap a container's spacing leaves between two children, and where the card goes.</summary>
internal static class InspectorGeometry
{
    /// <summary>The bands <see cref="PaddingBands"/> writes at most.</summary>
    public const int MaxBands = 4;

    /// <summary>
    /// Writes the parts of <paramref name="rect"/> its <paramref name="padding"/> (in pixels) covers into
    /// <paramref name="bands"/>: the top and bottom bands across the whole width, then the left and right ones between
    /// them; a side without padding writes nothing. Returns how many it wrote.
    /// </summary>
    public static int PaddingBands(Rect rect, Insets padding, Span<Rect> bands)
    {
        var inner = Inner(rect, padding);
        var count = 0;
        count = Band(bands, count, new Rect(rect.Min, new Vector2(rect.Max.X, inner.Min.Y)));
        count = Band(bands, count, new Rect(new Vector2(rect.Min.X, inner.Max.Y), rect.Max));
        count = Band(bands, count, new Rect(new Vector2(rect.Min.X, inner.Min.Y), new Vector2(inner.Min.X, inner.Max.Y)));
        return Band(bands, count, new Rect(new Vector2(inner.Max.X, inner.Min.Y), new Vector2(rect.Max.X, inner.Max.Y)));
    }

    /// <summary><paramref name="rect"/> inside its <paramref name="padding"/>, never turned inside out.</summary>
    public static Rect Inner(Rect rect, Insets padding)
    {
        var min = rect.Min + new Vector2(padding.Left, padding.Top);
        var max = rect.Max - new Vector2(padding.Right, padding.Bottom);
        return new Rect(Vector2.Min(min, rect.Max), Vector2.Max(max, Vector2.Min(min, rect.Max)));
    }

    /// <summary>
    /// The space between two consecutive children of a container stacking along <paramref name="axis"/>, across the
    /// container's <paramref name="inner"/> box: empty when they touch or overlap.
    /// </summary>
    public static Rect Gap(Rect previous, Rect next, Rect inner, Axis axis)
    {
        var gap = axis == Axis.Horizontal
            ? new Rect(new Vector2(previous.Max.X, inner.Min.Y), new Vector2(next.Min.X, inner.Max.Y))
            : new Rect(new Vector2(inner.Min.X, previous.Max.Y), new Vector2(inner.Max.X, next.Min.Y));
        return gap.IsEmpty ? Rect.Empty : gap;
    }

    /// <summary>
    /// Where a card of <paramref name="size"/> goes beside <paramref name="target"/>: to its right with a
    /// <paramref name="gap"/>, or to its left when the right has no room, top-aligned with it, and kept
    /// <paramref name="margin"/> inside <paramref name="screen"/>.
    /// </summary>
    public static Vector2 CardPosition(Rect target, Vector2 size, Rect screen, float gap, float margin)
    {
        var left = screen.Min.X + margin;
        var right = screen.Max.X - margin - size.X;
        var x = target.Max.X + gap;
        if (x > right)
        {
            x = target.Min.X - gap - size.X;
        }

        var top = screen.Min.Y + margin;
        var bottom = screen.Max.Y - margin - size.Y;
        return new Vector2(Math.Clamp(x, left, MathF.Max(left, right)), Math.Clamp(target.Min.Y, top, MathF.Max(top, bottom)));
    }

    private static int Band(Span<Rect> bands, int count, Rect band)
    {
        if (band.IsEmpty || count >= bands.Length)
        {
            return count;
        }

        bands[count] = band;
        return count + 1;
    }
}
