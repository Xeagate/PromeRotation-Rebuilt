using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const float FieldBorderThickness = 1f;
    private const float FieldFocusBorderThickness = 2f;
    private const float SelectionAlpha = 0.35f;
    private const int VisibleEntries = 8;
    private const float PickerWidthInRows = 4.5f;
    private const float PickerInputRows = 4f;
    private const float CompactWidthInRows = 2f;
    private const float ChevronThickness = 1.5f;
    private const float CheckThickness = 2f;
    private const float CheckKneeX = -0.3f;
    private const float CheckKneeY = 0.65f;
    private const float CheckTipY = -0.75f;
    private const int InputStyleColors = 11;
    private const int InputStyleVars = 3;
    private const int PopupStyleColors = 6;
    private const int PopupStyleVars = 3;
    private const int PickerStyleColors = 5;
    private const int PickerStyleVars = 1;
    private const int ListStyleColors = 5;
    private const int ListStyleVars = 2;
    private const ImGuiWindowFlags PopupFlags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                                                ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings;
    private const ImGuiWindowFlags ListPopupFlags = PopupFlags | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

    private static uint capturingKeybind;
    private static string comboFilter = string.Empty;

    /// <summary>
    /// A text field: the Look's input fill with the medium radius, an optional leading icon, a placeholder in the
    /// tertiary ink, and the text itself through <c>ImGui.InputText</c> with transparent frame colours pushed, so
    /// editing, selection, the clipboard, IME and CJK input are ImGui's own. The border turns to the accent while the
    /// field is being edited, and an optional label sits to its left, outside the field's width: the item width when
    /// the caller set one, the available width otherwise. <paramref name="flags"/> pass through to the input, and
    /// <paramref name="borderless"/> leaves out the fill and the border for a field drawn inside a capsule of the
    /// caller's, as the search field draws it (the focus ring stays). Returns true on the frames the text changed; the
    /// string is the caller's and is replaced only then. <c>ImGui.IsItemDeactivatedAfterEdit</c> works afterwards, for
    /// saving once an edit ends.
    /// </summary>
    public static bool TextField(ref string text, ImU8String hint = default, ImU8String label = default, int maxLength = 512, bool password = false, ReadOnlySpan<char> leadingIcon = default, ImGuiInputTextFlags flags = ImGuiInputTextFlags.None, bool borderless = false)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var drawList = ImGui.GetWindowDrawList();
        Span<char> labelStack = stackalloc char[ContentChars.StackLength];
        using var labelChars = new ContentChars(label.Span, labelStack);
        PushFieldId(label);
        var disabled = IsDisabled();
        ImGui.PushFont(TextPaint.FontFor(TextRole.Body, look, scale));
        var fontSize = ImGui.GetFontSize();
        var fieldHeight = MathF.Max(Px(look.ControlHeight), fontSize + 2f * Px(look.SpaceExtraSmall));
        var itemHeight = MathF.Max(fieldHeight, Px(look.MinHit));
        var origin = ImGui.GetCursorScreenPos();
        var available = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var fieldLeft = PlaceFieldLabel(drawList, look, labelChars.Span, origin, itemHeight, available, out var fieldWidth);
        fieldWidth = FieldWidth(fieldLeft, origin.Y, fieldWidth);
        var fieldTop = origin.Y + (itemHeight - fieldHeight) * 0.5f;
        var field = new Rect(new Vector2(fieldLeft, fieldTop), new Vector2(fieldLeft + fieldWidth, fieldTop + fieldHeight));
        var radius = ControlCorners(field, Corners.All(Px(look.RadiusMedium)));
        if (!borderless)
        {
            Paint.Fill(drawList, field, radius, look.CornerStyle, Dimmed(Accessible.Surface(look, look.TertiaryBackground), disabled));
        }

        var textInset = Px(look.SpaceMedium);
        if (!leadingIcon.IsEmpty)
        {
            var iconSize = Px(look.Type.ScaledSize(TextRole.Icon));
            TextPaint.Icon(drawList, new Vector2(field.X + textInset + iconSize * 0.5f, field.Center.Y), leadingIcon, iconSize, Dimmed(look.SecondaryLabel, disabled), look);
            textInset += iconSize + Px(look.SpaceSmall);
        }

        var id = ImGui.GetID("##gw-text"u8);
        ImGui.SetNextItemWidth(fieldWidth);
        PushInputStyle(look, textInset, (itemHeight - fontSize) * 0.5f, radius.TopLeft);
        var inputFlags = flags | (password ? ImGuiInputTextFlags.Password : ImGuiInputTextFlags.None);
        bool changed;
        if (hint.IsEmpty)
        {
            hint.Recycle();
            changed = ImGui.InputText("##gw-text"u8, ref text, maxLength, inputFlags);
        }
        else
        {
            changed = ImGui.InputTextWithHint("##gw-text"u8, hint, ref text, maxLength, inputFlags);
        }

        PopInputStyle();
        ImGui.PopFont();
        MarkCommitted(ImGui.IsItemDeactivatedAfterEdit());
        var active = ImGui.IsItemActive();
        var keyboardFocused = ImGui.IsItemFocused() && ImGui.GetIO().NavVisible;
        ref var motion = ref MotionFor(id);
        Drive(ref motion.Value, active ? 1f : 0f, look.FastSpring);
        if (!borderless)
        {
            DrawFieldBorder(drawList, look, field, radius, motion.Value.Current, disabled);
        }

        FocusRing(drawList, new Item(field, field, id, false, false, false, keyboardFocused, disabled), radius, look.CornerStyle);
        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// A text area <paramref name="lines"/> lines tall: the Look's input fill with the medium radius, a placeholder
    /// while the text is empty, and the text through <c>ImGui.InputTextMultiline</c> with transparent frame colours
    /// pushed, so editing, selection, the clipboard, IME and CJK input are ImGui's own. Text past the last line scrolls,
    /// or the area grows with it when <paramref name="growsToContent"/> is set. The border turns to the accent while
    /// editing, and the area takes the item width when the caller set one and the available width otherwise.
    /// <paramref name="flags"/> and <paramref name="callback"/> pass through to the input, as ImGui defines them (a
    /// character filter, an always callback), and <paramref name="borderless"/> leaves out the fill and the border for
    /// an area drawn inside a capsule of the caller's, as the composer draws it (the focus ring stays). Returns true on
    /// the frames the text changed; <c>ImGui.IsItemDeactivatedAfterEdit</c> works afterwards.
    /// </summary>
    public static bool TextArea(ref string text, ImU8String hint = default, int lines = 3, int maxLength = 2048, bool growsToContent = false, ImGuiInputTextFlags flags = ImGuiInputTextFlags.None, ImGui.ImGuiInputTextCallbackDelegate? callback = null, bool borderless = false)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var drawList = ImGui.GetWindowDrawList();
        Span<char> hintStack = stackalloc char[ContentChars.StackLength];
        using var hintChars = new ContentChars(hint.Span, hintStack);
        hint.Recycle();
        PushFieldId(default);
        var disabled = IsDisabled();
        ImGui.PushFont(TextPaint.FontFor(TextRole.Body, look, scale));
        var fontSize = ImGui.GetFontSize();
        var shownLines = Math.Max(1, lines);
        if (growsToContent)
        {
            shownLines = Math.Max(shownLines, ControlsText.LineCount(text));
        }

        var paddingX = Px(look.SpaceMedium);
        var paddingY = Px(look.SpaceSmall);
        var origin = ImGui.GetCursorScreenPos();
        var width = ItemWidth(MathF.Max(ImGui.GetContentRegionAvail().X, 1f));
        var height = shownLines * fontSize + 2f * paddingY;
        var field = Rect.FromSize(origin, new Vector2(width, height));
        var radius = ControlCorners(field, Corners.All(Px(look.RadiusMedium)));
        if (!borderless)
        {
            Paint.Fill(drawList, field, radius, look.CornerStyle, Dimmed(Accessible.Surface(look, look.TertiaryBackground), disabled));
        }

        var id = ImGui.GetID("##gw-area"u8);
        PushInputStyle(look, paddingX, paddingY, radius.TopLeft);
        var changed = callback is null
            ? ImGui.InputTextMultiline("##gw-area"u8, ref text, maxLength, field.Size, flags)
            : ImGui.InputTextMultiline("##gw-area"u8, ref text, maxLength, field.Size, flags, callback);
        PopInputStyle();
        ImGui.PopFont();
        MarkCommitted(ImGui.IsItemDeactivatedAfterEdit());
        var active = ImGui.IsItemActive();
        var keyboardFocused = ImGui.IsItemFocused() && ImGui.GetIO().NavVisible;
        if (!hintChars.IsEmpty && text.Length == 0 && !active)
        {
            DrawAreaHint(drawList, look, scale, field, paddingX, paddingY, hintChars.Span, disabled);
        }

        ref var motion = ref MotionFor(id);
        Drive(ref motion.Value, active ? 1f : 0f, look.FastSpring);
        if (!borderless)
        {
            DrawFieldBorder(drawList, look, field, radius, motion.Value.Current, disabled);
        }

        FocusRing(drawList, new Item(field, field, id, false, false, false, keyboardFocused, disabled), radius, look.CornerStyle);
        ImGui.PopID();
        return changed;
    }

    // ImGui puts the typed text's glyph tops at the frame padding, while TextPaint adds the role's half leading above a line; the hint takes it off to sit where the text will.
    private static void DrawAreaHint(ImDrawListPtr drawList, Look look, float scale, Rect field, float paddingX, float paddingY, ReadOnlySpan<char> hint, bool disabled)
    {
        var halfLeading = (TextPaint.LineHeight(TextRole.Body, look, scale) - look.Type.ScaledSize(TextRole.Body) * scale) * 0.5f;
        TextPaint.Draw(drawList, new Vector2(field.X + paddingX, field.Y + paddingY - halfLeading), hint, TextRole.Body, Dimmed(look.TertiaryLabel, disabled), look, scale);
    }

    /// <summary>
    /// A drop-down: a field showing the selected item with a chevron, and on click a popup card listing the items as
    /// rows, eight at a time with a list that scrolls for more and opens with the selected item in view. With
    /// <paramref name="filter"/> the popup starts with a focused search field that narrows the items to those containing
    /// the typed text, case-insensitively; <paramref name="filterHint"/> is the field's placeholder and
    /// <paramref name="noMatches"/> the line shown when nothing matches, for a plugin that localizes them (empty shows
    /// <see cref="GwStrings.Search"/> and <see cref="GwStrings.NoMatches"/>, "Search" and "No matches" until a plugin
    /// sets them). An optional label sits to the field's left, outside its width (the item width when
    /// the caller set one, the available width otherwise). Returns true on the frame a different item was picked.
    /// </summary>
    public static bool ComboBox(ref int selected, ReadOnlySpan<string> items, ImU8String label = default, bool filter = false, ImU8String filterHint = default, ImU8String noMatches = default)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var drawList = ImGui.GetWindowDrawList();
        Span<char> labelStack = stackalloc char[ContentChars.StackLength];
        using var labelChars = new ContentChars(label.Span, labelStack);
        PushFieldId(label);
        var fieldHeight = Px(look.ControlHeight);
        var itemHeight = MathF.Max(fieldHeight, Px(look.MinHit));
        var origin = ImGui.GetCursorScreenPos();
        var available = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var fieldLeft = PlaceFieldLabel(drawList, look, labelChars.Span, origin, itemHeight, available, out var fieldWidth);
        fieldWidth = FieldWidth(fieldLeft, origin.Y, fieldWidth);
        var item = Reserve("##gw-combo"u8, new Vector2(fieldWidth, fieldHeight));
        ref var motion = ref MotionFor(item.Id);
        var rect = ControlRect(ref motion, in item, look);
        var open = ImGuiP.IsPopupOpen(item.Id, ImGuiPopupFlags.None);
        Drive(ref motion.Value, open ? 1f : 0f, look.FastSpring);
        var radius = ControlCorners(rect, Corners.All(Px(look.RadiusMedium)));
        Paint.Fill(drawList, rect, radius, look.CornerStyle, Dimmed(Accessible.Surface(look, look.TertiaryBackground), item.Disabled));
        var inset = Px(look.SpaceMedium);
        var chevronWidth = Px(look.SpaceSmall);
        if ((uint)selected < (uint)items.Length && items[selected] is { } selectedText)
        {
            var textRight = MathF.Max(rect.X + inset, rect.Max.X - inset - chevronWidth - Px(look.SpaceSmall));
            var textBox = new Rect(new Vector2(rect.X + inset, rect.Y), new Vector2(textRight, rect.Max.Y));
            TextPaint.DrawInBox(drawList, textBox, selectedText, TextRole.Body, Dimmed(look.Label, item.Disabled), look, scale);
        }

        DrawChevron(drawList, new Vector2(rect.Max.X - inset - chevronWidth * 0.5f, rect.Center.Y), chevronWidth, Dimmed(look.SecondaryLabel, item.Disabled), true);
        DrawFieldBorder(drawList, look, rect, radius, motion.Value.Current, item.Disabled);
        FocusRing(drawList, in item, radius, look.CornerStyle);
        if (item.Clicked && !item.Disabled)
        {
            ImGui.OpenPopup(item.Id);
        }

        var changed = DrawComboPopup(item.Id, item.Rect, ref selected, items, filter, filterHint.Span, noMatches.Span);
        filterHint.Recycle();
        noMatches.Recycle();
        MarkCommitted(changed);
        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// A colour field: a capsule showing the colour as a disc next to its hex code, and on click a popup card with
    /// <c>ImGui.ColorPicker4</c>. The capsule is as wide as its content unless the caller set an item width, and an
    /// optional label sits to its left. Returns true on the frames the colour changed.
    /// </summary>
    public static bool ColorField(ref Vector4 color, ImU8String label = default, bool alpha = true)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var drawList = ImGui.GetWindowDrawList();
        Span<char> labelStack = stackalloc char[ContentChars.StackLength];
        using var labelChars = new ContentChars(label.Span, labelStack);
        PushFieldId(label);
        var height = Px(look.ControlHeight);
        var itemHeight = MathF.Max(height, Px(look.MinHit));
        var pad = Px(look.SpaceSmall);
        var disc = MathF.Max(1f, height - 2f * pad);
        Span<char> hex = stackalloc char[ContentHex.MaxLength];
        var hexText = hex[..ContentHex.Format(color, alpha, hex)];
        var hexWidth = TextPaint.Measure(hexText, TextRole.Mono, look, scale).X;
        var width = pad + disc + pad + hexWidth + Px(look.SpaceMedium);
        var origin = ImGui.GetCursorScreenPos();
        var available = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var fieldLeft = PlaceFieldLabel(drawList, look, labelChars.Span, origin, itemHeight, available, out _);
        width = FieldWidth(fieldLeft, origin.Y, width);
        var item = Reserve("##gw-color"u8, new Vector2(width, height));
        ref var motion = ref MotionFor(item.Id);
        var rect = ControlRect(ref motion, in item, look);
        var open = ImGuiP.IsPopupOpen(item.Id, ImGuiPopupFlags.None);
        Drive(ref motion.Value, open ? 1f : 0f, look.FastSpring);
        var radius = PillCorners(rect);
        Paint.Fill(drawList, rect, radius, look.CornerStyle, Dimmed(Accessible.Surface(look, look.TertiaryBackground), item.Disabled));
        var shrink = rect.Height / height;
        var discRadius = disc * 0.5f * shrink;
        var discCenter = new Vector2(rect.X + (pad + disc * 0.5f) * shrink, rect.Center.Y);
        Paint.Circle(drawList, discCenter, discRadius, Dimmed(Color.FromVector4(color), item.Disabled));
        Paint.CircleStroke(drawList, discCenter, discRadius, Dimmed(Accessible.Separator(look), item.Disabled), Px(FieldBorderThickness));
        var textBox = new Rect(new Vector2(discCenter.X + discRadius + pad * shrink, rect.Y), new Vector2(rect.Max.X - Px(look.SpaceMedium) * shrink, rect.Max.Y));
        TextPaint.DrawInBox(drawList, textBox, hexText, TextRole.Mono, Dimmed(look.Label, item.Disabled), look, scale, TextAlign.Start, TextTruncation.None);
        DrawFieldBorder(drawList, look, rect, radius, motion.Value.Current, item.Disabled);
        FocusRing(drawList, in item, radius, look.CornerStyle);
        if (item.Clicked && !item.Disabled)
        {
            ImGui.OpenPopup(item.Id);
        }

        var changed = DrawColorPopup(item.Id, item.Rect, ref color, alpha, out var committedNow);
        MarkCommitted(committedNow);
        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// A field holding one key as a Win32 virtual-key code, 0 for none. Click it and it reads
    /// <see cref="GwStrings.PressAKey"/> ("Press a key") until a
    /// key is pressed: that key is stored, Escape cancels, Backspace clears, and a click elsewhere cancels. An
    /// optional label sits to its left, outside the field's width (the item width when the caller set one, the
    /// available width otherwise). Returns true on the frame the key changed. The Dalamud package adds a
    /// <c>VirtualKey</c> overload.
    /// </summary>
    public static bool KeybindField(ref int virtualKey, ImU8String label = default)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var drawList = ImGui.GetWindowDrawList();
        Span<char> labelStack = stackalloc char[ContentChars.StackLength];
        using var labelChars = new ContentChars(label.Span, labelStack);
        PushFieldId(label);
        var fieldHeight = Px(look.ControlHeight);
        var itemHeight = MathF.Max(fieldHeight, Px(look.MinHit));
        var origin = ImGui.GetCursorScreenPos();
        var available = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var fieldLeft = PlaceFieldLabel(drawList, look, labelChars.Span, origin, itemHeight, available, out var fieldWidth);
        fieldWidth = FieldWidth(fieldLeft, origin.Y, fieldWidth);
        var item = Reserve("##gw-keybind"u8, new Vector2(fieldWidth, fieldHeight));
        var changed = CaptureKeybind(in item, ref virtualKey, out var capturing);
        ref var motion = ref MotionFor(item.Id);
        var rect = ControlRect(ref motion, in item, look);
        Drive(ref motion.Value, capturing ? 1f : 0f, look.FastSpring);
        var radius = ControlCorners(rect, Corners.All(Px(look.RadiusMedium)));
        Paint.Fill(drawList, rect, radius, look.CornerStyle, Dimmed(Accessible.Surface(look, look.TertiaryBackground), item.Disabled));
        var inset = Px(look.SpaceMedium);
        var textBox = new Rect(new Vector2(rect.X + inset, rect.Y), new Vector2(MathF.Max(rect.X + inset, rect.Max.X - inset), rect.Max.Y));
        if (capturing)
        {
            TextPaint.DrawInBox(drawList, textBox, GwStrings.PressAKey, TextRole.Body, look.SecondaryLabel, look, scale);
        }
        else
        {
            Span<char> nameBuffer = stackalloc char[ContentKeys.MaxNameLength];
            var ink = virtualKey == ContentKeys.None ? look.TertiaryLabel : look.Label;
            TextPaint.DrawInBox(drawList, textBox, ContentKeys.Name(virtualKey, nameBuffer), TextRole.Body, Dimmed(ink, item.Disabled), look, scale);
        }

        DrawFieldBorder(drawList, look, rect, radius, motion.Value.Current, item.Disabled);
        FocusRing(drawList, in item, radius, look.CornerStyle);
        MarkCommitted(changed);
        ImGui.PopID();
        return changed;
    }

    private static void PushFieldId(ImU8String label)
    {
        if (!label.IsEmpty)
        {
            ImGui.PushID(label);
            return;
        }

        label.Recycle();
        ImGui.PushID((nint)NextAnonymousOrdinal());
    }

    private static float PlaceFieldLabel(ImDrawListPtr drawList, Look look, ReadOnlySpan<char> label, Vector2 origin, float itemHeight, float available, out float fieldWidth)
    {
        if (label.IsEmpty)
        {
            fieldWidth = available;
            return origin.X;
        }

        var gap = Px(look.SpaceMedium);
        var compact = Px(look.RowHeight) * CompactWidthInRows;
        var labelWidth = MathF.Min(TextPaint.Measure(label, TextRole.Body, look, Frame.Scale).X, MathF.Max(0f, available - gap - compact));
        var box = new Rect(origin, new Vector2(origin.X + labelWidth, origin.Y + itemHeight));
        TextPaint.DrawInBox(drawList, box, label, TextRole.Body, Dimmed(look.Label, IsDisabled()), look, Frame.Scale);
        fieldWidth = MathF.Max(1f, available - labelWidth - gap);
        return origin.X + labelWidth + gap;
    }

    private static float FieldWidth(float fieldLeft, float top, float fallback)
    {
        ImGui.SetCursorScreenPos(new Vector2(fieldLeft, top));
        return ItemWidth(fallback);
    }

    private static Rect ControlRect(ref WidgetMotion motion, in Item item, Look look)
    {
        var press = PressScale(ref motion, item.Held && !item.Disabled, look.PressScaleControl);
        var hover = HoverAmount(ref motion, item.Hovered && !item.Disabled);
        return item.Rect.Scaled(press * (1f + hover * look.HoverLift));
    }

    private static void PushInputStyle(Look look, float horizontalPadding, float verticalPadding, float rounding)
    {
        ImGui.PushStyleColor(ImGuiCol.FrameBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, 0u);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, 0u);
        ImGui.PushStyleColor(ImGuiCol.NavHighlight, 0u);
        ImGui.PushStyleColor(ImGuiCol.Text, look.Label.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.TextDisabled, look.TertiaryLabel.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.TextSelectedBg, look.Accent.MultiplyAlpha(SelectionAlpha).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, Accessible.Fill(look).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabHovered, look.SecondaryLabel.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabActive, look.Label.ToAbgr());
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(horizontalPadding, MathF.Max(0f, verticalPadding)));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, rounding);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
    }

    private static void PopInputStyle()
    {
        ImGui.PopStyleVar(InputStyleVars);
        ImGui.PopStyleColor(InputStyleColors);
    }

    private static void DrawFieldBorder(ImDrawListPtr drawList, Look look, Rect field, Corners radius, float focus, bool disabled)
    {
        var amount = Math.Clamp(focus, 0f, 1f);
        var color = Color.Lerp(Accessible.Separator(look), look.Accent, amount);
        var thickness = Px(FieldBorderThickness + (FieldFocusBorderThickness - FieldBorderThickness) * amount);
        Paint.Stroke(drawList, field, radius, look.CornerStyle, Dimmed(color, disabled), thickness);
    }

    private static void DrawChevron(ImDrawListPtr drawList, Vector2 center, float width, Color color, bool down)
    {
        if (drawList.IsNull || !color.IsVisible || width <= 0f)
        {
            return;
        }

        var half = width * 0.5f;
        var quarter = width * 0.25f;
        var first = down ? center + new Vector2(-half, -quarter) : center + new Vector2(-quarter, -half);
        var tip = down ? center + new Vector2(0f, quarter) : center + new Vector2(quarter, 0f);
        var last = down ? center + new Vector2(half, -quarter) : center + new Vector2(-quarter, half);
        drawList.PathLineTo(first);
        drawList.PathLineTo(tip);
        drawList.PathLineTo(last);
        drawList.PathStroke(color.ToAbgr(), ImDrawFlags.None, Px(ChevronThickness));
    }

    private static void DrawCheck(ImDrawListPtr drawList, Vector2 center, float width, Color color)
    {
        if (drawList.IsNull || !color.IsVisible || width <= 0f)
        {
            return;
        }

        var half = width * 0.5f;
        drawList.PathLineTo(center + new Vector2(-half, 0f));
        drawList.PathLineTo(center + new Vector2(half * CheckKneeX, half * CheckKneeY));
        drawList.PathLineTo(center + new Vector2(half, half * CheckTipY));
        drawList.PathStroke(color.ToAbgr(), ImDrawFlags.None, Px(CheckThickness));
    }

    private static bool DrawComboPopup(uint id, Rect field, ref int selected, ReadOnlySpan<string> items, bool filter, ReadOnlySpan<byte> filterHint, ReadOnlySpan<byte> noMatches)
    {
        if (!ImGuiP.IsPopupOpen(id, ImGuiPopupFlags.None))
        {
            return false;
        }

        var look = Frame.Look;
        var entryHeight = MathF.Max(Px(look.RowHeight), Px(look.MinHit));
        var padding = Px(look.SpaceSmall);
        var filterHeight = filter ? MathF.Max(Px(look.ControlHeight), Px(look.MinHit)) + ImGui.GetStyle().ItemSpacing.Y : 0f;
        var listHeight = entryHeight * Math.Clamp(items.Length, 1, VisibleEntries);
        var height = filterHeight + listHeight + 2f * padding;
        var viewport = ImGui.GetMainViewport();
        var top = ContentPopupPlacement.Top(field.Y, field.Max.Y, height, Px(look.SpaceExtraSmall), viewport.WorkPos.Y, viewport.WorkPos.Y + viewport.WorkSize.Y);
        ImGui.SetNextWindowPos(new Vector2(field.X, top));
        ImGui.SetNextWindowSize(new Vector2(field.Width, height));
        var radius = Corners.All(Px(look.RadiusMedium));
        PushPopupStyle(look, padding, radius.TopLeft);
        var shown = ImGuiP.BeginPopupEx(id, ListPopupFlags);
        PopPopupStyle();
        if (!shown)
        {
            return false;
        }

        var appearing = ImGui.IsWindowAppearing();
        DrawPopupCard(look, radius);
        if (filter)
        {
            DrawComboFilter(appearing, filterHint);
        }

        var changed = DrawComboList(look, entryHeight, ref selected, items, filter ? comboFilter.AsSpan().Trim() : ReadOnlySpan<char>.Empty, appearing, noMatches);
        ImGui.EndPopup();
        return changed;
    }

    private static void DrawComboFilter(bool appearing, ReadOnlySpan<byte> hint)
    {
        if (appearing)
        {
            comboFilter = string.Empty;
            ImGui.SetKeyboardFocusHere();
        }

        TextField(ref comboFilter, hint.IsEmpty ? GwStrings.SearchUtf8 : hint);
    }

    private static bool DrawComboList(Look look, float entryHeight, ref int selected, ReadOnlySpan<string> items, ReadOnlySpan<char> query, bool appearing, ReadOnlySpan<byte> noMatches)
    {
        PushListStyle(look);
        var open = ImGui.BeginChild("##gw-list"u8, Vector2.Zero, false, ImGuiWindowFlags.NavFlattened);
        PopListStyle();
        var changed = false;
        if (open)
        {
            changed = DrawComboEntries(look, entryHeight, ref selected, items, query, appearing, noMatches);
        }

        ImGui.EndChild();
        return changed;
    }

    private static bool DrawComboEntries(Look look, float entryHeight, ref int selected, ReadOnlySpan<string> items, ReadOnlySpan<char> query, bool appearing, ReadOnlySpan<byte> noMatches)
    {
        var count = ContentComboFilter.Count(items, query);
        if (count == 0)
        {
            DrawNoMatches(look, entryHeight, noMatches);
            return false;
        }

        if (appearing)
        {
            ScrollComboEntryIntoView(ContentComboFilter.OrdinalOf(items, query, selected), entryHeight);
        }

        var width = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var changed = false;
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
        var clipper = new ImGuiListClipper();
        clipper.Begin(count, entryHeight);
        while (clipper.Step())
        {
            changed |= DrawComboRange(look, width, entryHeight, ref selected, items, query, clipper.DisplayStart, clipper.DisplayEnd);
        }

        ImGui.PopStyleVar();
        return changed;
    }

    private static bool DrawComboRange(Look look, float width, float height, ref int selected, ReadOnlySpan<string> items, ReadOnlySpan<char> query, int start, int end)
    {
        var changed = false;
        var ordinal = 0;
        for (var index = 0; index < items.Length && ordinal < end; index++)
        {
            if (!ContentComboFilter.Matches(items[index], query))
            {
                continue;
            }

            if (ordinal >= start)
            {
                ImGui.PushID((nint)(index + 1));
                if (DrawComboEntry(look, width, height, items[index], index == selected))
                {
                    changed = selected != index;
                    selected = index;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.PopID();
            }

            ordinal++;
        }

        return changed;
    }

    private static void ScrollComboEntryIntoView(int ordinal, float entryHeight)
    {
        if (ordinal < 0)
        {
            ImGui.SetScrollY(0f);
            return;
        }

        var listHeight = ImGui.GetWindowSize().Y;
        ImGui.SetScrollY(MathF.Max(0f, ordinal * entryHeight - (listHeight - entryHeight) * 0.5f));
    }

    private static void DrawNoMatches(Look look, float height, ReadOnlySpan<byte> text)
    {
        var width = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var rect = Display(new Vector2(width, height), out var disabled);
        Span<char> stack = stackalloc char[ContentChars.StackLength];
        using var chars = new ContentChars(text, stack);
        var shown = chars.IsEmpty ? GwStrings.NoMatches.AsSpan() : chars.Span;
        TextPaint.DrawInBox(ImGui.GetWindowDrawList(), rect, shown, TextRole.Footnote, Dimmed(look.TertiaryLabel, disabled), look, Frame.Scale, TextAlign.Center);
    }

    private static void PushListStyle(Look look)
    {
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, Accessible.Fill(look).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabHovered, look.SecondaryLabel.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabActive, look.Label.ToAbgr());
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, 0f);
    }

    private static void PopListStyle()
    {
        ImGui.PopStyleVar(ListStyleVars);
        ImGui.PopStyleColor(ListStyleColors);
    }

    private static bool DrawComboEntry(Look look, float width, float height, string? text, bool isSelected)
    {
        var entry = Reserve("##gw-entry"u8, new Vector2(width, height));
        ref var motion = ref MotionFor(entry.Id);
        var hover = HoverAmount(ref motion, entry.Hovered);
        Drive(ref motion.Press, entry.Held ? 1f : 0f, look.FastSpring);
        var drawList = ImGui.GetWindowDrawList();
        var rect = entry.Rect;
        var radius = Corners.All(Px(look.RadiusSmall));
        Paint.Fill(drawList, rect, radius, look.CornerStyle, look.SecondaryFill.MultiplyAlpha(hover));
        Paint.Fill(drawList, rect, radius, look.CornerStyle, look.Fill.MultiplyAlpha(motion.Press.Current));
        var inset = Px(look.SpaceMedium);
        var checkWidth = Px(look.SpaceMedium);
        if (text != null)
        {
            var textRight = MathF.Max(rect.X + inset, rect.Max.X - inset - checkWidth - Px(look.SpaceSmall));
            var textBox = new Rect(new Vector2(rect.X + inset, rect.Y), new Vector2(textRight, rect.Max.Y));
            TextPaint.DrawInBox(drawList, textBox, text, TextRole.Body, isSelected ? look.Accent : look.Label, look, Frame.Scale);
        }

        if (isSelected)
        {
            DrawCheck(drawList, new Vector2(rect.Max.X - inset - checkWidth * 0.5f, rect.Center.Y), checkWidth, look.Accent);
        }

        FocusRing(drawList, in entry, radius, look.CornerStyle);
        return entry.Clicked;
    }

    private static bool DrawColorPopup(uint id, Rect field, ref Vector4 color, bool alpha, out bool committed)
    {
        committed = false;
        if (!ImGuiP.IsPopupOpen(id, ImGuiPopupFlags.None))
        {
            return false;
        }

        var look = Frame.Look;
        var pickerWidth = Px(look.RowHeight * PickerWidthInRows);
        var padding = Px(look.SpaceMedium);
        var viewport = ImGui.GetMainViewport();
        var estimatedHeight = pickerWidth + 2f * padding + (ImGui.GetFrameHeight() + ImGui.GetStyle().ItemSpacing.Y) * PickerInputRows;
        var top = ContentPopupPlacement.Top(field.Y, field.Max.Y, estimatedHeight, Px(look.SpaceExtraSmall), viewport.WorkPos.Y, viewport.WorkPos.Y + viewport.WorkSize.Y);
        ImGui.SetNextWindowPos(new Vector2(field.X, top));
        var radius = Corners.All(Px(look.RadiusLarge));
        PushPopupStyle(look, padding, radius.TopLeft);
        var shown = ImGuiP.BeginPopupEx(id, PopupFlags | ImGuiWindowFlags.AlwaysAutoResize);
        PopPopupStyle();
        if (!shown)
        {
            return false;
        }

        DrawPopupCard(look, radius);
        PushPickerStyle(look);
        ImGui.SetNextItemWidth(pickerWidth);
        var flags = ImGuiColorEditFlags.NoSidePreview | ImGuiColorEditFlags.NoSmallPreview | ImGuiColorEditFlags.NoLabel |
                    ImGuiColorEditFlags.DisplayHex | ImGuiColorEditFlags.PickerHueBar |
                    (alpha ? ImGuiColorEditFlags.AlphaBar : ImGuiColorEditFlags.NoAlpha);
        var changed = ImGui.ColorPicker4("##gw-picker"u8, ref color, flags);
        committed = ImGui.IsItemDeactivatedAfterEdit();
        PopPickerStyle();
        ImGui.EndPopup();
        return changed;
    }

    private static void PushPopupStyle(Look look, float padding, float rounding)
    {
        ImGui.PushStyleColor(ImGuiCol.PopupBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.Border, 0u);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, Accessible.Fill(look).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabHovered, look.SecondaryLabel.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabActive, look.Label.ToAbgr());
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(padding, padding));
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, rounding);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
    }

    private static void PopPopupStyle()
    {
        ImGui.PopStyleVar(PopupStyleVars);
        ImGui.PopStyleColor(PopupStyleColors);
    }

    private static void PushPickerStyle(Look look)
    {
        ImGui.PushStyleColor(ImGuiCol.FrameBg, Accessible.Surface(look, look.TertiaryBackground).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, Accessible.Fill(look).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, Accessible.Fill(look).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.Text, look.Label.ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.Border, Accessible.Separator(look).ToAbgr());
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, Px(look.RadiusSmall));
    }

    private static void PopPickerStyle()
    {
        ImGui.PopStyleVar(PickerStyleVars);
        ImGui.PopStyleColor(PickerStyleColors);
    }

    private static void DrawPopupCard(Look look, Corners radius)
    {
        var drawList = ImGui.GetWindowDrawList();
        var rect = Rect.FromSize(ImGui.GetWindowPos(), ImGui.GetWindowSize());
        var blur = Px(look.SpaceMedium);
        var offset = new Vector2(0f, Px(look.SpaceExtraSmall) * 0.5f);
        var reach = new Vector2(blur + offset.Y);
        drawList.PushClipRect(rect.Min - reach, rect.Max + reach, false);
        Paint.Shadow(drawList, rect, radius, look.CornerStyle, look.ShadowColor, blur, offset);
        Paint.Material(drawList, rect, radius, look.CornerStyle, look.PanelMaterial, look, Frame.Glass, Frame.Scale);
        Paint.Stroke(drawList, rect, radius, look.CornerStyle, Accessible.Separator(look), Px(FieldBorderThickness));
        drawList.PopClipRect();
    }

    private static bool CaptureKeybind(in Item item, ref int virtualKey, out bool capturing)
    {
        capturing = capturingKeybind == item.Id;
        if (item.Clicked && !item.Disabled)
        {
            capturing = !capturing;
            capturingKeybind = capturing ? item.Id : 0u;
            return false;
        }

        if (!capturing)
        {
            return false;
        }

        if (item.Disabled || (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !item.Hovered))
        {
            capturing = false;
            capturingKeybind = 0u;
            return false;
        }

        ImGui.SetNextFrameWantCaptureKeyboard(true);
        var pressed = PressedBindableKey();
        if (pressed == (int)ImGuiKey.None)
        {
            return false;
        }

        var mapped = pressed == (int)ImGuiKey.Backspace ? ContentKeys.None : ContentKeys.VirtualKeyForCode(pressed);
        if (mapped == ContentKeys.None && pressed != (int)ImGuiKey.Backspace && pressed != (int)ImGuiKey.Escape)
        {
            return false;
        }

        capturing = false;
        capturingKeybind = 0u;
        if (pressed == (int)ImGuiKey.Escape || virtualKey == mapped)
        {
            return false;
        }

        virtualKey = mapped;
        return true;
    }

    private static int PressedBindableKey()
    {
        for (var code = (int)ImGuiKey.NamedKeyBegin; code < (int)ImGuiKey.GamepadStart; code++)
        {
            if (ImGui.IsKeyPressed((ImGuiKey)code, false))
            {
                return code;
            }
        }

        return (int)ImGuiKey.None;
    }
}
