using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Surfaces;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Backend.Components;

/// <summary>
/// A search capsule declared into a surface: a <see cref="Look.TertiaryBackground"/> capsule at <see cref="Look.ControlHeight"/>
/// holding a magnifier, a borderless <see cref="Gw.TextField"/> embedded through <see cref="SurfaceHost.Embed"/>, and a
/// clear button while the text is not empty. The field is ImGui's, so editing, selection, the clipboard, IME and CJK
/// input are ImGui's own; the capsule, the glyph and the clear button are surface nodes, so they take the Look at draw
/// time and paint in the surface's order. The embedded field paints in that order too, so an overlay covers it, and
/// <see cref="SurfaceHost"/> keeps the pointer from it wherever a node declared after it covers it, so a sheet or a
/// popover over the field takes its own clicks. <c>interactive: false</c> shows the text as a surface label in the
/// capsule's place instead of a live field.
/// </summary>
public static class SearchField
{
    /// <summary>The magnifier: FontAwesome's search (U+F002), the face the Dalamud host binds to <see cref="TextRole.Icon"/>.</summary>
    public const string SearchGlyph = "";

    /// <summary>The clear button's glyph: FontAwesome's times-circle (U+F057).</summary>
    public const string ClearGlyph = "";

    /// <summary>The most characters the field accepts.</summary>
    public const int MaxLength = 256;

    /// <summary>
    /// Declares the capsule, the glyph, the embedded field and the clear button. <paramref name="width"/> fixes the
    /// capsule's width in logical units; zero fills the parent. Returns true on the frames the text changed, by typing
    /// or by the clear button.
    /// </summary>
    public static bool Draw(SurfaceHost host, ref string text, ImU8String hint, float width = 0f, bool interactive = true)
    {
        ArgumentNullException.ThrowIfNull(host);
        var surface = host.Surface;
        var look = surface.Look;
        var rowHeight = MathF.Max(look.ControlHeight, look.MinHit);
        var iconSize = look.Type.ScaledSize(TextRole.Icon);
        var hasText = text.Length > 0;
        var changed = false;
        using (var row = surface.Row(RowStyle(look, width, rowHeight)))
        {
            var rowWidth = width > 0f ? width : ComponentLayout.KnownWidth(surface.LastRect(surface.KeyOf(row)).Width / surface.Scale, surface.Size.X / surface.Scale);
            surface.Decoration(CapsuleStyle(look));
            surface.Icon(SearchGlyph, iconSize, look.SecondaryLabel);
            var fieldWidth = ComponentLayout.SearchFieldWidth(rowWidth, look.SpaceMedium, iconSize, look.SpaceSmall, hasText ? look.ControlHeightSmall : 0f);
            changed |= DrawField(host, look, ref text, hint, new Vector2(fieldWidth, rowHeight), interactive);
            if (hasText && DrawClear(surface, look, interactive))
            {
                text = string.Empty;
                changed = true;
            }
        }

        return changed;
    }

    private static bool DrawField(SurfaceHost host, Look look, ref string text, ImU8String hint, Vector2 size, bool interactive)
    {
        if (!interactive)
        {
            DrawStandIn(host.Surface, look, text, hint, size);
            return false;
        }

        var field = host.Embed(size);
        if (field.IsEmpty)
        {
            hint.Recycle();
            return false;
        }

        return Gw.TextField(ref text, hint, default, MaxLength, false, default, ImGuiInputTextFlags.None, true);
    }

    private static void DrawStandIn(Surface surface, Look look, ReadOnlySpan<char> text, ImU8String hint, Vector2 size)
    {
        Span<char> stack = stackalloc char[ContentChars.StackLength];
        using var hintChars = new ContentChars(hint.Span, stack);
        hint.Recycle();
        var style = default(BoxStyle);
        style.Width = size.X;
        style.Height = size.Y;
        style.Justify = Justify.Center;
        style.Padding = Insets.Symmetric(look.SpaceMedium, 0f);
        using (surface.Box(style))
        {
            if (text.IsEmpty)
            {
                surface.Text(hintChars.Span, TextRole.Body, look.TertiaryLabel, TextAlign.Start, 1);
                return;
            }

            surface.Text(text, TextRole.Body, look.Label, TextAlign.Start, 1);
        }
    }

    private static bool DrawClear(Surface surface, Look look, bool interactive)
    {
        var side = look.ControlHeightSmall;
        var style = default(BoxStyle);
        style.Width = side;
        style.Height = side;
        style.Justify = Justify.Center;
        style.Align = Align.Center;
        style.Radius = Corners.All(side * 0.5f);
        using (surface.Pressable(style, out var state))
        {
            surface.Icon(ClearGlyph, look.Type.ScaledSize(TextRole.Icon), Color.Lerp(look.TertiaryLabel, look.SecondaryLabel, state.HoverAmount));
            return interactive && state.Clicked;
        }
    }

    private static BoxStyle RowStyle(Look look, float width, float height)
    {
        var style = default(BoxStyle);
        style.Axis = Axis.Horizontal;
        style.Align = Align.Center;
        style.Spacing = look.SpaceSmall;
        style.Padding = Insets.Symmetric(look.SpaceMedium, 0f);
        style.Height = height;
        style.Width = width > 0f ? Dimension.Pixels(width) : Dimension.Fill();
        return style;
    }

    private static BoxStyle CapsuleStyle(Look look)
    {
        var layout = LayoutStyle.Default;
        layout.Absolute = true;
        layout.Anchor = Anchor.Leading;
        layout.Width = Dimension.Fill();
        layout.Height = Dimension.Pixels(look.ControlHeight);
        var style = default(BoxStyle);
        style.Layout = layout;
        style.Fill = Accessible.Surface(look, look.TertiaryBackground);
        style.Radius = Corners.All(look.ControlHeight * 0.5f);
        style.Border = Accessible.Border(look);
        style.BorderWidth = Accessible.BorderThickness(look);
        return style;
    }
}
