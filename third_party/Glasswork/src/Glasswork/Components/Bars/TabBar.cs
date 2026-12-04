using System;
using System.Globalization;
using System.Numerics;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// A bar of tabs on the Look's bar material: one focusable pressable per item with its icon over its label, the
/// selected one in the accent ink behind a capsule that springs between items, and a badge pill at the icon's corner
/// when the item carries a count. Full width by default, or a floating capsule inset from the edges.
/// </summary>
public static class TabBar
{
    /// <summary>The largest count a badge spells out; past it the pill reads <see cref="BadgeOverflow"/>.</summary>
    public const int BadgeCeiling = 99;

    /// <summary>What a badge reads past <see cref="BadgeCeiling"/>.</summary>
    public const string BadgeOverflow = "99+";

    private static readonly BoxStyle Filler = new() { Width = Dimension.Fill() };

    /// <summary>
    /// Declares the bar and returns true when the selection changed this frame: a click on another item, or
    /// <see cref="NavKeys.Activate"/> on a focused one. <paramref name="selected"/> is the index of the selected item;
    /// out of range, no item is selected and no capsule draws.
    /// </summary>
    public static bool Draw(Surface surface, ref int selected, ReadOnlySpan<TabItem> items, in TabBarStyle style = default)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (!style.Floating)
        {
            return DrawBar(surface, ref selected, items, style.ShowLabels, false);
        }

        var inset = default(BoxStyle);
        inset.Width = Dimension.Fill();
        inset.Padding = Insets.All(surface.Look.SpaceLarge);
        using (surface.Box(in inset))
        {
            return DrawBar(surface, ref selected, items, style.ShowLabels, true);
        }
    }

    /// <summary>
    /// The height in logical units the bar takes for <paramref name="style"/>: the bar itself, plus the
    /// <see cref="Look.SpaceLarge"/> inset above and below it when it floats. Content that scrolls under a bar anchored to
    /// the bottom pads its end by this much so its last item can scroll clear of the bar.
    /// </summary>
    public static float Height(Look look, in TabBarStyle style)
    {
        ArgumentNullException.ThrowIfNull(look);
        var height = BarHeight(look);
        return style.Floating ? height + 2f * look.SpaceLarge : height;
    }

    private static float BarHeight(Look look) => look.ControlHeightLarge + 2f * look.SpaceSmall;

    private static bool DrawBar(Surface surface, ref int selected, ReadOnlySpan<TabItem> items, bool showLabels, bool floating)
    {
        var look = surface.Look;
        var changed = false;
        using (surface.Row(BarStyle(look, floating)))
        {
            DeclareSelectionCapsule(surface, look, selected, items.Length);
            for (var index = 0; index < items.Length; index++)
            {
                using (surface.Key(index))
                {
                    changed |= DrawItem(surface, look, in items[index], index, ref selected, showLabels);
                }
            }
        }

        return changed;
    }

    private static BoxStyle BarStyle(Look look, bool floating)
    {
        var height = BarHeight(look);
        var style = default(BoxStyle);
        style.Width = Dimension.Fill();
        style.Height = height;
        style.Padding = Insets.All(look.SpaceSmall);
        style.Background = look.BarMaterial;
        if (!floating)
        {
            return style;
        }

        style.Radius = Corners.All(height * 0.5f);
        style.Shadow = look.ShadowColor;
        style.ShadowBlur = look.SpaceLarge;
        style.ShadowOffset = new Vector2(0f, look.SpaceExtraSmall);
        return style;
    }

    private static void DeclareSelectionCapsule(Surface surface, Look look, int selected, int count)
    {
        if (selected < 0 || selected >= count)
        {
            return;
        }

        var layer = default(BoxStyle);
        var layout = LayoutStyle.Default;
        layout.Absolute = true;
        layout.Anchor = Anchor.TopLeading;
        layout.Axis = Axis.Horizontal;
        layout.Width = Dimension.Fill();
        layout.Height = Dimension.Fill();
        layout.Padding = Insets.All(look.SpaceSmall);
        layer.Layout = layout;
        var capsule = default(BoxStyle);
        capsule.Width = Dimension.Fill();
        capsule.Radius = Corners.All(look.ControlHeightLarge * 0.5f);
        capsule.Animate = look.Spring;
        if (look.ControlMaterial.IsGlass)
        {
            capsule.Background = look.ControlMaterial;
        }
        else
        {
            capsule.Fill = look.Fill;
        }

        using (surface.Box(in layer))
        {
            for (var index = 0; index < selected; index++)
            {
                surface.Decoration(in Filler);
            }

            surface.Decoration(in capsule);
            for (var index = selected + 1; index < count; index++)
            {
                surface.Decoration(in Filler);
            }
        }
    }

    private static bool DrawItem(Surface surface, Look look, in TabItem item, int index, ref int selected, bool showLabels)
    {
        var style = default(BoxStyle);
        style.Width = Dimension.Fill();
        style.Height = look.ControlHeightLarge;
        style.Justify = Justify.Center;
        style.Spacing = look.SpaceExtraSmall;
        using (surface.Pressable(in style, out var state))
        {
            var isSelected = index == selected;
            var ink = isSelected ? look.Accent : look.SecondaryLabel;
            DrawIcon(surface, look, in item, ink);
            if (showLabels)
            {
                surface.Text(item.Label, TextRole.Caption2, ink, TextAlign.Center, 1);
            }

            if (!state.Clicked || isSelected)
            {
                return false;
            }

            selected = index;
            return true;
        }
    }

    private static void DrawIcon(Surface surface, Look look, in TabItem item, Color ink)
    {
        var box = default(BoxStyle);
        box.Align = Align.Center;
        using (surface.Box(in box))
        {
            surface.Icon(item.Icon, look.Type.Size(TextRole.Icon), ink);
            if (item.Badge > 0)
            {
                DrawBadge(surface, look, item.Badge);
            }
        }
    }

    private static void DrawBadge(Surface surface, Look look, int badge)
    {
        var height = look.Type.LineHeight(TextRole.Caption2) + look.SpaceExtraSmall;
        var style = default(BoxStyle);
        var layout = LayoutStyle.Default;
        layout.Absolute = true;
        layout.Anchor = Anchor.Top;
        layout.Offset = new Vector2(look.Type.Size(TextRole.Icon) * 0.5f, -height * 0.5f);
        layout.Height = Dimension.Pixels(height);
        layout.MinWidth = height;
        layout.Padding = Insets.Symmetric(look.SpaceExtraSmall, 0f);
        layout.Justify = Justify.Center;
        style.Layout = layout;
        style.Fill = look.Destructive;
        style.Radius = Corners.All(height * 0.5f);
        Span<char> text = stackalloc char[BadgeOverflow.Length];
        var length = FormatBadge(badge, text);
        using (surface.Box(in style))
        {
            surface.Text(text[..length], TextRole.Caption2, look.OnAccent, TextAlign.Center, 1);
        }
    }

    private static int FormatBadge(int badge, Span<char> destination)
    {
        if (badge > BadgeCeiling)
        {
            BadgeOverflow.CopyTo(destination);
            return BadgeOverflow.Length;
        }

        badge.TryFormat(destination, out var written, default, CultureInfo.InvariantCulture);
        return written;
    }
}
