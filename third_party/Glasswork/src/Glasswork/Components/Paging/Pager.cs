using System;
using System.Numerics;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// Pages that swipe sideways: a horizontal scroll snapping to the pager's width, each page a clipped box as wide as
/// the pager, and a row of dots under them whose active one stretches into a capsule and springs between positions.
/// The page follows where the scroll settles, and setting it from outside scrolls there on the Look's spring.
/// </summary>
public static class Pager
{
    /// <summary>The diameter of an indicator dot, in logical pixels.</summary>
    public const float DotDiameter = 7f;

    /// <summary>The width the active dot stretches to, in logical pixels.</summary>
    public const float ActiveDotWidth = 18f;

    // Half a pixel: closer than that the pages cannot move on screen, so the offset counts as sitting on a page.
    private const float AlignmentTolerance = 0.5f;
    private const int PageSlot = 0;
    private const int PrimedSlot = 1;
    private const int WidthSlot = 2;

    private static readonly BoxStyle RootStyle = new() { Width = Dimension.Fill(), Height = Dimension.Fill() };

    /// <summary>
    /// Declares the pager, filling its parent. <paramref name="page"/> is clamped to the pages; it follows the scroll
    /// once the scroll has settled (not dragging, not moving), and a value the caller changed scrolls there animated.
    /// The pager reads its width from its own rect of last frame, so its first frame lays the pages out at the surface
    /// width and the second frame corrects them.
    /// </summary>
    public static void Draw(Surface surface, int pageCount, ref int page, IPagerContent content, in PagerStyle style = default)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(content);
        pageCount = Math.Max(0, pageCount);
        page = pageCount == 0 ? 0 : Math.Clamp(page, 0, pageCount - 1);
        using (var root = surface.Column(in RootStyle))
        {
            var last = surface.LastRect(surface.KeyOf(root));
            var measured = !last.IsEmpty;
            DrawPages(surface, pageCount, ref page, content, measured ? last.Width : surface.Size.X, measured);
            if (style.Indicator && pageCount > 1)
            {
                DrawIndicator(surface, surface.Look, pageCount, page);
            }
        }
    }

    private static void DrawPages(Surface surface, int pageCount, ref int page, IPagerContent content, float widthPixels, bool measured)
    {
        var widthLogical = widthPixels / surface.Scale;
        var scrollStyle = default(BoxStyle);
        scrollStyle.Axis = Axis.Horizontal;
        scrollStyle.Height = Dimension.Fill();
        scrollStyle.ScrollSnap = widthLogical;
        using var scroll = surface.Scroll(Axis.Horizontal, in scrollStyle);
        FollowOffset(surface, surface.KeyOf(scroll), pageCount, ref page, widthPixels, measured);
        var pageStyle = default(BoxStyle);
        pageStyle.Width = widthLogical;
        pageStyle.Clip = true;
        for (var index = 0; index < pageCount; index++)
        {
            using (surface.Key(index))
            using (surface.Column(in pageStyle))
            {
                content.DrawPage(surface, index);
            }
        }
    }

    private static void FollowOffset(Surface surface, ulong key, int pageCount, ref int page, float widthPixels, bool measured)
    {
        var primedNow = measured && PrimeOnce(surface);
        var resized = measured && Resized(surface, widthPixels);
        ref var remembered = ref surface.Value(PageSlot, page);
        var previous = (int)remembered;
        remembered = page;
        if (!measured || pageCount == 0)
        {
            return;
        }

        var target = new Vector2(page * widthPixels, 0f);
        if (primedNow || resized)
        {
            surface.ScrollTo(key, target, false);
            return;
        }

        if (page != previous)
        {
            surface.ScrollTo(key, target, true);
            return;
        }

        if (surface.IsScrollDragging(key) || surface.ScrollVelocity(key).X != 0f)
        {
            return;
        }

        var offset = surface.ScrollOffset(key).X;
        page = Math.Clamp((int)MathF.Round(offset / widthPixels), 0, pageCount - 1);
        remembered = page;
        var aligned = page * widthPixels;
        if (MathF.Abs(offset - aligned) > AlignmentTolerance)
        {
            surface.ScrollTo(key, new Vector2(aligned, 0f), false);
        }
    }

    private static bool PrimeOnce(Surface surface)
    {
        ref var primed = ref surface.Value(PrimedSlot, 0f);
        if (primed != 0f)
        {
            return false;
        }

        primed = 1f;
        return true;
    }

    private static bool Resized(Surface surface, float widthPixels)
    {
        ref var width = ref surface.Value(WidthSlot, widthPixels);
        var changed = MathF.Abs(width - widthPixels) > AlignmentTolerance;
        width = widthPixels;
        return changed;
    }

    private static void DrawIndicator(Surface surface, Look look, int pageCount, int page)
    {
        var row = default(BoxStyle);
        row.Axis = Axis.Horizontal;
        row.Align = Align.Center;
        row.Justify = Justify.Center;
        row.Spacing = look.SpaceSmall;
        row.Padding = Insets.Symmetric(0f, look.SpaceSmall);
        using (surface.Row(in row))
        {
            for (var index = 0; index < pageCount; index++)
            {
                var active = index == page;
                var dot = default(BoxStyle);
                dot.Width = active ? ActiveDotWidth : DotDiameter;
                dot.Height = DotDiameter;
                dot.Radius = Corners.All(DotDiameter * 0.5f);
                dot.Fill = active ? look.Label : look.TertiaryLabel;
                dot.Animate = look.Spring;
                using (surface.Key(index))
                {
                    surface.Decoration(in dot);
                }
            }
        }
    }
}
