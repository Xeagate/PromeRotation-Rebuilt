using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

public static partial class Gw
{
    private static readonly EorzeaClockText ClockText = new();
    private static readonly EorzeaClockText TwelveHourClockText = new();

    /// <summary>
    /// Where <see cref="EorzeaClock"/> reads the time, in Unix milliseconds: the machine's clock unless a test or the
    /// Preview sets a clock of its own for repeatable frames.
    /// </summary>
    internal static Func<long> EorzeaClockSource { get; set; } = MachineClock;

    /// <summary>
    /// An image through the window's draw list as one item at the cursor, like <c>ImGui.Image</c>: <paramref name="size"/>
    /// in logical units, the texture multiplied by <paramref name="tint"/> (white when null, dimmed inside
    /// <c>ImGui.BeginDisabled</c>), its corners rounded by <paramref name="radius"/> logical units on the Look's corner
    /// curve, sampling from <paramref name="uv0"/> to <paramref name="uv1"/> (a default <paramref name="uv1"/> reads as
    /// (1, 1)). A <paramref name="texture"/> of 0 draws a rounded placeholder in the Look's secondary fill instead, so a
    /// game icon that is still loading keeps its place. Allocates nothing.
    /// </summary>
    public static void Image(nint texture, Vector2 size, Color? tint = null, float radius = 0f, Vector2 uv0 = default, Vector2 uv1 = default)
    {
        var look = Frame.Look;
        var pixels = new Vector2(Px(MathF.Max(size.X, 0f)), Px(MathF.Max(size.Y, 0f)));
        var origin = ImGui.GetCursorScreenPos();
        var disabled = IsDisabled();
        var visible = ImGui.IsRectVisible(pixels);
        ImGui.Dummy(pixels);
        if (visible)
        {
            var rect = Rect.FromSize(origin, pixels);
            var corners = Corners.All(Px(MathF.Max(radius, 0f)));
            var drawList = ImGui.GetWindowDrawList();
            if (texture == 0)
            {
                Paint.Fill(drawList, rect, corners, look.CornerStyle, Dimmed(Accessible.SecondaryFill(look), disabled));
            }
            else
            {
                PaintImage(drawList, rect, texture, Dimmed(tint ?? Color.White, disabled), corners, look.CornerStyle, uv0, uv1 == default ? Vector2.One : uv1);
            }
        }

        Inspected(nameof(Image));
    }

    /// <summary>
    /// The Eorzean time as one line of text at the cursor, "ET 14:05" (or "ET 2:05 PM" with
    /// <paramref name="twelveHour"/>), in <paramref name="role"/> and the Look's label, from the machine's clock. The
    /// text is formatted into a buffer of its own only when the Eorzean minute changes, about every three Earth
    /// seconds, so drawing it every frame allocates nothing.
    /// </summary>
    public static void EorzeaClock(bool twelveHour = false, TextRole role = TextRole.Body)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var text = (twelveHour ? TwelveHourClockText : ClockText).At(EorzeaClockSource(), twelveHour);
        var size = TextPaint.Measure(text, role, look, scale);
        var origin = ImGui.GetCursorScreenPos();
        var disabled = IsDisabled();
        var visible = ImGui.IsRectVisible(size);
        ImGui.Dummy(size);
        if (visible)
        {
            TextPaint.Draw(ImGui.GetWindowDrawList(), origin, text, role, Dimmed(look.Label, disabled), look, scale);
        }

