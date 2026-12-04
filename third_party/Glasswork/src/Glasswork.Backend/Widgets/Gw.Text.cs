using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

public static partial class Gw
{
    /// <summary>
    /// A line of text in a type role, in the Look's label ink unless a colour is given, reserving one item the way
    /// <c>ImGui.Text</c> does. Newlines start new lines; nothing wraps.
    /// </summary>
    public static void Text(ImU8String text, TextRole role = TextRole.Body, Color? color = null)
    {
        var look = Frame.Look;
        Span<char> stack = stackalloc char[ContentChars.StackLength];
        using var chars = new ContentChars(text.Span, stack);
        text.Recycle();
        var size = TextPaint.Measure(chars.Span, role, look, Frame.Scale);
        var origin = ImGui.GetCursorScreenPos();
        var disabled = IsDisabled();
        var visible = ImGui.IsRectVisible(size);
        ImGui.Dummy(size);
        if (!visible)
        {
            return;
        }

        TextPaint.Draw(ImGui.GetWindowDrawList(), origin, chars.Span, role, Dimmed(color ?? look.Label, disabled), look, Frame.Scale);
        Inspected(nameof(Text));
    }

    /// <summary>
    /// Text wrapped to the content width in a type role, reserving the height it takes the way <c>ImGui.TextWrapped</c>
    /// does. Inside a section or card it wraps to the card's content width.
    /// </summary>
    public static void TextWrapped(ImU8String text, TextRole role = TextRole.Body, Color? color = null)
    {
        var look = Frame.Look;
        Span<char> stack = stackalloc char[ContentChars.StackLength];
        using var chars = new ContentChars(text.Span, stack);
        text.Recycle();
        var origin = ImGui.GetCursorScreenPos();
        var width = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var box = Rect.FromSize(origin, new Vector2(width, TextPaint.LineHeight(role, look, Frame.Scale)));
        var ink = Dimmed(color ?? look.Label, IsDisabled());
        var height = TextPaint.DrawWrapped(ImGui.GetWindowDrawList(), box, chars.Span, role, ink, look, Frame.Scale);
        ImGui.Dummy(new Vector2(width, height));
        Inspected(nameof(TextWrapped));
    }

    /// <summary>A heading in the Title role, with the Look's large spacing above it and small spacing below it.</summary>
    public static void Heading(ImU8String text)
    {
        var look = Frame.Look;
        Span<char> stack = stackalloc char[ContentChars.StackLength];
        using var chars = new ContentChars(text.Span, stack);
        text.Recycle();
        var spacingY = ImGui.GetStyle().ItemSpacing.Y;
        var above = MathF.Max(0f, Px(look.SpaceLarge) - spacingY);
        var below = MathF.Max(0f, Px(look.SpaceSmall) - spacingY);
        var size = TextPaint.Measure(chars.Span, TextRole.Title, look, Frame.Scale);
        var origin = ImGui.GetCursorScreenPos();
        var disabled = IsDisabled();
        var reserved = new Vector2(size.X, above + size.Y + below);
        var visible = ImGui.IsRectVisible(reserved);
        ImGui.Dummy(reserved);
        if (!visible)
        {
            return;
        }

        TextPaint.Draw(ImGui.GetWindowDrawList(), new Vector2(origin.X, origin.Y + above), chars.Span, TextRole.Title, Dimmed(look.Label, disabled), look, Frame.Scale);
        Inspected(nameof(Heading));
    }

    private static bool IsDisabled() => (ImGui.GetCurrentContext().CurrentItemFlags & ImGuiItemFlags.Disabled) != 0;
}
