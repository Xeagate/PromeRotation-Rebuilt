using System;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// A column of menu rows at <see cref="Look.RowHeight"/>, each a focusable pressable with an icon, a label and a
/// checkmark, washed with <see cref="Look.Fill"/> while hovered. Destructive rows take the destructive ink, disabled
/// rows the tertiary ink and no interaction, separators a hairline. Draw it inside a <see cref="Popover"/> or a
/// <see cref="Sheet"/>; it returns the index of the row clicked this frame, or -1.
/// </summary>
public static class Menu
{
    /// <summary>The checkmark of a checked row: FontAwesome's check (U+F00C), the face the Dalamud host binds to <see cref="TextRole.Icon"/>.</summary>
    public const string CheckGlyph = "";

    private const int LabelLines = 1;

    // The label takes what the row leaves, so a long one truncates before the checkmark instead of pushing it out.
    private static readonly BoxStyle LabelStyle = new() { Width = Dimension.Fill(), Justify = Justify.Center };

    /// <summary>Declares the rows and returns the index of the one clicked this frame, as the surface resolved it last frame, or -1.</summary>
    public static int Draw(Surface surface, ReadOnlySpan<MenuItem> items)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var look = surface.Look;
        var iconSize = look.Type.ScaledSize(TextRole.Icon);
        var aligned = HasIcons(items);
        var clicked = -1;
        using (surface.Column())
        {
            for (var index = 0; index < items.Length; index++)
            {
                ref readonly var item = ref items[index];
                using (surface.Key(index))
                {
                    if (item.Separator)
                    {
                        DrawSeparator(surface, look);
                    }
                    else if (item.Disabled)
                    {
                        DrawDisabled(surface, look, in item, aligned, iconSize);
                    }
                    else if (DrawRow(surface, look, in item, aligned, iconSize))
                    {
                        clicked = index;
                    }
                }
            }
        }

        return clicked;
    }

    private static bool HasIcons(ReadOnlySpan<MenuItem> items)
    {
        for (var index = 0; index < items.Length; index++)
        {
            if (!items[index].Separator && !string.IsNullOrEmpty(items[index].Icon))
            {
                return true;
            }
        }

        return false;
    }

    private static bool DrawRow(Surface surface, Look look, in MenuItem item, bool aligned, float iconSize)
    {
        using (surface.Pressable(RowStyle(look), out var state))
        {
            if (state.HoverAmount > 0f)
            {
                var wash = AbsoluteStyles.Filling(Anchor.TopLeading);
                wash.Fill = look.Fill.MultiplyAlpha(state.HoverAmount);
                surface.Decoration(wash);
            }

            var ink = item.Destructive ? look.Destructive : look.Label;
            var iconInk = item.Destructive ? look.Destructive : look.SecondaryLabel;
            DrawContent(surface, in item, aligned, iconSize, ink, iconInk, look.Accent);
            return state.Clicked;
        }
    }

    private static void DrawDisabled(Surface surface, Look look, in MenuItem item, bool aligned, float iconSize)
    {
        using (surface.Row(RowStyle(look)))
        {
            DrawContent(surface, in item, aligned, iconSize, look.TertiaryLabel, look.TertiaryLabel, look.TertiaryLabel);
        }
    }

    private static void DrawContent(Surface surface, in MenuItem item, bool aligned, float iconSize, Color ink, Color iconInk, Color checkInk)
    {
        if (!string.IsNullOrEmpty(item.Icon))
        {
            surface.Icon(item.Icon, iconSize, iconInk);
        }
        else if (aligned)
        {
            surface.Decoration(new BoxStyle { Width = iconSize, Height = iconSize });
        }

        using (surface.Column(LabelStyle))
        {
            surface.Text(item.Label, TextRole.Body, ink, TextAlign.Start, LabelLines, TextTruncation.End);
        }

        if (item.Checked)
        {
            surface.Icon(CheckGlyph, iconSize, checkInk);
        }
    }

    private static void DrawSeparator(Surface surface, Look look)
    {
        using (surface.Box(new BoxStyle { Padding = new Insets(look.SpaceExtraSmall, 0f, look.SpaceExtraSmall, 0f) }))
        {
            // A hairline is one device pixel, whatever the scale.
            surface.Decoration(new BoxStyle { Height = 1f / surface.Scale, Fill = look.Separator });
        }
    }

    private static BoxStyle RowStyle(Look look) => new()
    {
        Axis = Axis.Horizontal,
        Align = Align.Center,
        Spacing = look.SpaceSmall,
        Height = look.RowHeight,
        Padding = new Insets(0f, look.SpaceLarge, 0f, look.SpaceLarge),
    };
}
