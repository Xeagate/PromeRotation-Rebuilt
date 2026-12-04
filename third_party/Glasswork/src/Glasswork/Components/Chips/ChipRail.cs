using System;
using System.Numerics;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// One horizontal scroll of capsule chips that never wraps: focusable pressables at the Look's small control height,
/// the selected one filled with the accent under accent ink and the others with the fill under label ink, in semibold
/// footnote type. The selected chip scrolls into view when the selection changes.
/// </summary>
public static class ChipRail
{
    private const int SelectionSlot = 0;

    private static readonly TextStyle ChipText = new(TextRole.Footnote, FontWeight.Semibold);

    /// <summary>
    /// Declares the rail with one selected chip, <paramref name="selected"/> being its index (none when out of range),
    /// and returns true when the selection changed this frame. A click on another chip selects it; a click on the
    /// selected chip clears the selection when the style allows none. When the selection changes, by a click or by the
    /// caller, the rail scrolls the selected chip into view on the Look's spring, from the rects of last frame.
    /// </summary>
    public static bool Draw(Surface surface, ReadOnlySpan<string> labels, ref int selected, in ChipStyle style = default)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var look = surface.Look;
        var changed = false;
        var selectedKey = 0UL;
        using (var rail = surface.Scroll(Axis.Horizontal, RailStyle(look)))
        {
            for (var index = 0; index < labels.Length; index++)
            {
                using (surface.Key(index))
                {
                    var wasSelected = index == selected;
                    var key = DrawChip(surface, look, labels[index], wasSelected, out var state);
                    if (state.Clicked && !wasSelected)
                    {
                        selected = index;
                        changed = true;
                    }
                    else if (state.Clicked && style.AllowNone)
                    {
                        selected = -1;
                        changed = true;
                    }

                    if (index == selected)
                    {
                        selectedKey = key;
                    }
                }
            }

            RevealSelection(surface, look, surface.KeyOf(rail), selected, selectedKey);
        }

        return changed;
    }

    /// <summary>Declares the rail with any number of selected chips, toggling <paramref name="selected"/>[index] on a click; returns true when a chip toggled this frame.</summary>
    public static bool DrawMulti(Surface surface, ReadOnlySpan<string> labels, Span<bool> selected)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (selected.Length < labels.Length)
        {
            throw new ArgumentException("The selection needs one flag per label.", nameof(selected));
        }

        var look = surface.Look;
        var changed = false;
        using (surface.Scroll(Axis.Horizontal, RailStyle(look)))
        {
            for (var index = 0; index < labels.Length; index++)
            {
                using (surface.Key(index))
                {
                    var wasSelected = selected[index];
                    DrawChip(surface, look, labels[index], wasSelected, out var state);
                    if (!state.Clicked)
                    {
                        continue;
                    }

                    selected[index] = !wasSelected;
                    changed = true;
                }
            }
        }

        return changed;
    }

    private static BoxStyle RailStyle(Look look)
    {
        var style = default(BoxStyle);
        style.Axis = Axis.Horizontal;
        style.Align = Align.Center;
        style.Spacing = look.SpaceSmall;
        style.Padding = Insets.All(look.SpaceExtraSmall);
        style.Width = Dimension.Fill();
        return style;
    }

    private static ulong DrawChip(Surface surface, Look look, ReadOnlySpan<char> label, bool selected, out NodeState state)
    {
        var style = default(BoxStyle);
        style.Axis = Axis.Horizontal;
        style.Align = Align.Center;
        style.Justify = Justify.Center;
        style.Height = look.ControlHeightSmall;
        style.Padding = Insets.Symmetric(look.SpaceMedium, 0f);
        style.Radius = Corners.All(look.ControlHeightSmall * 0.5f);
        style.Fill = selected ? look.Accent : look.Fill;
        using (var chip = surface.Pressable(in style, out state))
        {
            surface.Text(label, ChipText, selected ? look.OnAccent : look.Label, TextAlign.Center, 1);
            return surface.KeyOf(chip);
        }
    }

    private static void RevealSelection(Surface surface, Look look, ulong railKey, int selected, ulong selectedKey)
    {
        ref var remembered = ref surface.Value(SelectionSlot, selected);
        if ((int)remembered == selected)
        {
            return;
        }

        if (selectedKey == 0UL || TryReveal(surface, look, railKey, selectedKey))
        {
            remembered = selected;
        }
    }

    private static bool TryReveal(Surface surface, Look look, ulong railKey, ulong chipKey)
    {
        var chip = surface.LastRect(chipKey);
        var rail = surface.LastRect(railKey);
        if (chip.IsEmpty || rail.IsEmpty)
        {
            return false;
        }

        var margin = look.SpaceExtraSmall * surface.Scale;
        var lead = chip.Min.X - margin - rail.Min.X;
        var trail = chip.Max.X + margin - rail.Max.X;
        var shift = lead < 0f ? lead : MathF.Min(MathF.Max(trail, 0f), lead);
        if (shift != 0f)
        {
            surface.ScrollTo(railKey, surface.ScrollOffset(railKey) + new Vector2(shift, 0f), true);
        }

        return true;
    }
}
