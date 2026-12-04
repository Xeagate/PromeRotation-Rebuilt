using System;
using System.Numerics;
using Glasswork.Components;

namespace Glasswork.Forms;

/// <summary>
/// Where a callout card sits beside the rect it explains, pure so it is tested without ImGui: a coach mark's card on
/// the preferred side of its spotlight, flipped to the opposite side when the preferred one has no room on the screen
/// and the opposite one does, and slid along that side to stay inside the screen.
/// </summary>
public static class CalloutPlacement
{
    /// <summary>
    /// The top-left corner of a <paramref name="card"/>-sized card beside <paramref name="target"/>: <paramref name="gap"/>
    /// away on the <paramref name="preferred"/> side and centred on the target along that side. When the card would
    /// cross the edge of <paramref name="screen"/> (kept <paramref name="margin"/> inside) there and fits on the opposite
    /// side, it goes there instead; when it fits on neither, it keeps the preferred side. Along the side it slides to stay
    /// inside the screen, and it stays inside on both axes whenever it is smaller than the screen. <paramref name="side"/>
    /// is the side it took.
    /// </summary>
    public static Vector2 Place(Rect target, Vector2 card, PopoverEdge preferred, float gap, float margin, Rect screen, out PopoverEdge side)
    {
        if (preferred is PopoverEdge.Top or PopoverEdge.Bottom)
        {
            var below = target.Max.Y + gap;
            var above = target.Min.Y - gap - card.Y;
            var fitsBelow = below + card.Y <= screen.Max.Y - margin;
            var fitsAbove = above >= screen.Min.Y + margin;
            side = Choose(preferred, PopoverEdge.Bottom, fitsBelow, PopoverEdge.Top, fitsAbove);
            var top = Slide(side == PopoverEdge.Bottom ? below : above, card.Y, screen.Min.Y, screen.Max.Y, margin);
            return new Vector2(Slide(target.Center.X - card.X * 0.5f, card.X, screen.Min.X, screen.Max.X, margin), top);
        }

        var after = target.Max.X + gap;
        var before = target.Min.X - gap - card.X;
        var fitsAfter = after + card.X <= screen.Max.X - margin;
        var fitsBefore = before >= screen.Min.X + margin;
        side = Choose(preferred, PopoverEdge.Trailing, fitsAfter, PopoverEdge.Leading, fitsBefore);
        var left = Slide(side == PopoverEdge.Trailing ? after : before, card.X, screen.Min.X, screen.Max.X, margin);
        return new Vector2(left, Slide(target.Center.Y - card.Y * 0.5f, card.Y, screen.Min.Y, screen.Max.Y, margin));
    }

    private static PopoverEdge Choose(PopoverEdge preferred, PopoverEdge first, bool firstFits, PopoverEdge second, bool secondFits)
    {
        if (preferred == first)
        {
            return firstFits || !secondFits ? first : second;
        }

        return secondFits || !firstFits ? second : first;
    }

    private static float Slide(float start, float length, float low, float high, float margin)
    {
        var least = low + margin;
        var most = MathF.Max(least, high - margin - length);
        return Math.Clamp(start, least, most);
    }
}
