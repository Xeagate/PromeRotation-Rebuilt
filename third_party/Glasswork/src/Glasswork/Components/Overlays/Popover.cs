using System;
using System.Numerics;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// A card anchored to a rect or a point: placed on the preferred side of its anchor and centred on it, flipped to the
/// opposite side when the preferred one lacks room, and slid along the anchor's edge to stay <see cref="Look.SpaceSmall"/>
/// inside the surface. The card scales and fades in and out through the surface's transitions. Its size comes from the
/// previous frame's layout through <see cref="Surface.LastRect"/>, so the card is declared invisible on its first frame,
/// when nothing has been measured yet, and placed from then on. A transparent pressable under the card closes it on a
/// click outside; the host closes it on Back
/// by calling <see cref="Close"/> when <see cref="Surface.BackRequested"/> is set after <see cref="Surface.End"/>.
/// Declare it last, so it paints above the rest of the surface.
/// </summary>
public sealed class Popover
{
    // The arrow's corners take this fraction of the Look's small radius.
    private const float ArrowCornerFraction = 0.25f;

    private static readonly BoxStyle NoWidth = new() { Width = 0f };
    private static readonly BoxStyle OutsideStyle = AbsoluteStyles.Scrim();

    private Rect anchor;
    private PopoverEdge preferred;
    private PopoverEdge side;
    private Vector2 cardSize;
    private Vector2 placed;
    private Vector2 parentOrigin;
    private Vector2 previousShift;
    private ulong shellKey;
    private bool measured;

    /// <summary>True from <see cref="Open"/> until <see cref="Close"/> or a click outside; the card keeps fading out after.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>The side of the anchor the card sits on after any flip; the preferred edge until the first placement.</summary>
    public PopoverEdge Edge => side;

    /// <summary>Opens the card next to <paramref name="anchor"/>, in surface pixels, on <paramref name="preferred"/> when there is room, else on the opposite side.</summary>
    public void Open(Rect anchor, PopoverEdge preferred = PopoverEdge.Bottom)
    {
        this.anchor = anchor;
        this.preferred = preferred;
        side = preferred;
        IsOpen = true;
    }

    /// <summary>Opens the card below a point, for a context menu at the pointer.</summary>
    public void OpenAt(Vector2 point) => Open(new Rect(point, point));

    /// <summary>Closes the card; it scales and fades out.</summary>
    public void Close() => IsOpen = false;

    /// <summary>Declares the popover: a transparent pressable over the surface, then the card at its resolved place; nothing while closed.</summary>
    public void Draw(Surface surface, IPopoverContent content, in PopoverStyle style = default)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(content);
        if (!IsOpen)
        {
            return;
        }

        using (surface.Pressable(OutsideStyle, out var outside))
        {
            if (outside.Clicked)
            {
                Close();
                return;
            }
        }

