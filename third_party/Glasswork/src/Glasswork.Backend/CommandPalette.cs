using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using Dalamud.Bindings.ImGui;
using Glasswork.Surfaces;
using Glasswork.Text;

namespace Glasswork.Backend;

/// <summary>
/// A command palette: a card at the top of the main viewport's work area, on the Look's panel material over a light
/// scrim, with a search field that has the keyboard as soon as it opens and the commands ranked under it by
/// <see cref="FuzzyMatch"/>, their matched characters in the accent and their shortcuts drawn as keycaps at the row's
/// end. While the search is empty it lists the recently chosen commands, then every command under its group's heading.
/// The arrows move the selection, Enter or a click chooses, Escape or a click on the scrim closes, and
/// Ctrl+<see cref="Hotkey"/> opens and closes it. Ranking runs only when the search or the commands change, into
/// buffers kept between frames, so an open palette allocates nothing per frame once warm (typing builds the search
/// string, as any ImGui text field does). One per plugin: <c>GlassworkHost.Palette</c> draws its own in
/// <c>EndFrame</c>; a host of its own calls <see cref="Draw"/> once per frame after its windows.
/// </summary>
public sealed class CommandPalette
{
    /// <summary>How many recently chosen commands an empty search lists first.</summary>
    public const int MaxRecent = 5;

    private const int VisibleRows = 8;
    private const int MaxQueryCharacters = 128;

    // The card is twelve rows wide and its top sits a sixth of the way down the work area, so it opens in the top third.
    private const float CardWidthInRows = 12f;
    private const float TopFraction = 1f / 6f;

    // The scrim is the Look's shadow colour at half its alpha: enough to set the card apart, light enough to read through.
    private const float ScrimAlpha = 0.5f;

    // Font Awesome's magnifying glass.
    private const string SearchGlyph = "";

    private const ImGuiWindowFlags WindowFlags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove |
                                                 ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoCollapse |
                                                 ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBackground;

    private readonly string?[] recent = new string?[MaxRecent];
    private readonly byte[] windowName;
    private PaletteCommand[] commands = [];
    private Entry[] entries = [];
    private long[] rankKeys = [];
    private int[] matched = [];
    private int[] matchedCounts = [];
    private int commandCount;
    private int entryCount;
    private int recentCount;
    private bool hasIcons;
    private bool ranked;
    private string query = string.Empty;
    private string? placeholder;
    private string? noMatches;
    private string? recentHeading;
    private bool open;
    private bool opening;
    private bool focusField;
    private int selected = -1;
    private int drawnFrame = -1;
    private int session;
    private float scrollTarget;
    private SpringValue scroll;
    private SpringValue selection;
    private SpringValue appear;

    /// <summary>A closed palette with no commands, Ctrl+P as its hotkey and its texts from <see cref="GwStrings"/>.</summary>
    public CommandPalette()
    {
        windowName = Encoding.UTF8.GetBytes("##glasswork.palette." + RuntimeHelpers.GetHashCode(this).ToString("X8", CultureInfo.InvariantCulture));
    }

    /// <summary>The key that opens and closes the palette together with Ctrl, checked in <see cref="Draw"/> while it has commands; P by default, <see cref="ImGuiKey.None"/> for no hotkey (call <see cref="Open"/> from a shortcut of your own).</summary>
    public ImGuiKey Hotkey { get; set; } = ImGuiKey.P;

    /// <summary>The search field's placeholder: <see cref="GwStrings.SearchCommands"/> until this palette sets its own; null goes back to the table.</summary>
    [AllowNull]
    public string Placeholder
    {
        get => placeholder ?? GwStrings.SearchCommands;
        set => placeholder = value;
    }

    /// <summary>The line shown when no command matches: <see cref="GwStrings.NoMatchingCommands"/> until this palette sets its own; null goes back to the table.</summary>
    [AllowNull]
    public string NoMatches
    {
        get => noMatches ?? GwStrings.NoMatchingCommands;
        set => noMatches = value;
    }

