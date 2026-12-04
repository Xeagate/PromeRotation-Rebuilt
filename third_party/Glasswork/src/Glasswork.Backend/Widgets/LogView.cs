using System;
using System.Buffers;
using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

/// <summary>
/// A log: a filter field and one chip per level over a virtualised list of the lines of an <see cref="ILogSource"/>.
/// The view keeps what the user chose between frames (the filter text, the levels shown, the selection, follow mode)
/// and an index of the lines that match, which grows as the source appends and is rebuilt only when the filter, the
/// levels or the source change. Lines wrap to the list's width, each in its level's colour after its timestamp, and the
/// list scrolls through ImGui's clipper so only the lines in view are drawn. Nothing allocates once warm, except a copy.
/// </summary>
public sealed class LogView
{
    private const int MaxLinesPerEntry = 64;
    private const int FilterMaxLength = 256;
    private const int ChipChars = 32;
    private const float MinimumFieldRows = 4f;
    private const float ScrollTolerance = 1f;
    private const float SelectionAlpha = 0.18f;
    private const float ChipBorderThickness = 1f;
    private const float HiddenDotAlpha = 0.35f;

    // FontAwesome Free Solid: the magnifying glass, which Dalamud's icon font carries.
    private const string FilterGlyph = "";

    private static readonly string[] LevelNames = ["Trace", "Debug", "Info", "Warning", "Error"];

    private readonly LogIndex index = new();
    private readonly LogLayout layout = new();
    private string filter = string.Empty;
    private int mask = LogFilter.AllLevels;
    private int appliedMask = LogFilter.AllLevels;
    private LogLevel appliedMinimum;
    private ILogSource? appliedSource;
    private bool filterChanged;
    private LogSelection selection = LogSelection.None;
    private float lastScroll;

    /// <summary>Lines below this level are never shown, and their chips are left out.</summary>
    public LogLevel MinimumLevel { get; set; }

    /// <summary>
    /// The list stays scrolled to the end while new lines arrive. Scrolling up turns it off and scrolling back down to
    /// the end turns it on again; on by default.
    /// </summary>
    public bool Follow { get; set; } = true;

    /// <summary>Draws the lines in the Look's mono role instead of its body role.</summary>
    public bool Monospace { get; set; }

    /// <summary>
    /// Draws the view at the cursor, <paramref name="size"/> in logical units (zero fills the space left, a negative
    /// value leaves that much on the far side), with <paramref name="id"/> as its ImGui id scope. The filter field
    /// narrows the lines by a case-insensitive contains match, and each chip, showing how many matching lines its
    /// level has, shows or hides that level. A click selects a line and a shift-click extends the selection to it;
    /// Ctrl+C copies the selected lines, with their timestamps, while the list has focus.
    /// </summary>
    public void Draw(ImU8String id, ILogSource source, Vector2 size = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        var look = Frame.Look;
        ImGui.PushID(id);
        Refresh(source);
        var origin = ImGui.GetCursorScreenPos();
        var available = ImGui.GetContentRegionAvail();
        var outer = ImGuiP.CalcItemSize(new Vector2(Gw.Px(size.X), Gw.Px(size.Y)), MathF.Max(available.X, 1f), MathF.Max(available.Y, 1f));
        ImGui.BeginGroup();
        DrawToolbar(look, outer.X);
        var listTop = ImGui.GetCursorScreenPos().Y;
        DrawList(look, source, new Vector2(outer.X, MathF.Max(1f, origin.Y + outer.Y - listTop)));
        ImGui.EndGroup();
        ImGui.PopID();
    }

    private static bool IsDisabled() => (ImGui.GetCurrentContext().CurrentItemFlags & ImGuiItemFlags.Disabled) != 0;

    private static Color LevelColor(Look look, LogLevel level) => level switch
    {
        LogLevel.Error => look.Destructive,
        LogLevel.Warning => look.Warning,
        LogLevel.Information => look.Label,
        LogLevel.Debug => look.SecondaryLabel,
        _ => look.TertiaryLabel,
    };

    private static int ChipText(LogLevel level, int count, Span<char> destination)
    {
        var name = LevelNames[(int)level];
        name.AsSpan().CopyTo(destination);
        var written = name.Length;
        destination[written] = ' ';
        written++;
        count.TryFormat(destination[written..], out var digits, default, CultureInfo.InvariantCulture);
        return written + digits;
    }

