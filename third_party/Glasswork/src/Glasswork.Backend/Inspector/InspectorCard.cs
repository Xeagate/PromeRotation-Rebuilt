using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Layout;

namespace Glasswork.Backend;

/// <summary>
/// The pinned element's card, beside it on the foreground draw list: its kind and whether it is an item or a node, its
/// id or key, its window, its rect in logical units (from the window's corner) and in pixels, a node's flow, size,
/// padding and spacing, every colour it painted (up to eight) as a swatch over what sits behind it with its role, its
/// hex and its contrast ratio graded green, amber or red, and the frame's glass draws, captures and GPU time.
/// </summary>
internal static class InspectorCard
{
    /// <summary>The most colours the card lists.</summary>
    public const int MaxSwatches = 8;

    private const int FixedLines = 5;
    private const int LayoutLines = 3;
    private const int Separators = 3;
    private const float SwatchFraction = 0.75f;
    private const float LabelColumnFraction = 0.24f;
    private const float RoleColumnFraction = 0.2f;
    private const float RatioColumnFraction = 0.26f;

    /// <summary>Draws the card for <paramref name="pinned"/>, whose record this frame is <paramref name="live"/> (or none when it was not drawn), and returns where it went.</summary>
    public static Rect Draw(ImDrawListPtr drawList, InspectorBuffer buffer, in InspectorRecord pinned, int live, Look look, float scale, Rect screen)
    {
        var padding = look.SpaceMedium * scale;
        var gap = look.SpaceSmall * scale;
        var headerHeight = TextPaint.LineHeight(TextRole.Headline, look, scale);
        var lineHeight = TextPaint.LineHeight(TextRole.Footnote, look, scale);
        var isNode = pinned.Source == InspectorSource.Node;
        Span<int> swatches = stackalloc int[MaxSwatches];
        var swatchCount = live >= 0 ? InspectorContrast.Swatches(buffer.Paints, live, swatches) : 0;
        var lines = FixedLines + (isNode ? LayoutLines : 0) + Math.Max(swatchCount, 1);
        var size = new Vector2(look.TooltipMaxWidth * scale, padding * 2f + headerHeight + lines * lineHeight + gap * Separators);
        var card = Rect.FromSize(InspectorGeometry.CardPosition(pinned.Rect, size, screen, gap, gap), size);
        InspectorChrome.Card(drawList, card, look, scale);
        var column = new InspectorColumn(card.Min + new Vector2(padding, padding), size.X - padding * 2f);
        Header(drawList, column.Take(headerHeight), in pinned, look, scale);
        Identity(drawList, column.Take(lineHeight), in pinned, look, scale);
        WindowLine(drawList, column.Take(lineHeight), in pinned, look, scale);
        column.Separate(drawList, gap, look.Separator);
        Rects(drawList, ref column, lineHeight, buffer, in pinned, look, scale);
        if (isNode)
        {
            LayoutLinesOf(drawList, ref column, lineHeight, in buffer.Layout(pinned.Layout), look, scale);
        }

        column.Separate(drawList, gap, look.Separator);
        Swatches(drawList, ref column, lineHeight, buffer, swatches[..swatchCount], live >= 0, look, scale);
        column.Separate(drawList, gap, look.Separator);
        Glass(drawList, column.Take(lineHeight), look, scale);
        return card;
    }

    private static void Header(ImDrawListPtr drawList, Rect row, in InspectorRecord pinned, Look look, float scale)
    {
        TextPaint.DrawInBox(drawList, row, pinned.Kind, new TextStyle(TextRole.Headline, FontWeight.Semibold), look.Label, look, scale);
        TextPaint.DrawInBox(drawList, row, pinned.Source == InspectorSource.Node ? "node" : "item", TextRole.Caption, look.SecondaryLabel, look, scale, TextAlign.End);
    }

