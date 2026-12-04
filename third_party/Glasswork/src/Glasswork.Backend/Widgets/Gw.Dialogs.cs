using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const int MaxDialogs = 8;
    private const int MaxDialogDepth = 4;
    private const float DialogWidthInRows = 9f;
    private const float AlertWidthInRows = 6.5f;
    private const float DialogAppearScale = 0.96f;
    private const float DialogSettled = 0.999f;
    private const float ScrimShadowMultiple = 2f;
    private const float ScrimMaxAlpha = 0.6f;
    private const int ModalStyleVars = 3;
    private const int VertexAlphaShift = 24;
    private const uint VertexColorMask = 0x00FFFFFFu;
    private const ImGuiWindowFlags ModalFlags = ImGuiWindowFlags.Modal | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                                                ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBackground |
                                                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoCollapse;
    private const ImGuiWindowFlags DialogContentFlags = ImGuiWindowFlags.NavFlattened | ImGuiWindowFlags.NoBackground;
    private const ImGuiWindowFlags FittedContentFlags = DialogContentFlags | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

    private static readonly DialogSlot[] DialogSlots = new DialogSlot[MaxDialogs];
    private static readonly DialogFrame[] DialogFrames = new DialogFrame[MaxDialogDepth];
    private static int dialogDepth;

    /// <summary>
    /// A modal dialog through ImGui's popup modal machinery, drawn by the Look: a scrim of <c>ShadowColor</c> over the
    /// whole viewport, a card centred on it on the panel material with the large radius, <paramref name="title"/> in
    /// Headline, and whatever is drawn before <see cref="EndDialog"/> as its content, its buttons included. The card
    /// is <paramref name="size"/> logical units (nine row heights wide and as tall as its content, measured the frame
    /// before, when a component is zero), held inside the viewport, and the content scrolls when it is taller. Setting
    /// <paramref name="open"/> opens it on this frame and clearing it closes it; Escape and a click on the scrim close
    /// it and clear <paramref name="open"/>. While it is open ImGui keeps the keyboard inside it, and focus goes back
    /// to the window that opened it when it closes. It appears with a spring from 96 percent scale and transparent,
    /// snapped under reduced motion. Returns true while it is open: then draw the content and call
    /// <see cref="EndDialog"/>, as with <c>ImGui.BeginPopupModal</c>. A dialog drawn inside another's content opens
    /// above it. One whose <paramref name="open"/> is set while another dialog or <see cref="Alert"/> is open beside it
    /// (drawn at the same level, from the same or another window) waits: it returns false with
    /// <paramref name="open"/> still set and opens on the frame the other closes, so dialogs set together show one
    /// after another in the order they opened.
    /// </summary>
    public static bool Dialog(ImU8String id, ref bool open, ImU8String title, Vector2 size = default)
    {
        Span<char> titleStack = stackalloc char[ControlsText.StackChars];
        var titleChars = ControlsText.Visible(title.Span, titleStack, out var rented);
        title.Recycle();
        var shown = BeginModal(id, ref open, titleChars, size, DialogWidthInRows, true);
        ControlsText.Release(rented);
        return shown;
    }

    /// <summary>Closes the content of a <see cref="Dialog"/> that returned true, measuring it for the next frame's card.</summary>
    public static void EndDialog()
    {
        if (dialogDepth == 0)
        {
            return;
        }

        dialogDepth--;
        ref var frame = ref DialogFrames[dialogDepth];
        ref var slot = ref DialogSlots[frame.Slot];
        var content = ImGuiP.GetCurrentWindowRead();
        slot.ContentHeight = MathF.Max(1f, content.DC.CursorMaxPos.Y - content.DC.CursorStartPos.Y);
        slot.Measured = true;
        ImGui.EndChild();
        if (frame.Animating)
        {
            TransformDialog(frame.Card, frame.CardStart, frame.Center, frame.Scale, frame.Opacity);
            TransformDialog(frame.Content, 0, frame.Center, frame.Scale, frame.Opacity);
        }

        if (frame.Suspended)
        {
            frame.Suspend.Dispose();
        }

        frame = default;
        ImGui.EndPopup();
    }

    /// <summary>
    /// A modal alert laid out by itself: <paramref name="title"/> and <paramref name="message"/> over a row of two
    /// equal buttons, <paramref name="cancel"/> (<see cref="GwStrings.Cancel"/>, "Cancel" until a plugin sets it, when
    /// empty) and <paramref name="confirm"/> (<see cref="GwStrings.Confirm"/>, "OK", when empty).
    /// The confirm button is <see cref="ButtonStyle.Prominent"/>, or <see cref="ButtonStyle.Destructive"/> when
    /// <paramref name="destructive"/>, and the keyboard starts on it, or on cancel for a destructive alert. Unlike a
    /// dialog it closes only through its buttons: Escape and the scrim do nothing. Like a dialog, it waits while another
    /// dialog or alert is open beside it and opens above one whose content draws it. Returns
    /// <see cref="DialogResult.None"/> while it is open or closed, and <see cref="DialogResult.Confirmed"/> or
    /// <see cref="DialogResult.Cancelled"/> on the frame a button closes it, clearing <paramref name="open"/>.
    /// </summary>
    public static DialogResult Alert(ImU8String id, ref bool open, ImU8String title, ImU8String message, ImU8String confirm = default, ImU8String cancel = default, bool destructive = false)
    {
        Span<char> titleStack = stackalloc char[ControlsText.StackChars];
        var titleChars = ControlsText.Visible(title.Span, titleStack, out var titleRented);
        title.Recycle();
        Span<char> messageStack = stackalloc char[ContentChars.StackLength];
        using var messageChars = new ContentChars(message.Span, messageStack);
        message.Recycle();
        var shown = BeginModal(id, ref open, titleChars, default, AlertWidthInRows, false);
        ControlsText.Release(titleRented);
        if (!shown)
        {
            confirm.Recycle();
            cancel.Recycle();
            return DialogResult.None;
        }

        var result = DrawAlertContent(messageChars.Span, confirm, cancel, destructive);
        if (result != DialogResult.None)
        {
            open = false;
            ImGui.CloseCurrentPopup();
        }

        EndDialog();
        return result;
    }

    /// <summary>The scrim behind dialogs and coach marks: the Look's <c>ShadowColor</c> at twice its opacity, at most 0.6, so it dims more on the dark Looks than on the light ones.</summary>
    internal static Color ScrimColor(Look look) =>
        look.ShadowColor.WithAlpha(MathF.Min(ScrimMaxAlpha, look.ShadowColor.A * ScrimShadowMultiple));

    private static DialogResult DrawAlertContent(ReadOnlySpan<char> message, ImU8String confirm, ImU8String cancel, bool destructive)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var width = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        if (!message.IsEmpty)
        {
            var origin = ImGui.GetCursorScreenPos();
            var lineHeight = TextPaint.LineHeight(TextRole.Body, look, scale);
            var height = TextPaint.DrawWrapped(ImGui.GetWindowDrawList(), Rect.FromSize(origin, new Vector2(width, lineHeight)), message, TextRole.Body, look.SecondaryLabel, look, scale);
            ImGui.Dummy(new Vector2(width, height + Px(look.SpaceMedium)));
        }

        var gap = Px(look.SpaceSmall);
        var buttonWidth = MathF.Max(1f, (width - gap) * 0.5f) / scale;
        bool cancelled;
        if (cancel.IsEmpty)
        {
            cancel.Recycle();
            cancelled = Button(GwStrings.CancelUtf8, ButtonStyle.Default, ButtonSize.Regular, default, buttonWidth);
        }
        else
        {
            cancelled = Button(cancel, ButtonStyle.Default, ButtonSize.Regular, default, buttonWidth);
        }

        if (destructive)
        {
            ImGui.SetItemDefaultFocus();
        }

        ImGui.SameLine(0f, gap);
        var style = destructive ? ButtonStyle.Destructive : ButtonStyle.Prominent;
        bool confirmed;
        if (confirm.IsEmpty)
        {
            confirm.Recycle();
            confirmed = Button(GwStrings.ConfirmUtf8, style, ButtonSize.Regular, default, buttonWidth);
        }
        else
        {
            confirmed = Button(confirm, style, ButtonSize.Regular, default, buttonWidth);
        }

        if (!destructive)
        {
            ImGui.SetItemDefaultFocus();
        }

        if (confirmed)
        {
            return DialogResult.Confirmed;
        }

        return cancelled ? DialogResult.Cancelled : DialogResult.None;
    }

    private static bool BeginModal(ImU8String id, ref bool open, ReadOnlySpan<char> title, Vector2 size, float widthInRows, bool dismissable)
    {
        var popupId = ImGui.GetID(id);
        var isOpen = ImGuiP.IsPopupOpen(popupId, ImGuiPopupFlags.None);
        if (!open && !isOpen)
        {
            return false;
        }

        if (dialogDepth >= MaxDialogDepth)
        {
            return false;
        }

        if (open && !isOpen && AnotherDialogShowsHere(popupId))
        {
            return false;
        }

        var slotIndex = DialogSlotFor(popupId);
        ref var slot = ref DialogSlots[slotIndex];
        var opening = open && !isOpen;
        if (opening)
        {
            ImGuiP.OpenPopupEx(popupId, ImGuiPopupFlags.None);
            slot.Appear.Snap(0f);
            slot.Measured = false;
        }

        var viewport = ImGui.GetMainViewport();
        var screen = Rect.FromSize(viewport.Pos, viewport.Size);
        ImGui.SetNextWindowPos(screen.Min, ImGuiCond.Always);
        ImGui.SetNextWindowSize(screen.Size, ImGuiCond.Always);
        PushModalStyle();
        var began = ImGuiP.BeginPopupEx(popupId, ModalFlags);
        PopModalStyle();
        if (!began)
        {
            open = false;
            return false;
        }

        // ImGui dims behind a modal at render time with the global style's colour; the Look's scrim replaces it.
        ImGui.GetCurrentContext().DimBgRatio = 0f;
        var card = DialogCard(screen, title, size, widthInRows, slot.ContentHeight, out var contentHeight, out var scrolls);
        // The Escape or the click that closed a dialog before this one opened in its place is not this one's to take.
        if (!open || (dismissable && !opening && DismissRequested(card)))
        {
            open = false;
            ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
            return false;
        }

        OpenDialogContent(slotIndex, screen, card, title, contentHeight, scrolls);
        return true;
    }

    private static Rect DialogCard(Rect screen, ReadOnlySpan<char> title, Vector2 size, float widthInRows, float measured, out float contentHeight, out bool scrolls)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var margin = Px(look.SpaceLarge);
        var padding = Px(look.SpaceLarge);
        var width = size.X > 0f ? Px(size.X) : Px(look.RowHeight * widthInRows);
        width = MathF.Max(2f * padding + 1f, MathF.Min(width, screen.Width - 2f * margin));
        var titleHeight = TitleHeight(title, width - 2f * padding);
        var room = MathF.Max(1f, screen.Height - 2f * margin - 2f * padding - titleHeight);
        var wanted = size.Y > 0f ? Px(size.Y) - 2f * padding - titleHeight : measured;
        contentHeight = Math.Clamp(wanted, 1f, room);
        scrolls = size.Y > 0f || wanted > room;
        var cardSize = new Vector2(width, 2f * padding + titleHeight + contentHeight);
        var min = new Vector2(MathF.Round(screen.Center.X - cardSize.X * 0.5f), MathF.Round(screen.Center.Y - cardSize.Y * 0.5f));
        return Rect.FromSize(min, cardSize);
    }

    private static float TitleHeight(ReadOnlySpan<char> title, float width)
    {
        if (title.IsEmpty)
        {
            return 0f;
        }

        var look = Frame.Look;
        return TextPaint.MeasureWrapped(title, TextRole.Headline, look, Frame.Scale, MathF.Max(1f, width), 0).Y + Px(look.SpaceMedium);
    }

    private static bool DismissRequested(Rect card)
    {
        var focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.ChildWindows);
        if (focused && ImGui.GetCurrentContext().ActiveId == 0 && ImGui.IsKeyPressed(ImGuiKey.Escape, false))
        {
            return true;
        }

        return ImGui.IsWindowHovered() && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !card.Contains(ImGui.GetMousePos());
    }

    private static void OpenDialogContent(int slotIndex, Rect screen, Rect card, ReadOnlySpan<char> title, float contentHeight, bool scrolls)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        ref var slot = ref DialogSlots[slotIndex];
        Drive(ref slot.Appear, 1f, look.Spring);
        var appear = Math.Clamp(slot.Appear.Current, 0f, 1f);
        var opacity = slot.Measured ? appear : 0f;
        var cardScale = DialogAppearScale + (1f - DialogAppearScale) * appear;
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(screen.Min, screen.Max, ScrimColor(look).MultiplyAlpha(appear).ToAbgr());
        var shown = card.Scaled(cardScale);
        var radius = Corners.All(Px(look.RadiusLarge) * cardScale);
        Paint.Shadow(drawList, shown, radius, look.CornerStyle, look.ShadowColor.MultiplyAlpha(opacity), Px(look.SpaceLarge), new Vector2(0f, Px(look.SpaceExtraSmall)));
        Paint.Material(drawList, shown, radius, look.CornerStyle, in look.PanelMaterial, look, Frame.Glass, scale, opacity);
        Paint.Stroke(drawList, shown, radius, look.CornerStyle, look.PanelBorder.MultiplyAlpha(opacity), Px(look.PanelBorderWidth));
        var padding = Px(look.SpaceLarge);
        var inner = card.Inset(padding);
        var cardStart = drawList.VtxBuffer.Size;
        if (!title.IsEmpty)
        {
            var lineHeight = TextPaint.LineHeight(TextRole.Headline, look, scale);
            TextPaint.DrawWrapped(drawList, Rect.FromSize(inner.Min, new Vector2(inner.Width, lineHeight)), title, TextRole.Headline, look.Label, look, scale);
        }

        ref var frame = ref DialogFrames[dialogDepth];
        frame.Slot = slotIndex;
        frame.Card = drawList;
        frame.CardStart = cardStart;
        frame.Center = card.Center;
        frame.Scale = cardScale;
        frame.Opacity = opacity;
        frame.Animating = !slot.Measured || appear < DialogSettled;
        frame.Suspended = frame.Animating && Frame.Glass is not null;
        if (frame.Suspended)
        {
            frame.Suspend = Frame.Glass!.Suspend();
        }

        dialogDepth++;
        ImGui.SetCursorScreenPos(new Vector2(inner.X, inner.Max.Y - contentHeight));
        PushListStyle(look);
        ImGui.BeginChild("##gw-dialog"u8, new Vector2(inner.Width, contentHeight), false, scrolls ? DialogContentFlags : FittedContentFlags);
        PopListStyle();
        DialogFrames[dialogDepth - 1].Content = ImGui.GetWindowDrawList();
    }

    private static void TransformDialog(ImDrawListPtr drawList, int firstVertex, Vector2 center, float scale, float opacity)
    {
        ref var vertices = ref drawList.VtxBuffer;
        for (var index = Math.Max(0, firstVertex); index < vertices.Size; index++)
        {
            ref var vertex = ref vertices.Ref(index);
            vertex.Pos = center + (vertex.Pos - center) * scale;
            var alpha = (uint)MathF.Round((vertex.Col >> VertexAlphaShift) * Math.Clamp(opacity, 0f, 1f));
            vertex.Col = (vertex.Col & VertexColorMask) | (alpha << VertexAlphaShift);
        }
    }

    // Opening a popup where another is open at the same level of ImGui's popup stack replaces it, so two dialogs drawn
    // side by side with their bools set would replace each other every frame and neither would ever show. ImGui's
    // IsPopupOpen(id) answers for the current level only, so this asks whether another dialog's popup holds it.
    private static bool AnotherDialogShowsHere(uint popupId)
    {
        for (var index = 0; index < MaxDialogs; index++)
        {
            var id = DialogSlots[index].Id;
            if (id != 0 && id != popupId && ImGuiP.IsPopupOpen(id, ImGuiPopupFlags.None))
            {
                return true;
            }
        }

        return false;
    }

    private static int DialogSlotFor(uint id)
    {
        var oldest = 0;
        for (var index = 0; index < MaxDialogs; index++)
        {
            if (DialogSlots[index].Id == id)
            {
                DialogSlots[index].LastFrame = Frame.FrameIndex;
                return index;
            }

            if (DialogSlots[index].LastFrame < DialogSlots[oldest].LastFrame)
            {
                oldest = index;
            }
        }

        DialogSlots[oldest] = new DialogSlot { Id = id, LastFrame = Frame.FrameIndex };
        return oldest;
    }

    private static void PushModalStyle()
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
    }

    private static void PopModalStyle() => ImGui.PopStyleVar(ModalStyleVars);

    private struct DialogSlot
    {
        public uint Id;
        public SpringValue Appear;
        public float ContentHeight;
        public bool Measured;
        public int LastFrame;
    }

    private struct DialogFrame
    {
        public int Slot;
        public ImDrawListPtr Card;
        public int CardStart;
        public ImDrawListPtr Content;
        public Vector2 Center;
        public float Scale;
        public float Opacity;
        public bool Animating;
        public bool Suspended;
        public GlassSuspendScope Suspend;
    }
}