        Inspected(nameof(EorzeaClock));
    }

    /// <summary>
    /// A tooltip laid out like the game's for the last item: once the pointer has rested on it for the Look's tooltip
    /// delay, the tooltip card (the same card, delay and placement as <see cref="Tooltip"/>) with the icon at the
    /// leading top, the title in the Headline role in its colour with the badge at the trailing edge, the subtitle in
    /// the Footnote role and the secondary label, a hairline, the stats grid with labels in the secondary label and
    /// values in the label (highlighted values in the accent), the description wrapped at the Look's tooltip width and
    /// the footer in the Caption role and the tertiary label. Allocates nothing.
    /// </summary>
    public static void GameTooltip(in GameTooltipContent content)
    {
        var hovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled);
        ShowGameTooltip(hovered, TooltipLastItemKey(), in content);
    }

    /// <summary>
    /// The same game tooltip for an area the caller hit-tests itself: it shows after the Look's tooltip delay while
    /// <paramref name="hovered"/> stays true, timed like <see cref="TooltipFor"/> by the id stack and the call's order
    /// among the tooltip calls in that scope this frame.
    /// </summary>
    public static void GameTooltipFor(bool hovered, in GameTooltipContent content)
    {
        var key = TooltipForKey();
        ShowGameTooltip(hovered, key, in content);
    }

    internal static void PaintImage(ImDrawListPtr drawList, Rect rect, nint texture, Color tint, Corners radius, CornerStyle style, Vector2 uv0, Vector2 uv1)
    {
        if (drawList.IsNull || rect.IsEmpty || !tint.IsVisible)
        {
            return;
        }

        var id = new ImTextureID(texture);
        if (radius.IsZero)
        {
            drawList.AddImage(id, rect.Min, rect.Max, uv0, uv1, tint.ToAbgr());
            return;
        }

        // Dalamud's fork points every untextured primitive at the font page holding the white pixel, whatever texture was
        // pushed, so the shape gets commands of its own and they are pointed at the image after it is filled.
        Span<Vector2> points = stackalloc Vector2[Paint.MaxOutlinePoints];
        var count = Paint.Outline(points, rect, radius, style);
        drawList.AddDrawCmd();
        var firstCommand = drawList.CmdBuffer.Size - 1;
        var firstVertex = drawList.VtxBuffer.Size;
        drawList.AddConvexPolyFilled(ref MemoryMarshal.GetReference(points), count, tint.ToAbgr());
        ImGuiP.ShadeVertsLinearUV(drawList, firstVertex, drawList.VtxBuffer.Size, rect.Min, rect.Max, uv0, uv1, true);
        for (var command = firstCommand; command < drawList.CmdBuffer.Size; command++)
        {
            drawList.CmdBuffer.Ref(command).TextureId = id;
        }

        drawList.AddDrawCmd();
    }

    private static long MachineClock() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private static void ShowGameTooltip(bool hovered, uint key, in GameTooltipContent content)
    {
        if (!TooltipDue(hovered, key))
        {
            return;
        }

        var look = Frame.Look;
        var scale = Frame.Scale;
        var measure = new TooltipTextMeasure(look, scale);
        var layout = GameTooltipLayout.Compute(in content, look, ref measure);
        if (layout.Size.X <= 0f || layout.Size.Y <= 0f)
        {
            return;
        }

        var padding = Px(look.SpaceMedium);
        var lastItem = BeginTooltipCard(new Vector2(padding, padding));
        var drawList = ImGui.GetWindowDrawList();
        var origin = ImGui.GetCursorScreenPos();
        ImGui.Dummy(layout.Size * scale);
        DrawGameTooltip(drawList, origin, in layout, in content, look, scale);
        EndTooltipCard(in lastItem);
    }

    private static void DrawGameTooltip(ImDrawListPtr drawList, Vector2 origin, in GameTooltipLayout layout, in GameTooltipContent content, Look look, float scale)
    {
        if (!layout.Icon.IsEmpty)
        {
            PaintImage(drawList, Placed(layout.Icon, origin, scale), content.Icon, Color.White, Corners.All(Px(look.RadiusSmall)), look.CornerStyle, Vector2.Zero, Vector2.One);
        }

        if (!layout.Title.IsEmpty)
        {
            TextPaint.DrawWrapped(drawList, Placed(layout.Title, origin, scale), content.Title, GameTooltipLayout.TitleStyle, content.TitleColor ?? look.Label, look, scale, GameTooltipLayout.HeaderMaxLines);
        }

        if (!layout.Badge.IsEmpty)
        {
            var badge = Placed(layout.Badge, origin, scale);
            var radius = PillCorners(badge);
            Paint.Fill(drawList, badge, radius, look.CornerStyle, Accessible.Fill(look));
            ContrastBorder(drawList, badge, radius, look.CornerStyle, false);
            TextPaint.DrawInBox(drawList, badge, content.Badge, GameTooltipLayout.BadgeStyle, look.Label, look, scale, TextAlign.Center, TextTruncation.None);
        }

        if (!layout.Subtitle.IsEmpty)
        {
            TextPaint.DrawWrapped(drawList, Placed(layout.Subtitle, origin, scale), content.Subtitle, GameTooltipLayout.SubtitleStyle, look.SecondaryLabel, look, scale, GameTooltipLayout.HeaderMaxLines);
        }

        if (!float.IsNaN(layout.Hairline))
        {
            var thickness = Hairline();
            var y = ControlsLayout.CrispLine(origin.Y + layout.Hairline * scale, thickness);
            Paint.Hairline(drawList, new Vector2(origin.X, y), new Vector2(origin.X + layout.Size.X * scale, y), Accessible.Separator(look), thickness);
        }

        DrawGameTooltipStats(drawList, origin, in layout, content.Stats.Span, look, scale);
        if (!layout.Description.IsEmpty)
        {
            TextPaint.DrawWrapped(drawList, Placed(layout.Description, origin, scale), content.Description, GameTooltipLayout.DescriptionStyle, look.Label, look, scale);
        }

        if (!layout.Footer.IsEmpty)
        {
            TextPaint.DrawWrapped(drawList, Placed(layout.Footer, origin, scale), content.Footer, GameTooltipLayout.FooterStyle, look.TertiaryLabel, look, scale);
        }
    }

    private static void DrawGameTooltipStats(ImDrawListPtr drawList, Vector2 origin, in GameTooltipLayout layout, ReadOnlySpan<GameTooltipStat> stats, Look look, float scale)
    {
        if (layout.Stats.IsEmpty)
        {
            return;
        }

        var grid = Placed(layout.Stats, origin, scale);
        var lineHeight = TextPaint.LineHeight(GameTooltipLayout.StatStyle, look, scale);
        var step = layout.StatRowHeight * scale;
        var gap = Px(look.SpaceLarge);
        for (var index = 0; index < stats.Length; index++)
        {
            ref readonly var stat = ref stats[index];
            var top = grid.Y + index * step;
            var row = new Rect(new Vector2(grid.X, top), new Vector2(grid.Max.X, top + lineHeight));
            var valueWidth = MathF.Min(TextPaint.Measure(stat.Value, GameTooltipLayout.StatStyle, look, scale).X, row.Width);
            var label = new Rect(row.Min, new Vector2(MathF.Max(row.X, row.Max.X - valueWidth - gap), row.Max.Y));
            TextPaint.DrawInBox(drawList, label, stat.Label, GameTooltipLayout.StatStyle, look.SecondaryLabel, look, scale);
            TextPaint.DrawInBox(drawList, row, stat.Value, GameTooltipLayout.StatStyle, stat.Highlight ? look.Accent : look.Label, look, scale, TextAlign.End);
        }
    }

    private static Rect Placed(Rect logical, Vector2 origin, float scale) => Rect.FromSize(origin + logical.Min * scale, logical.Size * scale);
}
