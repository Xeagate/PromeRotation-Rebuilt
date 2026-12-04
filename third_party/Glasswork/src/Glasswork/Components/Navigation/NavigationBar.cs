using System;
using System.Numerics;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// The header of a screen: a row at <see cref="Look.ControlHeightLarge"/> on the bar material with a back chevron, the
/// title centred in <see cref="TextRole.Headline"/>, and a trailing area the caller fills. With
/// <see cref="NavigationBarStyle.LargeTitle"/> the title also sits large and leading under the row, and as
/// <see cref="NavigationBarStyle.ScrollOffset"/> rises to its height it moves up and fades while the centred title
/// fades in; the bar's height shrinks with it, so content below moves up too.
/// </summary>
public static class NavigationBar
{
    /// <summary>The back chevron: FontAwesome's chevron-left (U+F053), the face the Dalamud host binds to <see cref="TextRole.Icon"/>.</summary>
    public const string BackGlyph = "";

    // The centred title takes half the bar, so it never runs under the back button or the trailing items.
    private const float TitleWidthFraction = 0.5f;

    /// <summary>
    /// Opens the bar and returns its scope: the caller declares the trailing items inside it (they sit at the trailing
    /// edge, vertically centred) and disposes it to close the bar. <paramref name="backClicked"/> is true on the frame the
    /// back chevron was clicked, as the surface resolved it last frame.
    /// </summary>
    public static NodeScope Begin(Surface surface, ReadOnlySpan<char> title, bool showBack, out bool backClicked, in NavigationBarStyle style = default)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var look = surface.Look;
        var band = LargeTitleBand(look);
        var collapse = style.LargeTitle ? Collapse(style.ScrollOffset, band * surface.Scale) : 1f;
        var extra = band * (1f - collapse);
        var bar = new BoxStyle
        {
            Axis = Axis.Horizontal,
            Align = Align.Center,
            Spacing = look.SpaceSmall,
            Width = Dimension.Fill(),
            Height = look.ControlHeightLarge + extra,
            Padding = new Insets(0f, look.SpaceSmall, extra, look.SpaceSmall),
            Background = style.Material ?? look.BarMaterial,
        };
        var scope = surface.Row(bar);
        DrawTitle(surface, title, look, collapse);
        if (style.LargeTitle)
        {
            DrawLargeTitle(surface, title, look, band, collapse);
        }

        backClicked = showBack && DrawBack(surface, look);
        surface.Spacer();
        return scope;
    }

    /// <summary>The height of the large title area under the bar in logical units: the large title's line height plus <see cref="Look.SpaceSmall"/>; a scroll offset of this many pixels collapses it fully.</summary>
    public static float LargeTitleBand(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.Type.LineHeight(TextRole.LargeTitle) + look.SpaceSmall;
    }

    private static float Collapse(float scrollOffset, float bandPixels) => bandPixels <= 0f ? 1f : Easing.Clamp01(scrollOffset / bandPixels);

    private static void DrawTitle(Surface surface, ReadOnlySpan<char> title, Look look, float opacity)
    {
        if (opacity <= 0f)
        {
            return;
        }

        var box = AbsoluteStyles.At(Anchor.Top);
        box.Width = Dimension.Fraction(TitleWidthFraction);
        box.Height = look.ControlHeightLarge;
        box.Justify = Justify.Center;
        box.Opacity = opacity;
        using (surface.Column(box))
        {
            surface.Text(title, TextRole.Headline, look.Label, TextAlign.Center, 1, TextTruncation.End);
        }
    }

    private static void DrawLargeTitle(Surface surface, ReadOnlySpan<char> title, Look look, float band, float collapse)
    {
        var remaining = 1f - collapse;
        if (remaining <= 0f)
        {
            return;
        }

        var box = AbsoluteStyles.At(Anchor.BottomLeading);
        box.Width = Dimension.Fill();
        box.Height = band * remaining;
        box.Clip = true;
        box.Opacity = remaining;
        box.Padding = new Insets(0f, look.SpaceLarge, 0f, look.SpaceLarge);
        using (surface.Column(box))
        using (surface.Box(new BoxStyle { Offset = new Vector2(0f, -band * collapse) }))
        {
            surface.Text(title, TextRole.LargeTitle, look.Label, TextAlign.Start, 1, TextTruncation.End);
        }
    }

    private static bool DrawBack(Surface surface, Look look)
    {
        var button = new BoxStyle
        {
            Width = look.ControlHeightLarge,
            Height = look.ControlHeightLarge,
            Justify = Justify.Center,
            Align = Align.Center,
            Radius = look.RadiusMedium,
        };
        using (surface.Pressable(button, out var state))
        {
            if (state.HoverAmount > 0f)
            {
                var wash = AbsoluteStyles.Filling(Anchor.TopLeading);
                wash.Radius = look.RadiusMedium;
                wash.Fill = look.Fill.MultiplyAlpha(state.HoverAmount);
                surface.Decoration(wash);
            }

            surface.Icon(BackGlyph, look.Type.ScaledSize(TextRole.Icon), look.Accent);
            return state.Clicked;
        }
    }
}