        var look = surface.Look;
        var scale = surface.Scale;
        var arrowSide = look.SpaceMedium;
        var margin = look.SpaceSmall * scale;
        var gap = (style.Arrow ? arrowSide * 0.5f : look.SpaceExtraSmall) * scale;
        Remeasure(surface);
        Place(surface.Size, margin, gap);
        var shift = placed - parentOrigin;
        var outer = AbsoluteStyles.At(Anchor.TopLeading);
        outer.Offset = shift / scale;
        outer.Opacity = measured ? 1f : 0f;
        outer.FocusScope = true;
        using (surface.Box(outer))
        using (surface.Row(NoWidth))
        using (var shell = surface.Column())
        {
            shellKey = surface.KeyOf(shell);
            previousShift = shift;
            using (surface.Column(CardStyle(look, in style)))
            {
                if (style.Arrow && measured)
                {
                    DrawArrow(surface, look, in style, arrowSide, scale);
                }

                using (surface.Box(new BoxStyle { Clip = true, Radius = look.RadiusLarge }))
                {
                    content.DrawPopover(surface, this);
                }
            }
        }
    }

    // Only an absolute node hugs its content in the solver and an in-flow one answers the proposal it gets, so the card
    // sits in a row with no width (an Auto child on a row's main axis is proposed nothing and hugs) inside a bare shell
    // that carries no transition: last frame's rect of the shell is the card's layout size, nothing wider than the card
    // ever sits under the pointer, and the shell's corner less last frame's shift is the parent's origin, which keeps
    // anchors in surface pixels exact inside a padded parent too.
    private void Remeasure(Surface surface)
    {
        var last = surface.LastRect(shellKey);
        measured = !last.IsEmpty;
        if (!measured)
        {
            return;
        }

        cardSize = last.Size;
        parentOrigin = last.Min - previousShift;
    }

    private void Place(Vector2 surfaceSize, float margin, float gap)
    {
        var size = measured ? cardSize : Vector2.Zero;
        if (preferred is PopoverEdge.Top or PopoverEdge.Bottom)
        {
            var below = anchor.Max.Y + gap;
            var above = anchor.Min.Y - gap - size.Y;
            var fitsBelow = below + size.Y + margin <= surfaceSize.Y;
            var fitsAbove = above >= margin;
            side = Choose(preferred, PopoverEdge.Bottom, fitsBelow, PopoverEdge.Top, fitsAbove);
            placed = new Vector2(Slide(anchor.Center.X - size.X * 0.5f, size.X, surfaceSize.X, margin), side == PopoverEdge.Bottom ? below : above);
            return;
        }

        var after = anchor.Max.X + gap;
        var before = anchor.Min.X - gap - size.X;
        var fitsTrailing = after + size.X + margin <= surfaceSize.X;
        var fitsLeading = before >= margin;
        side = Choose(preferred, PopoverEdge.Trailing, fitsTrailing, PopoverEdge.Leading, fitsLeading);
        placed = new Vector2(side == PopoverEdge.Trailing ? after : before, Slide(anchor.Center.Y - size.Y * 0.5f, size.Y, surfaceSize.Y, margin));
    }

    private static PopoverEdge Choose(PopoverEdge preferred, PopoverEdge first, bool firstFits, PopoverEdge second, bool secondFits)
    {
        if (preferred == first)
        {
            return firstFits || !secondFits ? first : second;
        }

        return secondFits || !firstFits ? second : first;
    }

    private static float Slide(float start, float length, float extent, float margin)
    {
        var most = MathF.Max(margin, extent - margin - length);
        return Math.Clamp(start, margin, most);
    }

    private static BoxStyle CardStyle(Look look, in PopoverStyle style)
    {
        var card = new BoxStyle
        {
            Transition = TransitionKind.Scale | TransitionKind.Fade,
            Background = style.Material ?? look.PanelMaterial,
            Radius = look.RadiusLarge,
            Shadow = look.ShadowColor,
            ShadowBlur = look.SpaceLarge,
            ShadowOffset = new Vector2(0f, look.SpaceExtraSmall),
        };
        if (style.Width > 0f)
        {
            card.Width = style.Width;
        }

        return card;
    }

    private void DrawArrow(Surface surface, Look look, in PopoverStyle style, float arrowSide, float scale)
    {
        var half = arrowSide * 0.5f;
        var reach = cardSize * (0.5f / scale) - new Vector2(look.RadiusLarge + half);
        var along = (anchor.Center - (placed + cardSize * 0.5f)) / scale;
        var arrow = AbsoluteStyles.At(side switch
        {
            PopoverEdge.Bottom => Anchor.Top,
            PopoverEdge.Top => Anchor.Bottom,
            PopoverEdge.Trailing => Anchor.Leading,
            _ => Anchor.Trailing,
        });
        arrow.Offset = side switch
        {
            PopoverEdge.Bottom => new Vector2(Within(along.X, reach.X), -half),
            PopoverEdge.Top => new Vector2(Within(along.X, reach.X), half),
            PopoverEdge.Trailing => new Vector2(-half, Within(along.Y, reach.Y)),
            _ => new Vector2(half, Within(along.Y, reach.Y)),
        };
        arrow.Width = arrowSide;
        arrow.Height = arrowSide;
        arrow.Radius = look.RadiusSmall * ArrowCornerFraction;
        arrow.Background = style.Material ?? look.PanelMaterial;
        surface.Decoration(arrow);
    }

    private static float Within(float value, float reach) => reach <= 0f ? 0f : Math.Clamp(value, -reach, reach);
}