    /// <summary>The heading over the recently chosen commands: <see cref="GwStrings.Recent"/> until this palette sets its own; null goes back to the table.</summary>
    [AllowNull]
    public string RecentHeading
    {
        get => recentHeading ?? GwStrings.Recent;
        set => recentHeading = value;
    }

    /// <summary>True while the palette is shown.</summary>
    public bool IsOpen => open;

    /// <summary>Raised with the command's id on the frame a command is chosen, for a host that draws the palette in its own frame end, as <c>GlassworkHost</c> does.</summary>
    public event Action<string>? Chosen;

    /// <summary>Opens the palette on the next <see cref="Draw"/> with an empty search.</summary>
    public void Open() => opening = true;

    /// <summary>Copies the commands the palette offers; call it again whenever they change. Recently chosen commands are remembered by id, so they survive a new copy.</summary>
    public void SetCommands(ReadOnlySpan<PaletteCommand> commands)
    {
        var count = commands.Length;
        if (this.commands.Length < count)
        {
            this.commands = new PaletteCommand[count];
            entries = new Entry[count * 2 + MaxRecent + 1];
            rankKeys = new long[count];
            matched = new int[count * FuzzyMatch.MaxQueryLength];
            matchedCounts = new int[count];
        }

        commands.CopyTo(this.commands);
        Array.Clear(this.commands, count, this.commands.Length - count);
        commandCount = count;
        hasIcons = false;
        for (var index = 0; index < count; index++)
        {
            hasIcons |= !string.IsNullOrEmpty(commands[index].Icon);
        }

        Rank();
    }

    /// <summary>
    /// Draws the palette when it is open, as a window over the main viewport; call it once per frame after the windows
    /// (a second call in the same frame does nothing). Returns true on the frame a command is chosen, with its id in
    /// <paramref name="chosenId"/>; the palette closes then.
    /// </summary>
    public bool Draw(out string? chosenId)
    {
        chosenId = null;
        if (!Frame.IsOpen || drawnFrame == Frame.FrameIndex)
        {
            return false;
        }

        drawnFrame = Frame.FrameIndex;
        if (commandCount > 0 && HotkeyPressed())
        {
            if (open)
            {
                open = false;
                return false;
            }

            opening = true;
        }

        if (opening)
        {
            Start();
        }

        if (!open)
        {
            return false;
        }

        var look = Frame.Look;
        Gw.Drive(ref appear, 1f, look.FastSpring);
        var viewport = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(viewport.Pos);
        ImGui.SetNextWindowSize(viewport.Size);
        if (focusField)
        {
            ImGui.SetNextWindowFocus();
        }

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        var shown = ImGui.Begin(windowName, WindowFlags);
        ImGui.PopStyleVar(2);
        var chosen = -1;
        if (shown)
        {
            chosen = DrawCard(look, Rect.FromSize(viewport.Pos, viewport.Size), Rect.FromSize(viewport.WorkPos, viewport.WorkSize));
        }

        ImGui.End();
        if (chosen < 0)
        {
            return false;
        }

        chosenId = commands[chosen].Id;
        Remember(chosenId);
        open = false;
        Chosen?.Invoke(chosenId);
        return true;
    }

    private static float Px(float logical) => logical * Frame.Scale;

    private bool HotkeyPressed() => Hotkey != ImGuiKey.None && ImGui.IsKeyPressed(Hotkey, false) && ImGui.GetIO().KeyCtrl;

    private void Start()
    {
        opening = false;
        open = true;
        focusField = true;
        session++;
        query = string.Empty;
        appear.Snap(Frame.Look.ReduceMotion ? 1f : 0f);
        Rank();
    }

    private void Remember(string id)
    {
        var existing = recentCount;
        for (var index = 0; index < recentCount; index++)
        {
            if (string.Equals(recent[index], id, StringComparison.Ordinal))
            {
                existing = index;
                break;
            }
        }

        var last = Math.Min(existing, MaxRecent - 1);
        for (var index = last; index > 0; index--)
        {
            recent[index] = recent[index - 1];
        }

        recent[0] = id;
        recentCount = Math.Min(MaxRecent, Math.Max(recentCount, existing + 1));
    }