    private void Refresh(ILogSource source)
    {
        var minimum = LogFilter.Clamp(MinimumLevel);
        var sourceChanged = !ReferenceEquals(source, appliedSource) || source.Count < index.Scanned;
        if (sourceChanged || filterChanged || mask != appliedMask || minimum != appliedMinimum)
        {
            index.Reset();
            if (sourceChanged)
            {
                layout.Forget();
                selection.Clear();
            }

            layout.Invalidate();
            appliedSource = source;
            appliedMask = mask;
            appliedMinimum = minimum;
            filterChanged = false;
        }

        index.Extend(source, filter.AsSpan().Trim(), mask, minimum);
    }

    private void DrawToolbar(Look look, float width)
    {
        var gap = Gw.Px(look.SpaceSmall);
        var minimum = LogFilter.Clamp(MinimumLevel);
        Span<char> text = stackalloc char[ChipChars];
        var chipsWidth = 0f;
        for (var level = minimum; level <= LogLevel.Error; level++)
        {
            var length = ChipText(level, index.LevelMatches(level), text);
            chipsWidth += ChipWidth(look, text[..length]) + gap;
        }

        var fieldWidth = LogToolbar.FieldWidth(width, chipsWidth, Gw.Px(look.RowHeight * MinimumFieldRows));
        ImGui.SetNextItemWidth(fieldWidth);
        filterChanged |= Gw.TextField(ref filter, GwStrings.FilterUtf8, default, FilterMaxLength, false, FilterGlyph);
        var lineEnd = fieldWidth;
        for (var level = minimum; level <= LogLevel.Error; level++)
        {
            var length = ChipText(level, index.LevelMatches(level), text);
            var chipWidth = ChipWidth(look, text[..length]);
            if (LogToolbar.Fits(lineEnd, chipWidth, gap, width))
            {
                ImGui.SameLine(0f, gap);
                lineEnd += gap + chipWidth;
            }
            else
            {
                lineEnd = chipWidth;
            }

            if (DrawChip(look, level, text[..length]))
            {
                mask ^= LogFilter.Bit(level);
            }
        }
    }

    private static TextStyle ChipStyle => new(TextRole.Footnote, FontWeight.Semibold);

    private static float ChipWidth(Look look, ReadOnlySpan<char> text) =>
        Gw.Px(look.SpaceSmall * 2f + look.SpaceSmall + look.SpaceExtraSmall) + TextPaint.Measure(text, ChipStyle, look, Frame.Scale).X;

    private bool DrawChip(Look look, LogLevel level, ReadOnlySpan<char> text)
    {
        var scale = Frame.Scale;
        var on = (mask & LogFilter.Bit(level)) != 0;
        ImGui.PushID((nint)level);
        var item = Gw.Reserve("##gw.chip"u8, new Vector2(ChipWidth(look, text), Gw.Px(look.ControlHeightSmall)));
        ImGui.PopID();
        ref var motion = ref Gw.MotionFor(item.Id, out var created);
        if (created)
        {
            motion.Value.Snap(on ? 1f : 0f);
        }

        Gw.Drive(ref motion.Value, on ? 1f : 0f, look.FastSpring);
        var hover = Gw.HoverAmount(ref motion, item.Hovered && !item.Disabled);
        var shown = motion.Value.Current;
        var drawList = ImGui.GetWindowDrawList();
        var rect = item.Rect;
        var radius = Corners.All(rect.Height * 0.5f);
        Paint.Fill(drawList, rect, radius, look.CornerStyle, Gw.Dimmed(Accessible.SecondaryFill(look).MultiplyAlpha(shown), item.Disabled));
        Paint.Fill(drawList, rect, radius, look.CornerStyle, look.SecondaryFill.MultiplyAlpha(hover));
        Paint.Stroke(drawList, rect, radius, look.CornerStyle, Gw.Dimmed(Accessible.Separator(look).MultiplyAlpha(1f - shown), item.Disabled), Gw.Px(ChipBorderThickness));
        Gw.ContrastBorder(drawList, rect, radius, look.CornerStyle, item.Disabled);
        var padding = Gw.Px(look.SpaceSmall);
        var dot = Gw.Px(look.SpaceSmall);
        var dotCenter = new Vector2(rect.X + padding + dot * 0.5f, rect.Center.Y);
        Paint.Circle(drawList, dotCenter, dot * 0.5f, Gw.Dimmed(LevelColor(look, level).MultiplyAlpha(HiddenDotAlpha + (1f - HiddenDotAlpha) * shown), item.Disabled));
        var textLeft = rect.X + padding + dot + Gw.Px(look.SpaceExtraSmall);
        var box = new Rect(new Vector2(textLeft, rect.Y), new Vector2(MathF.Max(textLeft, rect.Max.X - padding), rect.Max.Y));
        var ink = Color.Lerp(look.TertiaryLabel, look.Label, shown);
        TextPaint.DrawInBox(drawList, box, text, ChipStyle, Gw.Dimmed(ink, item.Disabled), look, scale);
        Gw.FocusRing(drawList, in item, radius, look.CornerStyle);
        return item.Clicked && !item.Disabled;
    }

