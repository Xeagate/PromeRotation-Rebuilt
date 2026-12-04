using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Unicode;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

/// <summary>What the inspector's card and panel share: their card chrome, their hairlines, and window names read from ImGui.</summary>
internal static class InspectorChrome
{
    /// <summary>The width of every overlay hairline and outline at rest, in pixels.</summary>
    public const float Hairline = 1f;

    /// <summary>The characters a window name is read into.</summary>
    public const int NameCapacity = 64;

    /// <summary>A card on the Look's secondary background with its shadow and a separator outline.</summary>
    public static void Card(ImDrawListPtr drawList, Rect card, Look look, float scale)
    {
        var radius = Corners.All(look.RadiusMedium * scale);
        Paint.Shadow(drawList, card, radius, look.CornerStyle, look.ShadowColor, look.SpaceSmall * scale, new Vector2(0f, look.SpaceExtraSmall * scale));
        Paint.Fill(drawList, card, radius, look.CornerStyle, look.SecondaryBackground with { A = 1f });
        Paint.Stroke(drawList, card, radius, look.CornerStyle, look.Separator, Hairline);
    }

    /// <summary>
    /// The name ImGui shows for the window <paramref name="id"/>, decoded into <paramref name="destination"/>: the
    /// part before "##", or the part after it for a name that starts with it; "window" when ImGui has no such window.
    /// </summary>
    public static unsafe ReadOnlySpan<char> WindowName(uint id, Span<char> destination)
    {
        var window = ImGuiP.FindWindowByID(id);
        if (window.IsNull || window.Name == null)
        {
            return "window";
        }

        var bytes = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(window.Name);
        var hidden = bytes.IndexOf("##"u8);
        if (hidden == 0)
        {
            bytes = bytes[2..];
            var more = bytes.IndexOf("##"u8);
            bytes = more >= 0 ? bytes[..more] : bytes;
        }
        else if (hidden > 0)
        {
            bytes = bytes[..hidden];
        }

        Utf8.ToUtf16(bytes, destination, out _, out var written);
        return destination[..written];
    }
}

/// <summary>A column of rows down a card: each <see cref="Take"/> hands out the next row, each <see cref="Separate"/> a gap with a hairline across it.</summary>
internal ref struct InspectorColumn
{
    private readonly float left;
    private readonly float width;
    private float top;

    /// <summary>A column of <paramref name="width"/> pixels whose first row starts at <paramref name="origin"/>.</summary>
    public InspectorColumn(Vector2 origin, float width)
    {
        left = origin.X;
        top = origin.Y;
        this.width = width;
    }

    /// <summary>The next row, <paramref name="height"/> pixels tall.</summary>
    public Rect Take(float height)
    {
        var row = Rect.FromSize(new Vector2(left, top), new Vector2(width, height));
        top += height;
        return row;
    }

    /// <summary>Skips <paramref name="gap"/> pixels with a hairline in <paramref name="color"/> across their middle.</summary>
    public void Separate(ImDrawListPtr drawList, float gap, Color color)
    {
        var y = MathF.Round(top + gap * 0.5f) + 0.5f;
        Paint.Hairline(drawList, new Vector2(left, y), new Vector2(left + width, y), color, InspectorChrome.Hairline);
        top += gap;
    }
}