    // Lists the matches of the search best first, ties in the commands' own order; an empty search lists the recent
    // commands, then every other command under its group's heading, the groups in the order they first appear.
    private void Rank()
    {
        entryCount = 0;
        ranked = !query.AsSpan().Trim().IsEmpty;
        if (ranked)
        {
            RankMatches();
        }
        else
        {
            ListGroups();
        }

        selected = NextCommand(-1, 1);
        scrollTarget = 0f;
        scroll.Snap(0f);
        selection.Snap(selected >= 0 ? EntryTop(Frame.IsOpen ? Frame.Look : null, selected) : 0f);
    }

    private void RankMatches()
    {
        var found = 0;
        for (var command = 0; command < commandCount; command++)
        {
            var indices = matched.AsSpan(command * FuzzyMatch.MaxQueryLength, FuzzyMatch.MaxQueryLength);
            var score = FuzzyMatch.Score(query, commands[command].Title, indices, out matchedCounts[command]);
            if (score > 0)
            {
                rankKeys[found++] = ((long)(int.MaxValue - score) << 32) | (uint)command;
            }
        }

        var keys = rankKeys.AsSpan(0, found);
        keys.Sort();
        for (var index = 0; index < found; index++)
        {
            entries[entryCount++] = new Entry((int)(keys[index] & uint.MaxValue), null);
        }
    }

    private void ListGroups()
    {
        if (recentCount > 0)
        {
            var headed = false;
            for (var index = 0; index < recentCount; index++)
            {
                var command = Find(recent[index]);
                if (command < 0)
                {
                    continue;
                }

                if (!headed)
                {
                    entries[entryCount++] = new Entry(-1, RecentHeading);
                    headed = true;
                }

                entries[entryCount++] = new Entry(command, null);
            }
        }

        for (var first = 0; first < commandCount; first++)
        {
            var group = commands[first].Group;
            if (SeenGroup(group, first))
            {
                continue;
            }

            var headed = string.IsNullOrEmpty(group);
            for (var command = first; command < commandCount; command++)
            {
                if (!string.Equals(commands[command].Group, group, StringComparison.Ordinal) || IsRecent(commands[command].Id))
                {
                    continue;
                }

                if (!headed)
                {
                    entries[entryCount++] = new Entry(-1, group);
                    headed = true;
                }

                entries[entryCount++] = new Entry(command, null);
            }
        }
    }