    private void DrawList(Look look, ILogSource source, Vector2 size)
    {
        var origin = ImGui.GetCursorScreenPos();
        var panel = Rect.FromSize(origin, size);
        var radius = Corners.All(Gw.Px(look.RadiusMedium));
        var drawList = ImGui.GetWindowDrawList();
        var disabled = IsDisabled();
        Paint.Fill(drawList, panel, radius, look.CornerStyle, Gw.Dimmed(Accessible.Surface(look, look.TertiaryBackground), disabled));
        Gw.ContrastBorder(drawList, panel, radius, look.CornerStyle, disabled);
        var padding = Gw.Px(look.SpaceSmall);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, Accessible.Fill(look).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabHovered, look.SecondaryLabel.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabActive, look.Label.ToAbgr());
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(padding, padding));
        var open = ImGui.BeginChild("##gw.log"u8, size, false, ImGuiWindowFlags.None);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor(5);
        if (open)
        {
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(padding, 0f));
            DrawLines(look, source, disabled);
            ImGui.PopStyleVar();
        }

        ImGui.EndChild();
    }

    private void DrawLines(Look look, ILogSource source, bool disabled)
    {
        var scale = Frame.Scale;
        var role = Monospace ? TextRole.Mono : TextRole.Body;
        var lineHeight = TextPaint.LineHeight(role, look, scale);
        var left = ImGui.GetCursorScreenPos().X;
        var width = MathF.Max(1f, ImGui.GetContentRegionAvail().X);
        var stampWidth = StampWidth(look, source);
        var gap = stampWidth > 0f ? Gw.Px(look.SpaceSmall) : 0f;
        var textWidth = MathF.Max(1f, width - stampWidth - gap);
        var signature = HashCode.Combine(Frame.Fonts.Generation, (int)role, BitConverter.SingleToInt32Bits(look.Type.ScaledSize(role) * scale));
        layout.Prepare(textWidth, signature);
        layout.Extend(index.Matches, source, TextPaint.MeasurerFor(role, look, scale), MaxLinesPerEntry);
        var scroll = ImGui.GetScrollY();
        Follow = LogFollow.Update(Follow, lastScroll, scroll, ImGui.GetScrollMaxY(), ScrollTolerance);
        lastScroll = scroll;
        if (index.Count == 0)
        {
            DrawEmpty(look, disabled);
            return;
        }

        var geometry = new LineGeometry(left, width, stampWidth, left + stampWidth + gap, textWidth, lineHeight, role);
        DrawVisibleLines(look, source, in geometry, disabled);
        CopyOnShortcut(source);
        if (Follow)
        {
            ImGui.SetScrollHereY(1f);
        }
    }

    private void DrawVisibleLines(Look look, ILogSource source, in LineGeometry geometry, bool disabled)
    {
        var listTop = ImGui.GetCursorScreenPos().Y;
        var lastDrawn = -1;
        var clipper = new ImGuiListClipper();
        clipper.Begin(layout.TotalLines, geometry.LineHeight);
        while (clipper.Step())
        {
            var ordinal = Math.Max(layout.FindMatch(clipper.DisplayStart), lastDrawn + 1);
            for (; ordinal < index.Count && layout.StartLine(ordinal) < clipper.DisplayEnd; ordinal++)
            {
                DrawLine(look, source, in geometry, listTop, ordinal, disabled);
                lastDrawn = ordinal;
            }
        }
    }

    private void DrawLine(Look look, ILogSource source, in LineGeometry geometry, float listTop, int ordinal, bool disabled)
    {
        var scale = Frame.Scale;
        var sourceIndex = index.Matches[ordinal];
        var top = listTop + layout.StartLine(ordinal) * geometry.LineHeight;
        var height = layout.Lines(ordinal) * geometry.LineHeight;
        ImGui.SetCursorScreenPos(new Vector2(geometry.Left, top));
        ImGui.PushID((nint)sourceIndex);
        var clicked = ImGui.InvisibleButton("##gw.line"u8, new Vector2(geometry.Width, height));
        var id = ImGuiP.GetItemID();
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();
        if (clicked && !disabled)
        {
            selection.Click(sourceIndex, ImGui.GetIO().KeyShift);
        }

        ref var motion = ref Gw.MotionFor(id);
        var hover = Gw.HoverAmount(ref motion, hovered && !disabled);
        var drawList = ImGui.GetWindowDrawList();
        var inset = Gw.Px(look.SpaceExtraSmall);
        var row = new Rect(new Vector2(geometry.Left - inset, top), new Vector2(geometry.Left + geometry.Width + inset, top + height));
        var radius = Corners.All(Gw.Px(look.RadiusSmall));
        Paint.Fill(drawList, row, radius, look.CornerStyle, look.SecondaryFill.MultiplyAlpha(hover));
        if (selection.Contains(sourceIndex))
        {
            Paint.Fill(drawList, row, radius, look.CornerStyle, Gw.Dimmed(look.Accent.MultiplyAlpha(SelectionAlpha), disabled));
        }

        var stamp = source.Timestamp(sourceIndex);
        if (geometry.StampWidth > 0f && !stamp.IsEmpty)
        {
            var stampBox = new Rect(new Vector2(geometry.Left, top), new Vector2(geometry.Left + geometry.StampWidth, top + geometry.LineHeight));
            TextPaint.DrawInBox(drawList, stampBox, stamp, TextRole.Mono, Gw.Dimmed(look.TertiaryLabel, disabled), look, scale);
        }

        var textBox = new Rect(new Vector2(geometry.TextLeft, top), new Vector2(geometry.TextLeft + geometry.TextWidth, top + height));
        var ink = Gw.Dimmed(LevelColor(look, LogFilter.Clamp(source.Level(sourceIndex))), disabled);
        TextPaint.DrawWrapped(drawList, textBox, source.Text(sourceIndex), geometry.Role, ink, look, scale, MaxLinesPerEntry);
    }

    private static float StampWidth(Look look, ILogSource source)
    {
        var count = source.Count;
        if (count == 0)
        {
            return 0f;
        }

        var first = source.Timestamp(0);
        var last = source.Timestamp(count - 1);
        var width = first.IsEmpty ? 0f : TextPaint.Measure(first, TextRole.Mono, look, Frame.Scale).X;
        return last.IsEmpty ? width : MathF.Max(width, TextPaint.Measure(last, TextRole.Mono, look, Frame.Scale).X);
    }

    private static void DrawEmpty(Look look, bool disabled)
    {
        var available = ImGui.GetContentRegionAvail();
        var origin = ImGui.GetCursorScreenPos();
        var box = Rect.FromSize(origin, new Vector2(MathF.Max(1f, available.X), MathF.Max(1f, available.Y)));
        TextPaint.DrawInBox(ImGui.GetWindowDrawList(), box, GwStrings.NoMatchingLines, TextRole.Footnote, Gw.Dimmed(look.TertiaryLabel, disabled), look, Frame.Scale, TextAlign.Center);
    }

    private void CopyOnShortcut(ILogSource source)
    {
        var inputOutput = ImGui.GetIO();
        if (selection.IsEmpty || !inputOutput.KeyCtrl || !ImGui.IsKeyPressed(ImGuiKey.C, false) || !ImGui.IsWindowFocused())
        {
            return;
        }

        var matches = index.Matches;
        var first = index.OrdinalAtOrAfter(selection.First);
        var length = LogClipboard.Length(source, matches, selection, first);
        if (length == 0)
        {
            return;
        }

        var buffer = ArrayPool<char>.Shared.Rent(length);
        var written = LogClipboard.Write(source, matches, selection, first, buffer);
        ImGui.SetClipboardText(buffer.AsSpan(0, written));
        ArrayPool<char>.Shared.Return(buffer);
    }

    private readonly record struct LineGeometry(float Left, float Width, float StampWidth, float TextLeft, float TextWidth, float LineHeight, TextRole Role);
}
