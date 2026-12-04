using System;
using System.Numerics;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// A vertical scroll of fixed-height items that declares only the ones in view, plus an overscan on each side,
/// with a spacer above and below standing in for the rest, so the content size and the scrollbar stay exact while
/// a list of thousands costs a screenful of nodes.
/// </summary>
public static class VirtualList
{
    // How fast a list scrolls under a lifted row held at its very edge, in items per second; slower nearer the middle.
    private const float AutoScrollItemsPerSecond = 12f;

    /// <summary>
    /// Declares the list: a scroll that fills its parent's height unless <paramref name="style"/> sets one, and under
    /// <c>Key(index)</c> one box of <paramref name="itemHeight"/> logical pixels per item from the first visible minus
    /// <paramref name="overscan"/> to the last visible plus it, each filled by <paramref name="content"/>. Items sit
    /// <paramref name="itemHeight"/> plus the style's spacing apart below its top padding, and the spacers keep that
    /// pitch. The visible range comes from last frame's offset and the viewport height: the style's <c>Height</c> when it is in pixels,
    /// else the scroll's rect of last frame, else, on the first frame before the scroll was drawn, the surface height.
    /// Inside a <see cref="ListRows.Reorderable"/> scope the items are the order's entries (at most as many as it has):
    /// each box is keyed by its entry instead of its index, the <see cref="ListRows"/> row in it is the handle that
    /// lifts it, the lifted box stays declared while it is out of view, and the list scrolls while it is held near an
    /// edge.
    /// </summary>
    /// <returns>
    /// The scroll's key, what <see cref="Surface.KeyOf"/> gives for it, for <see cref="Surface.ScrollOffset"/>,
    /// <see cref="Surface.ScrollTo"/> and <see cref="Surface.LastRect"/>. Keep it in a field: a large-title
    /// <see cref="NavigationBar"/> declared above the list collapses with it by reading <c>surface.ScrollOffset(key).Y</c>
    /// into <see cref="NavigationBarStyle.ScrollOffset"/> on the next frame.
    /// </returns>
    public static ulong Draw(Surface surface, int count, float itemHeight, IListContent content, in BoxStyle style = default, int overscan = 2)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(content);
        if (!float.IsFinite(itemHeight) || itemHeight <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(itemHeight), itemHeight, "The item height must be a positive logical length.");
        }

        var reorder = ListReorder.IsOpen(surface);
        count = Math.Max(0, reorder ? Math.Min(count, ListReorder.Count) : count);
        overscan = Math.Max(0, overscan);
        var scrollStyle = style;
        if (scrollStyle.Height.Kind == DimensionKind.Auto)
        {
            scrollStyle.Height = Dimension.Fill();
        }

        using var scroll = surface.Scroll(Axis.Vertical, in scrollStyle);
        var key = surface.KeyOf(scroll);
        var layout = scrollStyle.Layout;
        var pitch = itemHeight + layout.Spacing;
        var pitchPixels = pitch * surface.Scale;
        var top = surface.ScrollOffset(key).Y - layout.Padding.Top * surface.Scale;
        var viewport = ViewportHeight(surface, key, in style);
        var first = Math.Clamp((int)MathF.Floor(top / pitchPixels) - overscan, 0, count);
        var last = Math.Clamp((int)MathF.Ceiling((top + viewport) / pitchPixels) + overscan, first - 1, count - 1);
        var lifted = -1;
        if (reorder)
        {
            ListReorder.FollowScroll(surface, surface.ScrollOffset(key).Y);
            lifted = ListReorder.LiftedPosition(surface);
            AutoScroll(surface, key, pitchPixels, lifted >= 0);
        }

        var items = new Items(surface, content, itemHeight, pitch, layout.Spacing, reorder, lifted);
        var next = 0;
        if (lifted >= 0 && lifted < first)
        {
            next = items.DeclareFrom(next, lifted, lifted);
        }

        next = items.DeclareFrom(next, first, last);
        if (lifted > last && lifted < count)
        {
            next = items.DeclareFrom(next, lifted, lifted);
        }

        items.DeclareGap(next, count);
        return key;
    }

    private static float ViewportHeight(Surface surface, ulong key, in BoxStyle style)
    {
        var layout = style.Layout;
        if (layout.Height.Kind == DimensionKind.Pixels)
        {
            return layout.Height.Value * surface.Scale;
        }

        var last = surface.LastRect(key);
        if (!last.IsEmpty)
        {
            return last.Height;
        }

        var height = surface.Size.Y;
        if (float.IsFinite(layout.MaxHeight))
        {
            height = MathF.Min(height, layout.MaxHeight * surface.Scale);
        }

        return height;
    }

    private static void AutoScroll(Surface surface, ulong key, float pitchPixels, bool holding)
    {
        var viewport = surface.LastRect(key);
        if (!holding || viewport.IsEmpty || pitchPixels <= 0f)
        {
            return;
        }

        var zone = pitchPixels * 0.5f;
        var pointer = surface.Pointer.Y;
        float depth;
        if (pointer < viewport.Y + zone)
        {
            depth = MathF.Max(-1f, (pointer - viewport.Y - zone) / zone);
        }
        else if (pointer > viewport.Max.Y - zone)
        {
            depth = MathF.Min(1f, (pointer - viewport.Max.Y + zone) / zone);
        }
        else
        {
            return;
        }

        var offset = surface.ScrollOffset(key);
        var step = depth * pitchPixels * AutoScrollItemsPerSecond * surface.DeltaSeconds;
        surface.ScrollTo(key, new Vector2(offset.X, MathF.Max(0f, offset.Y + step)), false);
    }

    private readonly ref struct Items
    {
        private readonly Surface surface;
        private readonly IListContent content;
        private readonly float itemHeight;
        private readonly float pitch;
        private readonly float spacing;
        private readonly bool reorder;
        private readonly int lifted;

        public Items(Surface surface, IListContent content, float itemHeight, float pitch, float spacing, bool reorder, int lifted)
        {
            this.surface = surface;
            this.content = content;
            this.itemHeight = itemHeight;
            this.pitch = pitch;
            this.spacing = spacing;
            this.reorder = reorder;
            this.lifted = lifted;
        }

        public int DeclareFrom(int next, int first, int last)
        {
            DeclareGap(next, first);
            for (var index = first; index <= last; index++)
            {
                DeclareItem(index);
            }

            return Math.Max(first, last + 1);
        }

        public void DeclareGap(int start, int end)
        {
            if (end <= start)
            {
                return;
            }

            var spacer = default(BoxStyle);
            spacer.Height = (end - start) * pitch - spacing;
            surface.Decoration(in spacer);
        }

        private void DeclareItem(int index)
        {
            var itemStyle = default(BoxStyle);
            itemStyle.Height = itemHeight;
            if (!reorder)
            {
                using (surface.Key(index))
                using (surface.Column(in itemStyle))
                {
                    content.DrawItem(surface, index);
                }

                return;
            }

            var isLifted = index == lifted;
            itemStyle.Offset = new Vector2(0f, ListReorder.Displacement(surface, index) / surface.Scale);
            if (!isLifted && ListReorder.Animating(surface))
            {
                itemStyle.Animate = surface.Look.Spring;
            }

            using (surface.Key(ListReorder.ItemAt(index)))
            using (var box = surface.Column(in itemStyle))
            {
                if (isLifted)
                {
                    surface.Mark(box.Node, SlotFlags.Raised);
                }

                ListReorder.EnterItem(index, pitch * surface.Scale);
                content.DrawItem(surface, index);
                ListReorder.LeaveItem();
            }
        }
    }
}