    private bool SeenGroup(string? group, int before)
    {
        for (var command = 0; command < before; command++)
        {
            if (string.Equals(commands[command].Group, group, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsRecent(string id)
    {
        for (var index = 0; index < recentCount; index++)
        {
            if (string.Equals(recent[index], id, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private int Find(string? id)
    {
        for (var command = 0; command < commandCount; command++)
        {
            if (string.Equals(commands[command].Id, id, StringComparison.Ordinal))
            {
                return command;
            }
        }

        return -1;
    }

    private int NextCommand(int from, int step)
    {
        for (var index = from + step; index >= 0 && index < entryCount; index += step)
        {
            if (entries[index].Command >= 0)
            {
                return index;
            }
        }

        return from;
    }

    private static float EntryHeight(Look look, in Entry entry) =>
        entry.Command >= 0 ? Px(look.ControlHeightLarge) : Px(look.SpaceSmall) + TextPaint.LineHeight(TextRole.Footnote, look, Frame.Scale);

    private float EntryTop(Look? look, int entry)
    {
        if (look is null)
        {
            return 0f;
        }

        var top = 0f;
        for (var index = 0; index < entry; index++)
        {
            top += EntryHeight(look, in entries[index]);
        }

        return top;
    }

    private float ListHeight(Look look, out float content)
    {
        content = EntryTop(look, entryCount);
        if (entryCount == 0)
        {
            return Px(look.ControlHeightLarge);
        }

        return MathF.Min(content, VisibleRows * Px(look.ControlHeightLarge));
    }

    private int DrawCard(Look look, Rect screen, Rect work)
    {
        var drawList = ImGui.GetWindowDrawList();
        var amount = Math.Clamp(appear.Current, 0f, 1f);
        Paint.Fill(drawList, screen, Corners.Zero, CornerStyle.Circular, look.ShadowColor.MultiplyAlpha(ScrimAlpha * amount));
        var padding = Px(look.SpaceSmall);
        var fieldHeight = Px(look.MinHit);
        var listHeight = ListHeight(look, out var content);
        var width = MathF.Min(MathF.Max(1f, work.Width - 2f * Px(look.SpaceLarge)), CardWidthInRows * Px(look.RowHeight));
        var height = padding * 3f + fieldHeight + listHeight;
        var top = work.Y + work.Height * TopFraction - (1f - amount) * Px(look.SpaceSmall);
        var card = Rect.FromSize(new Vector2(MathF.Floor(work.X + (work.Width - width) * 0.5f), MathF.Floor(top)), new Vector2(width, height));
        var radius = Corners.All(Px(look.RadiusLarge));
        Paint.Shadow(drawList, card, radius, look.CornerStyle, look.ShadowColor.MultiplyAlpha(amount), Px(look.SpaceLarge), new Vector2(0f, Px(look.SpaceExtraSmall)));
        Paint.Material(drawList, card, radius, look.CornerStyle, look.PanelMaterial, look, Frame.Glass, Frame.Scale, amount);
        Paint.Stroke(drawList, card, radius, look.CornerStyle, Accessible.Separator(look).MultiplyAlpha(amount), Px(1f));
        DrawField(card, padding, fieldHeight);
        var list = Rect.FromSize(new Vector2(card.X + padding, card.Y + padding * 2f + fieldHeight), new Vector2(card.Width - 2f * padding, listHeight));
        var chosen = HandleKeys(look, listHeight, content);
        var pointerChosen = DrawList(drawList, look, list, content);
        if (chosen < 0)
        {
            chosen = pointerChosen;
        }

        if (chosen < 0 && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && ImGui.IsWindowHovered() && !card.Contains(ImGui.GetMousePos()))
        {
            open = false;
        }

        return chosen;
    }

    private void DrawField(Rect card, float padding, float fieldHeight)
    {
        ImGui.SetCursorScreenPos(new Vector2(card.X + padding, card.Y + padding));
        ImGui.SetNextItemWidth(card.Width - 2f * padding);
        if (focusField)
        {
            ImGui.SetKeyboardFocusHere();
        }

        ImGui.PushID(session);
        if (Gw.TextField(ref query, Placeholder, default, MaxQueryCharacters, false, SearchGlyph))
        {
            Rank();
        }

        focusField = !ImGui.IsItemActive() && !ImGui.IsMouseDown(ImGuiMouseButton.Left);
        ImGui.PopID();
        ImGui.SetCursorScreenPos(new Vector2(card.X, card.Y + padding + fieldHeight));
    }

    private int HandleKeys(Look look, float listHeight, float content)
    {
        if (ImGui.IsKeyPressed(ImGuiKey.Escape, false))
        {
            open = false;
            return -1;
        }

        if ((ImGui.IsKeyPressed(ImGuiKey.Enter, false) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false)) && selected >= 0 && entries[selected].Command >= 0)
        {
            return entries[selected].Command;
        }

        var step = ImGui.IsKeyPressed(ImGuiKey.DownArrow, true) ? 1 : ImGui.IsKeyPressed(ImGuiKey.UpArrow, true) ? -1 : 0;
        if (step == 0 || selected < 0)
        {
            return -1;
        }

        selected = NextCommand(selected, step);
        var top = EntryTop(look, selected);
        var bottom = top + EntryHeight(look, in entries[selected]);
        var heading = step < 0 && selected > 0 && entries[selected - 1].Command < 0 ? EntryHeight(look, in entries[selected - 1]) : 0f;
        if (top - heading < scrollTarget)
        {
            scrollTarget = top - heading;
        }
        else if (bottom > scrollTarget + listHeight)
        {
            scrollTarget = bottom - listHeight;
        }

        scrollTarget = Math.Clamp(scrollTarget, 0f, MathF.Max(0f, content - listHeight));
        return -1;
    }

    private int DrawList(ImDrawListPtr drawList, Look look, Rect list, float content)
    {
        var inputOutput = ImGui.GetIO();
        var pointer = ImGui.GetMousePos();
        var hovering = list.Contains(pointer) && ImGui.IsWindowHovered();
        if (hovering && inputOutput.MouseWheel is > 0f or < 0f)
        {
            scrollTarget = Math.Clamp(scrollTarget - inputOutput.MouseWheel * Px(Surface.WheelStep), 0f, MathF.Max(0f, content - list.Height));
        }

        Gw.Drive(ref scroll, scrollTarget, look.Spring);
        if (entryCount == 0)
        {
            TextPaint.DrawInBox(drawList, list, NoMatches, TextRole.Footnote, look.TertiaryLabel, look, Frame.Scale, TextAlign.Center);
            return -1;
        }

        var hovered = -1;
        var top = list.Y - scroll.Current;
        for (var index = 0; index < entryCount && hovering; index++)
        {
            var height = EntryHeight(look, in entries[index]);
            if (pointer.Y >= top && pointer.Y < top + height && entries[index].Command >= 0)
            {
                hovered = index;
            }

            top += height;
        }

        if (hovered >= 0 && (inputOutput.MouseDelta.X is > 0f or < 0f || inputOutput.MouseDelta.Y is > 0f or < 0f))
        {
            selected = hovered;
        }

        drawList.PushClipRect(list.Min, list.Max, true);
        if (selected >= 0)
        {
            Gw.Drive(ref selection, EntryTop(look, selected), look.FastSpring);
            var marker = Rect.FromSize(new Vector2(list.X, list.Y - scroll.Current + selection.Current), new Vector2(list.Width, Px(look.ControlHeightLarge)));
            Paint.Fill(drawList, marker, Corners.All(Px(look.RadiusMedium)), look.CornerStyle, look.Fill);
        }

        top = list.Y - scroll.Current;
        for (var index = 0; index < entryCount; index++)
        {
            var height = EntryHeight(look, in entries[index]);
            if (top + height >= list.Y && top <= list.Max.Y)
            {
                DrawEntry(drawList, look, in entries[index], Rect.FromSize(new Vector2(list.X, top), new Vector2(list.Width, height)), index == selected);
            }

            top += height;
        }

        drawList.PopClipRect();
        return hovered >= 0 && ImGui.IsMouseClicked(ImGuiMouseButton.Left) ? entries[hovered].Command : -1;
    }

    private void DrawEntry(ImDrawListPtr drawList, Look look, in Entry entry, Rect row, bool isSelected)
    {
        var scale = Frame.Scale;
        var inset = Px(look.SpaceMedium);
        if (entry.Command < 0)
        {
            var heading = new Rect(new Vector2(row.X + inset, row.Y + Px(look.SpaceSmall)), new Vector2(row.Max.X - inset, row.Max.Y));
            TextPaint.DrawInBox(drawList, heading, entry.Heading, TextRole.Footnote, look.SecondaryLabel, look, scale);
            return;
        }

        ref readonly var command = ref commands[entry.Command];
        var left = row.X + inset;
        if (hasIcons)
        {
            var box = Px(look.Type.Size(TextRole.Icon) + look.SpaceSmall);
            if (!string.IsNullOrEmpty(command.Icon))
            {
                TextPaint.Icon(drawList, new Vector2(left + box * 0.5f, row.Center.Y), command.Icon, Px(look.Type.ScaledSize(TextRole.Icon)), isSelected ? look.Accent : look.SecondaryLabel, look);
            }

            left += box + Px(look.SpaceSmall);
        }

        var right = row.Max.X - inset;
        if (!string.IsNullOrEmpty(command.Shortcut))
        {
            right = DrawKeycaps(drawList, look, command.Shortcut, right, row.Center.Y) - inset;
        }

        if (ranked && !string.IsNullOrEmpty(command.Group))
        {
            var groupWidth = MathF.Min(TextPaint.Measure(command.Group, TextRole.Footnote, look, scale).X, MathF.Max(0f, (right - left) * 0.5f));
            var groupBox = new Rect(new Vector2(right - groupWidth, row.Y), new Vector2(right, row.Max.Y));
            TextPaint.DrawInBox(drawList, groupBox, command.Group, TextRole.Footnote, look.TertiaryLabel, look, scale, TextAlign.End);
            right -= groupWidth + inset;
        }

        var indices = ranked ? matched.AsSpan(entry.Command * FuzzyMatch.MaxQueryLength, matchedCounts[entry.Command]) : ReadOnlySpan<int>.Empty;
        DrawTitle(drawList, look, new Rect(new Vector2(left, row.Y), new Vector2(MathF.Max(left, right), row.Max.Y)), command.Title, indices);
    }

    private static void DrawTitle(ImDrawListPtr drawList, Look look, Rect box, ReadOnlySpan<char> title, ReadOnlySpan<int> indices)
    {
        if (box.Width <= 0f)
        {
            return;
        }

        var scale = Frame.Scale;
        var top = box.Center.Y - TextPaint.LineHeight(TextRole.Body, look, scale) * 0.5f;
        var x = box.X;
        var start = 0;
        var next = 0;
        drawList.PushClipRect(box.Min, box.Max, true);
        while (start < title.Length && x < box.Max.X)
        {
            var isMatch = next < indices.Length && indices[next] == start;
            var end = start + 1;
            if (isMatch)
            {
                next++;
                while (end < title.Length && next < indices.Length && indices[next] == end)
                {
                    next++;
                    end++;
                }
            }
            else
            {
                while (end < title.Length && (next >= indices.Length || indices[next] != end))
                {
                    end++;
                }
            }

            var run = title[start..end];
            TextPaint.Draw(drawList, new Vector2(x, top), run, TextRole.Body, isMatch ? look.Accent : look.Label, look, scale);
            x += TextPaint.Measure(run, TextRole.Body, look, scale).X;
            start = end;
        }

        drawList.PopClipRect();
    }

    // Draws the shortcut's keys as keycaps ending at the right edge and returns where the first one starts.
    private static float DrawKeycaps(ImDrawListPtr drawList, Look look, ReadOnlySpan<char> shortcut, float right, float centerY)
    {
        var scale = Frame.Scale;
        var padding = Px(look.SpaceExtraSmall);
        var height = TextPaint.LineHeight(TextRole.Footnote, look, scale) + padding;
        var gap = Px(look.SpaceExtraSmall);
        var total = 0f;
        var parts = 0;
        for (var rest = shortcut; !rest.IsEmpty; parts++)
        {
            var key = NextKey(ref rest);
            total += KeycapWidth(look, key, height, padding) + (parts > 0 ? gap : 0f);
        }

        var x = right - total;
        var left = x;
        var radius = Corners.All(MathF.Min(Px(look.RadiusSmall), height * 0.5f));
        for (var rest = shortcut; !rest.IsEmpty;)
        {
            var key = NextKey(ref rest);
            var width = KeycapWidth(look, key, height, padding);
            var cap = Rect.FromSize(new Vector2(x, centerY - height * 0.5f), new Vector2(width, height));
            Paint.Fill(drawList, cap, radius, look.CornerStyle, Accessible.SecondaryFill(look));
            Paint.Stroke(drawList, cap, radius, look.CornerStyle, Accessible.Separator(look), Px(1f));
            TextPaint.DrawInBox(drawList, cap, key, TextRole.Footnote, look.SecondaryLabel, look, scale, TextAlign.Center, TextTruncation.None);
            x += width + gap;
        }

        return left;
    }

    private static float KeycapWidth(Look look, ReadOnlySpan<char> key, float height, float padding) =>
        MathF.Max(height, TextPaint.Measure(key, TextRole.Footnote, look, Frame.Scale).X + 2f * padding);

    private static ReadOnlySpan<char> NextKey(ref ReadOnlySpan<char> rest)
    {
        var plus = rest.Length > 1 ? rest[1..].IndexOf('+') : -1;
        if (plus < 0)
        {
            var last = rest;
            rest = ReadOnlySpan<char>.Empty;
            return last;
        }

        var key = rest[..(plus + 1)];
        rest = rest[(plus + 2)..];
        return key;
    }

    private readonly record struct Entry(int Command, string? Heading);
}
