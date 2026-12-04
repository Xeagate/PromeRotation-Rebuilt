using System;
using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Components;
using Glasswork.Forms;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const int MaxTours = 16;
    private const int CoachStyleVars = 2;
    private const int CoachCountChars = 128;
    private const uint FnvOffset = 2166136261u;
    private const uint FnvPrime = 16777619u;
    private const ImGuiWindowFlags CoachCaptureFlags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove |
                                                       ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoFocusOnAppearing |
                                                       ImGuiWindowFlags.NoDocking;

    private static readonly CoachTour[] CoachTours = new CoachTour[MaxTours];
    private static uint coachShownTour;
    private static int coachShownStep = -1;
    private static int coachShownFrame = -1;

    private enum CoachAction
    {
        None,
        Back,
        Next,
        Skip,
    }

    private static ReadOnlySpan<byte> CoachCaptureName => "##glasswork.coachmarks"u8;

    /// <summary>
    /// A coach mark for the item drawn just before it: step <paramref name="step"/> (from 0) of the tour
    /// <paramref name="id"/>, which has <paramref name="stepCount"/> steps. While this step is the tour's current one, it
    /// dims the main viewport on the foreground draw list with a rounded cut-out around the item ringed in the accent,
    /// and draws a callout card on the <paramref name="placement"/> side (flipped and slid to stay on screen) with
    /// <paramref name="title"/>, <paramref name="text"/>, "2 of 3", Skip, Back, and Next (Done on the last step), the
    /// counter and the buttons from <see cref="GwStrings"/> (<see cref="GwStrings.StepOfCount"/>,
    /// <see cref="GwStrings.Skip"/>, <see cref="GwStrings.Back"/>, <see cref="GwStrings.Next"/>, <see cref="GwStrings.Done"/>). A
    /// transparent window over the viewport takes the pointer meanwhile, so a click lands on the callout and nowhere
    /// else; Escape skips, Enter and the right arrow go on, the left arrow goes back. Next and Back move the tour, Done
    /// and Skip end it, and <see cref="ResetCoachMarks"/> starts it again from the first step. A tour is keyed by the
    /// text of <paramref name="id"/> alone, whatever the id stack, and starts at step 0 the first time one of its marks
    /// is drawn; nothing is saved, so a plugin that shows a tour once records that in its own configuration. Returns
    /// true while this step shows.
    /// </summary>
    public static bool CoachMark(ImU8String id, ImU8String title, ImU8String text, int step, int stepCount, CoachMarkPlacement placement = CoachMarkPlacement.Below)
    {
        var target = new Rect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var key = TourKey(id.Span);
        id.Recycle();
        var tourIndex = TourFor(key);
        ref var tour = ref CoachTours[tourIndex];
        var otherStepShown = coachShownTour == key && coachShownFrame == Frame.FrameIndex && coachShownStep != step;
        if (tour.Ended || tour.Step != step || step < 0 || step >= stepCount || otherStepShown)
        {
            title.Recycle();
            text.Recycle();
            return false;
        }

        Span<char> titleStack = stackalloc char[ControlsText.StackChars];
        var titleChars = ControlsText.Visible(title.Span, titleStack, out var titleRented);
        title.Recycle();
        Span<char> textStack = stackalloc char[ContentChars.StackLength];
        using var textChars = new ContentChars(text.Span, textStack);
        text.Recycle();
        var appeared = coachShownTour != key || coachShownStep != step || coachShownFrame < Frame.FrameIndex - 1;
        coachShownTour = key;
        coachShownStep = step;
        coachShownFrame = Frame.FrameIndex;
        var action = DrawCoachMark(target, titleChars, textChars.Span, step, stepCount, placement, appeared);
        ControlsText.Release(titleRented);
        switch (action)
        {
            case CoachAction.Next when step + 1 >= stepCount:
            case CoachAction.Skip:
                tour.Ended = true;
                break;
            case CoachAction.Next:
                tour.Step = step + 1;
                break;
            case CoachAction.Back:
                tour.Step = Math.Max(0, step - 1);
                break;
        }

        return true;
    }

    /// <summary>Starts the tour <paramref name="id"/> again from its first step, ended or not.</summary>
    public static void ResetCoachMarks(ImU8String id)
    {
        var key = TourKey(id.Span);
        id.Recycle();
        ref var tour = ref CoachTours[TourFor(key)];
        tour.Step = 0;
        tour.Ended = false;
    }

    /// <summary>The step the tour keyed by <paramref name="id"/> is on, or -1 once it ended.</summary>
    internal static int CoachStep(ReadOnlySpan<byte> id)
    {
        ref var tour = ref CoachTours[TourFor(TourKey(id))];
        return tour.Ended ? -1 : tour.Step;
    }

    private static CoachAction DrawCoachMark(Rect target, ReadOnlySpan<char> title, ReadOnlySpan<char> text, int step, int stepCount, CoachMarkPlacement placement, bool appeared)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var viewport = ImGui.GetMainViewport();
        var screen = Rect.FromSize(viewport.Pos, viewport.Size);
        var captureHovered = CaptureCoachInput(screen, appeared);
        var drawList = ImGui.GetForegroundDrawList();
        var inflate = Px(look.SpaceSmall);
        var spot = target.Inflate(inflate).Intersect(screen);
        var spotRadius = Corners.All(MathF.Min(Px(look.RadiusMedium) + inflate, MathF.Min(spot.Width, spot.Height) * 0.5f));
        DrawSpotlightScrim(drawList, screen, spot, spotRadius, ScrimColor(look), look.CornerStyle);
        Paint.Stroke(drawList, spot, spotRadius, look.CornerStyle, look.Accent, Px(look.FocusRingThickness));
        var padding = Px(look.SpaceLarge);
        var width = MathF.Min(Px(look.TooltipMaxWidth), screen.Width - 2f * padding);
        var inner = MathF.Max(1f, width - 2f * padding);
        var titleHeight = title.IsEmpty ? 0f : TextPaint.MeasureWrapped(title, TextRole.Headline, look, scale, inner, 0).Y + Px(look.SpaceExtraSmall);
        var textHeight = text.IsEmpty ? 0f : TextPaint.MeasureWrapped(text, TextRole.Subheadline, look, scale, inner, 0).Y;
        var buttonHeight = Px(look.ControlHeightSmall);
        var size = new Vector2(width, 2f * padding + titleHeight + textHeight + Px(look.SpaceMedium) + buttonHeight);
        var placed = CalloutPlacement.Place(spot.IsEmpty ? target : spot, size, EdgeFor(placement), Px(look.SpaceMedium), padding, screen, out _);
        var card = Rect.FromSize(new Vector2(MathF.Round(placed.X), MathF.Round(placed.Y)), size);
        DrawCoachCard(drawList, look, card);
        var content = card.Inset(padding);
        if (!title.IsEmpty)
        {
            TextPaint.DrawWrapped(drawList, Rect.FromSize(content.Min, new Vector2(inner, titleHeight)), title, TextRole.Headline, look.Label, look, scale);
        }

        if (!text.IsEmpty)
        {
            TextPaint.DrawWrapped(drawList, Rect.FromSize(new Vector2(content.X, content.Y + titleHeight), new Vector2(inner, textHeight)), text, TextRole.Subheadline, look.SecondaryLabel, look, scale);
        }

        var row = new Rect(new Vector2(content.X, content.Max.Y - buttonHeight), content.Max);
        var action = DrawCoachFooter(drawList, look, row, step, stepCount, captureHovered);
        return action != CoachAction.None ? action : CoachKeys(step);
    }

    private static bool CaptureCoachInput(Rect screen, bool appeared)
    {
        var lastItem = ImGui.GetCurrentContext().LastItemData;
        ImGui.SetNextWindowPos(screen.Min, ImGuiCond.Always);
        ImGui.SetNextWindowSize(screen.Size, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.Begin(CoachCaptureName, CoachCaptureFlags);
        ImGui.PopStyleVar(CoachStyleVars);
        var window = ImGuiP.GetCurrentWindow();
        ImGuiP.BringWindowToDisplayFront(window);
        if (appeared)
        {
            ImGuiP.FocusWindow(window);
        }

        var hovered = ImGui.IsWindowHovered();
        ImGui.End();
        ImGuiP.SetLastItemData(lastItem.ID, lastItem.InFlags, lastItem.StatusFlags, lastItem.Rect);
        return hovered;
    }

    // Four rects around the spotlight and, at each rounded corner, a fan from the bounding corner over the outline's
    // arc. Anti-aliased fills would fringe every shared edge into a visible seam, so the dim is drawn aliased and the
    // accent ring stroked over the cut-out's edge afterwards smooths it.
    private static void DrawSpotlightScrim(ImDrawListPtr drawList, Rect screen, Rect spot, Corners radius, Color scrim, CornerStyle style)
    {
        var color = scrim.ToAbgr();
        if (spot.IsEmpty)
        {
            drawList.AddRectFilled(screen.Min, screen.Max, color);
            return;
        }

        var flags = drawList.Flags;
        drawList.Flags = flags & ~ImDrawListFlags.AntiAliasedFill;
        drawList.AddRectFilled(screen.Min, new Vector2(screen.Max.X, spot.Y), color);
        drawList.AddRectFilled(new Vector2(screen.X, spot.Max.Y), screen.Max, color);
        drawList.AddRectFilled(new Vector2(screen.X, spot.Y), new Vector2(spot.X, spot.Max.Y), color);
        drawList.AddRectFilled(new Vector2(spot.Max.X, spot.Y), new Vector2(screen.Max.X, spot.Max.Y), color);
        Span<Vector2> outline = stackalloc Vector2[Paint.MaxOutlinePoints];
        var count = Paint.Outline(outline, spot, radius, style);
        for (var index = 0; index < count; index++)
        {
            var from = outline[index];
            var to = outline[(index + 1) % count];
            drawList.AddTriangleFilled(NearestCorner(spot, (from + to) * 0.5f), from, to, color);
        }

        drawList.Flags = flags;
    }

    private static Vector2 NearestCorner(Rect rect, Vector2 point) =>
        new(point.X - rect.X < rect.Max.X - point.X ? rect.X : rect.Max.X, point.Y - rect.Y < rect.Max.Y - point.Y ? rect.Y : rect.Max.Y);

    private static void DrawCoachCard(ImDrawListPtr drawList, Look look, Rect card)
    {
        var radius = Corners.All(Px(look.RadiusLarge));
        Paint.Shadow(drawList, card, radius, look.CornerStyle, look.ShadowColor, Px(look.SpaceLarge), new Vector2(0f, Px(look.SpaceExtraSmall)));
        Paint.Fill(drawList, card, radius, look.CornerStyle, Accessible.Surface(look, look.SecondaryBackground));
        Paint.Stroke(drawList, card, radius, look.CornerStyle, look.PanelBorder, Px(look.PanelBorderWidth));
        ContrastBorder(drawList, card, radius, look.CornerStyle, false);
    }

    private static CoachAction DrawCoachFooter(ImDrawListPtr drawList, Look look, Rect row, int step, int stepCount, bool captureHovered)
    {
        var scale = Frame.Scale;
        Span<char> count = stackalloc char[CoachCountChars];
        var countLength = GwStrings.FormatStepOfCount(step + 1, stepCount, count);
        TextPaint.DrawInBox(drawList, row, count[..countLength], TextRole.Footnote, look.SecondaryLabel, look, scale, TextAlign.Start, TextTruncation.None);
        var pointer = ImGui.GetMousePos();
        var clicked = captureHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left);
        var gap = Px(look.SpaceSmall);
        var right = row.Max.X;
        var last = step + 1 >= stepCount;
        var action = CoachAction.None;
        if (CoachButton(drawList, look, row, ref right, last ? GwStrings.Done : GwStrings.Next, ButtonStyle.Prominent, pointer, captureHovered) && clicked)
        {
            action = CoachAction.Next;
        }

        right -= gap;
        if (step > 0 && CoachButton(drawList, look, row, ref right, GwStrings.Back, ButtonStyle.Default, pointer, captureHovered) && clicked)
        {
            action = CoachAction.Back;
        }

        right -= gap;
        if (!last && CoachButton(drawList, look, row, ref right, GwStrings.Skip, ButtonStyle.Plain, pointer, captureHovered) && clicked)
        {
            action = CoachAction.Skip;
        }

        return action;
    }

    private static bool CoachButton(ImDrawListPtr drawList, Look look, Rect row, ref float right, ReadOnlySpan<char> label, ButtonStyle style, Vector2 pointer, bool captureHovered)
    {
        var scale = Frame.Scale;
        var textStyle = new TextStyle(TextRole.Subheadline, FontWeight.Semibold);
        var width = TextPaint.Measure(label, textStyle, look, scale).X + 2f * Px(look.SpaceMedium);
        var rect = new Rect(new Vector2(right - width, row.Y), new Vector2(right, row.Max.Y));
        right = rect.X;
        var hovered = captureHovered && rect.Contains(pointer);
        var shown = hovered ? rect.Scaled(1f + look.HoverLift) : rect;
        var radius = ControlCorners(shown, Corners.All(Px(look.RadiusSmall)));
        var ink = look.Label;
        switch (style)
        {
            case ButtonStyle.Prominent:
                Paint.Fill(drawList, shown, radius, look.CornerStyle, look.Accent);
                ContrastBorder(drawList, shown, radius, look.CornerStyle, false);
                ink = look.OnAccent;
                break;
            case ButtonStyle.Plain:
                Paint.Fill(drawList, shown, radius, look.CornerStyle, look.SecondaryFill.MultiplyAlpha(hovered ? 1f : 0f));
                ink = look.SecondaryLabel;
                break;
            default:
                Paint.Fill(drawList, shown, radius, look.CornerStyle, Accessible.Fill(look));
                ContrastBorder(drawList, shown, radius, look.CornerStyle, false);
                break;
        }

        TextPaint.DrawInBox(drawList, shown, label, textStyle, ink, look, scale, TextAlign.Center, TextTruncation.None);
        return hovered;
    }

    private static CoachAction CoachKeys(int step)
    {
        if (ImGui.GetIO().WantTextInput)
        {
            return CoachAction.None;
        }

        if (ImGui.IsKeyPressed(ImGuiKey.Escape, false))
        {
            return CoachAction.Skip;
        }

        if (ImGui.IsKeyPressed(ImGuiKey.Enter, false) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false) || ImGui.IsKeyPressed(ImGuiKey.RightArrow, false))
        {
            return CoachAction.Next;
        }

        return step > 0 && ImGui.IsKeyPressed(ImGuiKey.LeftArrow, false) ? CoachAction.Back : CoachAction.None;
    }

    private static PopoverEdge EdgeFor(CoachMarkPlacement placement) => placement switch
    {
        CoachMarkPlacement.Above => PopoverEdge.Top,
        CoachMarkPlacement.Leading => PopoverEdge.Leading,
        CoachMarkPlacement.Trailing => PopoverEdge.Trailing,
        _ => PopoverEdge.Bottom,
    };

    private static uint TourKey(ReadOnlySpan<byte> id)
    {
        var hash = FnvOffset;
        for (var index = 0; index < id.Length; index++)
        {
            hash = (hash ^ id[index]) * FnvPrime;
        }

        return hash == 0u ? 1u : hash;
    }

    private static int TourFor(uint key)
    {
        var oldest = 0;
        for (var index = 0; index < MaxTours; index++)
        {
            if (CoachTours[index].Key == key)
            {
                CoachTours[index].LastFrame = Frame.FrameIndex;
                return index;
            }

            if (CoachTours[index].LastFrame < CoachTours[oldest].LastFrame)
            {
                oldest = index;
            }
        }

        CoachTours[oldest] = new CoachTour { Key = key, LastFrame = Frame.FrameIndex };
        return oldest;
    }

    private struct CoachTour
    {
        public uint Key;
        public int Step;
        public bool Ended;
        public int LastFrame;
    }
}