    private static void Identity(ImDrawListPtr drawList, Rect row, in InspectorRecord pinned, Look look, float scale)
    {
        Span<char> chars = stackalloc char[InspectorLine.Capacity];
        var line = new InspectorLine(chars);
        line.Append(pinned.Source == InspectorSource.Node ? "key " : "id ");
        if (pinned.Id == 0)
        {
            line.Append("none");
        }
        else
        {
            line.Id(pinned.Id);
        }

        TextPaint.DrawInBox(drawList, row, line.Text, TextRole.Mono, look.SecondaryLabel, look, scale);
    }

    private static void WindowLine(ImDrawListPtr drawList, Rect row, in InspectorRecord pinned, Look look, float scale)
    {
        Span<char> name = stackalloc char[InspectorChrome.NameCapacity];
        Span<char> chars = stackalloc char[InspectorLine.Capacity];
        var line = new InspectorLine(chars);
        line.Append("in ");
        line.Append(InspectorChrome.WindowName(pinned.Window, name));
        TextPaint.DrawInBox(drawList, row, line.Text, TextRole.Footnote, look.SecondaryLabel, look, scale);
    }

    private static void Rects(ImDrawListPtr drawList, ref InspectorColumn column, float lineHeight, InspectorBuffer buffer, in InspectorRecord pinned, Look look, float scale)
    {
        var rect = pinned.Rect;
        var window = buffer.FindWindow(pinned.Window);
        var origin = window >= 0 ? buffer.Windows[window].Position : Vector2.Zero;
        Span<char> chars = stackalloc char[InspectorLine.Capacity];
        var line = new InspectorLine(chars);
        line.Position((rect.Min.X - origin.X) / scale, (rect.Min.Y - origin.Y) / scale);
        line.Append("  ");
        line.Size(rect.Width / scale, rect.Height / scale);
        Field(drawList, column.Take(lineHeight), "logical", line.Text, look, scale);
        line = new InspectorLine(chars);
        line.Position(rect.Min.X, rect.Min.Y);
        line.Append("  ");
        line.Size(rect.Width, rect.Height);
        Field(drawList, column.Take(lineHeight), "pixels", line.Text, look, scale);
    }

    private static void LayoutLinesOf(ImDrawListPtr drawList, ref InspectorColumn column, float lineHeight, in LayoutStyle layout, Look look, float scale)
    {
        Span<char> chars = stackalloc char[InspectorLine.Capacity];
        var line = new InspectorLine(chars);
        line.Flow(in layout);
        Field(drawList, column.Take(lineHeight), "flow", line.Text, look, scale);
        line = new InspectorLine(chars);
        line.Dimension(layout.Width);
        line.Append(" x ");
        line.Dimension(layout.Height);
        Field(drawList, column.Take(lineHeight), "size", line.Text, look, scale);
        line = new InspectorLine(chars);
        line.Insets(layout.Padding);
        line.Append(", spacing ");
        line.Number(layout.Spacing);
        Field(drawList, column.Take(lineHeight), "padding", line.Text, look, scale);
    }

    private static void Swatches(ImDrawListPtr drawList, ref InspectorColumn column, float lineHeight, InspectorBuffer buffer, scoped ReadOnlySpan<int> swatches, bool live, Look look, float scale)
    {
        if (swatches.IsEmpty)
        {
            TextPaint.DrawInBox(drawList, column.Take(lineHeight), live ? "no colours recorded" : "not drawn this frame", TextRole.Footnote, look.TertiaryLabel, look, scale);
            return;
        }

        for (var index = 0; index < swatches.Length; index++)
        {
            Swatch(drawList, column.Take(lineHeight), buffer, swatches[index], look, scale);
        }
    }

