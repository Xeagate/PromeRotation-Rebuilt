using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

/// <summary>
/// The inspector's panel in the top-left corner of the main viewport: its title with a close button, how to pin and
/// close it, and every window the frame recorded with its record count, each followed by the surfaces in it with
/// their node counts.
/// </summary>
internal static class InspectorPanel
{
    private const float WidthFraction = 0.75f;
    private const float CloseReach = 0.2f;
    private const float CloseThickness = 1.5f;
    private const int HintLines = 2;

    /// <summary>
    /// Draws the panel naming <paramref name="hotkey"/>, with its close button's rect in <paramref name="close"/>. Only
    /// the close button takes the pointer: elements under the rest of the panel can still be hovered and pinned.
    /// </summary>
    public static void Draw(ImDrawListPtr drawList, InspectorBuffer buffer, Look look, float scale, Rect screen, ImGuiKey hotkey, out Rect close)
    {
        var padding = look.SpaceMedium * scale;
        var gap = look.SpaceSmall * scale;
        var headerHeight = TextPaint.LineHeight(TextRole.Headline, look, scale);
        var hintHeight = TextPaint.LineHeight(TextRole.Caption, look, scale);
        var lineHeight = TextPaint.LineHeight(TextRole.Footnote, look, scale);
        var rows = buffer.WindowCount + buffer.SurfaceCount;
        var width = look.TooltipMaxWidth * WidthFraction * scale;
        var size = new Vector2(width, padding * 2f + headerHeight + hintHeight * HintLines + gap + Math.Max(rows, 1) * lineHeight);
        var panel = Rect.FromSize(screen.Min + new Vector2(gap, gap), size);
        InspectorChrome.Card(drawList, panel, look, scale);
        var column = new InspectorColumn(panel.Min + new Vector2(padding, padding), width - padding * 2f);
        var header = column.Take(headerHeight);
        TextPaint.DrawInBox(drawList, header, "Inspector", new TextStyle(TextRole.Headline, FontWeight.Semibold), look.Label, look, scale);
        close = Rect.FromCenter(new Vector2(header.Max.X - headerHeight * 0.5f, header.Center.Y), new Vector2(headerHeight, headerHeight));
        Cross(drawList, close, look, scale);
        TextPaint.DrawInBox(drawList, column.Take(hintHeight), "Click pins, Escape unpins", TextRole.Caption, look.SecondaryLabel, look, scale);
        Span<char> chars = stackalloc char[InspectorLine.Capacity];
        var line = new InspectorLine(chars);
        if (hotkey == ImGuiKey.None)
        {
            line.Append("The cross closes");
        }
        else
        {
            line.Append("Ctrl+Shift+");
            line.Key(hotkey);
            line.Append(" or the cross closes");
        }

        TextPaint.DrawInBox(drawList, column.Take(hintHeight), line.Text, TextRole.Caption, look.SecondaryLabel, look, scale);
        column.Separate(drawList, gap, look.Separator);
        if (rows == 0)
        {
            TextPaint.DrawInBox(drawList, column.Take(lineHeight), "nothing recorded", TextRole.Footnote, look.TertiaryLabel, look, scale);
            return;
        }

        Windows(drawList, ref column, lineHeight, buffer, look, scale);
    }

    private static void Windows(ImDrawListPtr drawList, ref InspectorColumn column, float lineHeight, InspectorBuffer buffer, Look look, float scale)
    {
        Span<char> name = stackalloc char[InspectorChrome.NameCapacity];
        Span<char> chars = stackalloc char[InspectorLine.Capacity];
        var windows = buffer.Windows;
        var surfaces = buffer.Surfaces;
        var indent = look.SpaceMedium * scale;
        for (var windowIndex = 0; windowIndex < windows.Length; windowIndex++)
        {
            ref readonly var window = ref windows[windowIndex];
            Count(drawList, column.Take(lineHeight), InspectorChrome.WindowName(window.Id, name), window.Records, look.Label, look, scale);
            for (var surfaceIndex = 0; surfaceIndex < surfaces.Length; surfaceIndex++)
            {
                ref readonly var surface = ref surfaces[surfaceIndex];
                if (surface.Window != window.Id)
                {
                    continue;
                }

                var line = new InspectorLine(chars);
                line.Append("surface ");
                line.Size(surface.Rect.Width / scale, surface.Rect.Height / scale);
                var row = column.Take(lineHeight);
                Count(drawList, new Rect(new Vector2(row.Min.X + indent, row.Min.Y), row.Max), line.Text, surface.Records, look.SecondaryLabel, look, scale);
            }
        }
    }

    private static void Count(ImDrawListPtr drawList, Rect row, ReadOnlySpan<char> label, int count, Color ink, Look look, float scale)
    {
        Span<char> chars = stackalloc char[InspectorLine.Capacity];
        var line = new InspectorLine(chars);
        line.Number(count);
        var countWidth = TextPaint.Measure(line.Text, TextRole.Mono, look, scale).X;
        var labelRight = MathF.Max(row.Min.X, row.Max.X - countWidth - look.SpaceSmall * scale);
        TextPaint.DrawInBox(drawList, new Rect(row.Min, new Vector2(labelRight, row.Max.Y)), label, TextRole.Footnote, ink, look, scale);
        TextPaint.DrawInBox(drawList, row, line.Text, TextRole.Mono, look.SecondaryLabel, look, scale, TextAlign.End);
    }

    private static void Cross(ImDrawListPtr drawList, Rect box, Look look, float scale)
    {
        var reach = box.Height * CloseReach;
        var center = box.Center;
        var thickness = MathF.Max(InspectorChrome.Hairline, MathF.Round(CloseThickness * scale));
        Paint.Hairline(drawList, center - new Vector2(reach, reach), center + new Vector2(reach, reach), look.SecondaryLabel, thickness);
        Paint.Hairline(drawList, center + new Vector2(-reach, reach), center + new Vector2(reach, -reach), look.SecondaryLabel, thickness);
    }
}