    private static void Swatch(ImDrawListPtr drawList, Rect row, InspectorBuffer buffer, int paintIndex, Look look, float scale)
    {
        ref readonly var paint = ref buffer.Paints[paintIndex];
        var window = buffer.FindWindow(paint.Window);
        var windowBackground = window >= 0 ? Color.FromAbgr(buffer.Windows[window].Background) : look.Background;
        var behind = InspectorContrast.Behind(buffer.Paints, paintIndex, windowBackground);
        var color = Color.FromAbgr(paint.Color);
        var side = row.Height * SwatchFraction;
        var roleLeft = row.Min.X + side + look.SpaceSmall * scale;
        var hexLeft = roleLeft + row.Width * RoleColumnFraction;
        var ratioLeft = row.Max.X - row.Width * RatioColumnFraction;
        Square(drawList, Rect.FromCenter(new Vector2(row.Min.X + side * 0.5f, row.Center.Y), new Vector2(side, side)), behind, color, look);
        Span<char> chars = stackalloc char[InspectorLine.Capacity];
        var line = new InspectorLine(chars);
        line.Role(paint.Role);
        TextPaint.DrawInBox(drawList, new Rect(new Vector2(roleLeft, row.Min.Y), new Vector2(hexLeft, row.Max.Y)), line.Text, TextRole.Caption, look.Label, look, scale);
        line = new InspectorLine(chars);
        line.Hex(paint.Color);
        TextPaint.DrawInBox(drawList, new Rect(new Vector2(hexLeft, row.Min.Y), new Vector2(ratioLeft, row.Max.Y)), line.Text, TextRole.Mono, look.SecondaryLabel, look, scale);
        if (paint.Role == InspectorRole.Shadow)
        {
            return;
        }

        var ratio = InspectorContrast.Ratio(color, behind);
        var grade = InspectorContrast.Grade(ratio, paint.Role == InspectorRole.Ink);
        var behindSquare = Rect.FromCenter(new Vector2(ratioLeft + side * 0.5f, row.Center.Y), new Vector2(side, side));
        Square(drawList, behindSquare, behind, behind, look);
        line = new InspectorLine(chars);
        line.Ratio(ratio);
        TextPaint.DrawInBox(drawList, new Rect(new Vector2(behindSquare.Max.X, row.Min.Y), row.Max), line.Text, TextRole.Mono, GradeColor(grade, look), look, scale, TextAlign.End);
    }

    private static void Square(ImDrawListPtr drawList, Rect square, Color behind, Color color, Look look)
    {
        var radius = Corners.All(square.Height * 0.25f);
        Paint.Fill(drawList, square, radius, look.CornerStyle, behind);
        Paint.Fill(drawList, square, radius, look.CornerStyle, color);
        Paint.Stroke(drawList, square, radius, look.CornerStyle, look.Separator, InspectorChrome.Hairline);
    }

    /// <summary>The colour the card writes a ratio in: the Look's success, warning or destructive colour.</summary>
    public static Color GradeColor(ContrastGrade grade, Look look) => grade switch
    {
        ContrastGrade.Pass => look.Success,
        ContrastGrade.Caution => look.Warning,
        _ => look.Destructive,
    };

    private static void Glass(ImDrawListPtr drawList, Rect row, Look look, float scale)
    {
        Span<char> chars = stackalloc char[InspectorLine.Capacity];
        var line = new InspectorLine(chars);
        var glass = Frame.Glass;
        if (glass is null)
        {
            line.Append("no glass layer");
        }
        else
        {
            line.Append("glass ");
            line.Number(glass.GpuDraws);
            line.Append(glass.GpuDraws == 1 ? " draw, " : " draws, ");
            line.Number(glass.LastFrameCaptures);
            line.Append(glass.LastFrameCaptures == 1 ? " capture, " : " captures, ");
            line.Milliseconds(glass.GpuMilliseconds);
        }

        TextPaint.DrawInBox(drawList, row, line.Text, TextRole.Caption, look.TertiaryLabel, look, scale);
    }

    private static void Field(ImDrawListPtr drawList, Rect row, ReadOnlySpan<char> label, ReadOnlySpan<char> value, Look look, float scale)
    {
        var labelRight = row.Min.X + row.Width * LabelColumnFraction;
        TextPaint.DrawInBox(drawList, new Rect(row.Min, new Vector2(labelRight, row.Max.Y)), label, TextRole.Footnote, look.SecondaryLabel, look, scale);
        TextPaint.DrawInBox(drawList, new Rect(new Vector2(labelRight, row.Min.Y), row.Max), value, TextRole.Mono, look.Label, look, scale);
    }
}
