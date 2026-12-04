using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const float StrokeThickness = 2f;
    private const float HairlineThickness = 1f;
    private const uint ArrowKeysMask = (1u << (int)ImGuiDir.Left) | (1u << (int)ImGuiDir.Right);

    private static readonly IdOrdinals TooltipOrdinals = new();
    private static ControlsHoverTimer tooltipTimer;
    private static bool committed;
    private static int committedFrame = -1;
    private static uint keyboardSlider;
    private static bool keyboardSliderEdited;

    /// <summary>
    /// True on the frame the last value control (a toggle, checkbox, slider, stepper or segmented control) finished an
    /// edit: a click released, a drag let go. Read it right after the control and save settings there.
    /// </summary>
    public static bool Committed => committed && committedFrame == ImGui.GetFrameCount();

    /// <summary>
    /// A button that behaves like <c>ImGui.Button</c>: one item at the cursor, true on the frame it is released inside or
    /// activated from the keyboard. It is a capsule unless the Look gives it a <see cref="Look.ControlRadius"/>. Its
    /// height comes from the Look's control heights for <paramref name="size"/>,
    /// its fill and ink from <paramref name="style"/> (with <paramref name="tint"/> replacing the accent), and it dips
    /// while pressed and lifts while hovered. <paramref name="icon"/> is a glyph from the icon font drawn before the
    /// label. A positive <paramref name="width"/> in logical units fixes the width and truncates the label with an
    /// ellipsis. Text after "##" is part of the id and never drawn, as in ImGui.
    /// </summary>
    public static bool Button(ImU8String label, ButtonStyle style = ButtonStyle.Default, ButtonSize size = ButtonSize.Regular, ReadOnlySpan<char> icon = default, float width = 0f, Color? tint = null)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        Span<char> stack = stackalloc char[ControlsText.StackChars];
        var text = ControlsText.Visible(label.Span, stack, out var rented);
        var textStyle = ControlsStyle.LabelStyle(size);
        var height = Px(ControlsStyle.Height(look, size));
        var gap = Px(look.SpaceSmall);
        var labelWidth = text.IsEmpty ? 0f : TextPaint.Measure(text, textStyle, look, scale).X;
        var iconWidth = icon.IsEmpty ? 0f : TextPaint.Measure(icon, TextRole.Icon, look, scale).X;
        var layout = ControlsLayout.Button(width > 0f ? Px(width) : 0f, height, Px(ControlsStyle.PaddingX(look, size)), iconWidth, gap, labelWidth);
        var item = Reserve(label, new Vector2(layout.Width, height));
        ref var motion = ref MotionFor(item.Id);
        var rect = item.Rect.Scaled(Lift(ref motion, in item, look.PressScaleControl));
        var radius = PillCorners(rect);
        var accent = tint ?? look.Accent;
        var drawList = ImGui.GetWindowDrawList();
        DrawButtonBackground(drawList, rect, radius, style, accent, motion.Hover.Current, in item);
        var ink = Dimmed(ButtonInk(style, accent, tint.HasValue), item.Disabled);
        DrawButtonContent(drawList, rect, icon, iconWidth, text, layout.LabelWidth, gap, textStyle, ink);
        FocusRing(drawList, in item, radius, look.CornerStyle);
        ControlsText.Release(rented);
        return Activated(in item);
    }

    /// <summary>
    /// A round button (a rounded square under a Look's <see cref="Look.ControlRadius"/>) holding one glyph from the icon
    /// font, as big as the Look's control height for <paramref name="size"/>, with a <paramref name="tooltip"/> that appears after the Look's delay. The glyph draws in <paramref name="tint"/>,
    /// or in the style's ink when that is null. The glyph is the id, so two with the same glyph in one window need
    /// <c>ImGui.PushID</c>. True on release, like <see cref="Button"/>.
    /// </summary>
    public static bool IconButton(ReadOnlySpan<char> glyph, ButtonStyle style = ButtonStyle.Glass, ButtonSize size = ButtonSize.Regular, ImU8String tooltip = default, Color? tint = null)
    {
        var look = Frame.Look;
        var diameter = Px(ControlsStyle.Height(look, size));
        ImU8String id = glyph.IsEmpty ? "##gw.icon"u8 : glyph;
        var item = Reserve(id, new Vector2(diameter, diameter));
        ref var motion = ref MotionFor(item.Id);
        var rect = item.Rect.Scaled(Lift(ref motion, in item, look.PressScaleControl));
        var radius = PillCorners(rect);
        var drawList = ImGui.GetWindowDrawList();
        DrawButtonBackground(drawList, rect, radius, style, look.Accent, motion.Hover.Current, in item);
        var ink = Dimmed(tint ?? ButtonInk(style, look.Accent, false), item.Disabled);
        TextPaint.Icon(drawList, rect.Center, glyph, IconSize(look), ink, look);
        FocusRing(drawList, in item, radius, look.CornerStyle);
        var activated = Activated(in item);
        if (!tooltip.IsEmpty)
        {
            Tooltip(tooltip);
        }

        return activated;
    }

    /// <summary>
    /// A switch with its label to the right; the whole row is the hit area. The knob springs between the ends of the
    /// track on the Look's fast spring while the track blends from <c>ToggleOff</c> to <c>ToggleOn</c>. Returns true on the
    /// frame the value flips, when <see cref="Committed"/> is true as well.
    /// </summary>
    public static bool Toggle(ref bool value, ImU8String label = default)
    {
        var look = Frame.Look;
        Span<char> stack = stackalloc char[ControlsText.StackChars];
        var text = ControlsText.Visible(label.Span, stack, out var rented);
        var trackSize = look.SwitchSize * Frame.Scale;
        var changed = BoolItem(ref value, label, "##gw.toggle"u8, trackSize, LabelWidth(text), out var item);
        ref var motion = ref ValueMotionFor(item.Id, value ? 1f : 0f);
        Drive(ref motion.Value, value ? 1f : 0f, look.FastSpring);
        var track = Rect.FromSize(item.Rect.Min, trackSize).Scaled(Lift(ref motion, in item, look.PressScaleControl));
        var on = motion.Value.Current;
        var radius = PillCorners(track);
        var drawList = ImGui.GetWindowDrawList();
        Paint.Fill(drawList, track, radius, look.CornerStyle, Dimmed(Color.Lerp(look.ToggleOff, look.ToggleOn, on), item.Disabled));
        ContrastBorder(drawList, track, radius, look.CornerStyle, item.Disabled);
        var inset = Px(look.SwitchKnobInset);
        var knobRadius = track.Height * 0.5f - inset;
        var knobStart = track.X + inset + knobRadius;
        var knobEnd = track.Max.X - inset - knobRadius;
        var knobCenter = new Vector2(knobStart + (knobEnd - knobStart) * on, track.Center.Y);
        if (PillShaped())
        {
            DrawKnob(drawList, knobCenter, knobRadius, item.Disabled);
        }
        else
        {
            var knob = Rect.FromCenter(knobCenter, new Vector2(knobRadius * 2f, knobRadius * 2f));
            DrawKnob(drawList, knob, ControlsLayout.Concentric(radius, inset, knob.Size), item.Disabled);
        }

        DrawTrailingLabel(drawList, RowLabelBox(in item, trackSize.X), text, item.Disabled);
        FocusRing(drawList, in item, radius, look.CornerStyle);
        ControlsText.Release(rented);
        return changed;
    }

    /// <summary>
    /// A rounded box that fills with the accent and draws a check mark when on, with its label to the right; the whole
    /// row is the hit area. Returns true on the frame the value flips, when <see cref="Committed"/> is true as well.
    /// </summary>
    public static bool Checkbox(ref bool value, ImU8String label)
    {
        var look = Frame.Look;
        Span<char> stack = stackalloc char[ControlsText.StackChars];
        var text = ControlsText.Visible(label.Span, stack, out var rented);
        var boxSize = Px(look.ControlHeightSmall);
        var changed = BoolItem(ref value, label, "##gw.checkbox"u8, new Vector2(boxSize, boxSize), LabelWidth(text), out var item);
        ref var motion = ref ValueMotionFor(item.Id, value ? 1f : 0f);
        Drive(ref motion.Value, value ? 1f : 0f, look.FastSpring);
        var box = Rect.FromSize(item.Rect.Min, new Vector2(boxSize, boxSize)).Scaled(Lift(ref motion, in item, look.PressScaleControl));
        var on = motion.Value.Current;
        var radius = Corners.All(Px(look.RadiusSmall));
        var drawList = ImGui.GetWindowDrawList();
        Paint.Fill(drawList, box, radius, look.CornerStyle, Dimmed(Color.Lerp(Accessible.Fill(look), look.Accent, on), item.Disabled));
        ContrastBorder(drawList, box, radius, look.CornerStyle, item.Disabled);
        DrawCheckmark(drawList, box, Dimmed(look.OnAccent.MultiplyAlpha(on), item.Disabled));
        DrawTrailingLabel(drawList, RowLabelBox(in item, boxSize), text, item.Disabled);
        FocusRing(drawList, in item, radius, look.CornerStyle);
        ControlsText.Release(rented);
        return changed;
    }

    /// <summary>
    /// A slider: a thin track filled to a round thumb, a readout, then the label. The track and the readout take the
    /// item width when the caller set one with <c>SetNextItemWidth</c> or <c>PushItemWidth</c> and the available width
    /// otherwise, with the label outside it, as ImGui lays out its own sliders; only the track is the hit area. Pressing anywhere on
    /// the track moves the thumb there and dragging follows the pointer. A positive <paramref name="step"/> snaps the
    /// value to multiples of it from <paramref name="min"/>. The readout uses <paramref name="format"/> as a .NET numeric
    /// format, or two decimals (none when the step is whole). With the keyboard, Space or Enter on the focused slider
    /// starts an edit in which the left and right arrows move the value by the step (a hundredth of the range without
    /// one) and Space, Enter, Escape or a click ends it. Returns true on every frame the value changes;
    /// <see cref="Committed"/> is true on the frame the drag or the keyboard edit ends.
    /// </summary>
    public static bool Slider(ref float value, float min, float max, ImU8String label = default, float step = 0f, ReadOnlySpan<char> format = default)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        Span<char> stack = stackalloc char[ControlsText.StackChars];
        var text = ControlsText.Visible(label.Span, stack, out var rented);
        Span<char> readout = stackalloc char[ControlsText.ReadoutChars];
        var shown = readout[..ControlsText.FormatReadout(value, step, format, readout)];
        var readoutWidth = ReadoutColumn(shown, min, max, step, format);
        var thumb = Px(look.SliderThumbSize);
        var gap = Px(look.SpaceSmall);
        var labelWidth = LabelWidth(text);
        var labelPart = labelWidth > 0f ? gap + labelWidth : 0f;
        var width = ItemWidth(ImGui.GetContentRegionAvail().X - labelPart);
        var trackWidth = MathF.Max(thumb, width - gap - readoutWidth);
        var trailing = gap + readoutWidth + labelPart;
        var anonymous = PushAnonymousId(label);
        var item = ReserveTrailing(IdFor(label, "##gw.slider"u8), new Vector2(trackWidth, thumb), trailing);
        PopAnonymousId(anonymous);
        var changed = false;
        if (TrackKeyboardSlider(in item, out var keyboardEnded))
        {
            var direction = ArrowDirection();
            if (direction != 0)
            {
                changed = Commit(ref value, ControlsMath.SliderNudge(value, min, max, step, direction), item.Id);
                keyboardSliderEdited |= changed;
            }

            MarkCommitted(false);
        }
        else if (keyboardEnded)
        {
            EndKeyboardSlider(in item);
        }
        else
        {
            if (MouseHeld(in item))
            {
                var fraction = ControlsMath.FractionAt(item.Rect.X, item.Rect.Max.X, thumb, ImGui.GetIO().MousePos.X);
                changed = Commit(ref value, ControlsMath.SliderSnap(ControlsMath.SliderValue(fraction, min, max), min, max, step), item.Id);
            }

            Edited();
        }

        ref var motion = ref MotionFor(item.Id);
        var lift = Lift(ref motion, in item, look.PressScaleControl);
        var thumbX = ControlsMath.ThumbCenter(item.Rect.X, item.Rect.Max.X, thumb, ControlsMath.SliderFraction(value, min, max));
        var track = Rect.FromCenter(item.Rect.Center, new Vector2(item.Rect.Width, Px(look.SliderTrackHeight)));
        var radius = PillCorners(track);
        var drawList = ImGui.GetWindowDrawList();
        Paint.Fill(drawList, track, radius, look.CornerStyle, Dimmed(Accessible.SecondaryFill(look), item.Disabled));
        Paint.Fill(drawList, new Rect(track.Min, new Vector2(thumbX, track.Max.Y)), radius, look.CornerStyle, Dimmed(look.Accent, item.Disabled));
        DrawKnob(drawList, new Vector2(thumbX, item.Rect.Center.Y), thumb * 0.5f * lift, item.Disabled);
        var readoutBox = TrailingBox(in item, gap, readoutWidth);
        TextPaint.DrawInBox(drawList, readoutBox, shown, TextRole.Mono, Dimmed(look.SecondaryLabel, item.Disabled), look, scale, TextAlign.End, TextTruncation.None);
        DrawTrailingLabel(drawList, TrailingBox(in item, gap + readoutWidth + gap, labelWidth), text, item.Disabled);
        FocusRing(drawList, in item, PillCorners(item.Rect), look.CornerStyle);
        ControlsText.Release(rented);
        return changed;
    }

    /// <summary>
    /// The slider over whole numbers: the value snaps to multiples of <paramref name="step"/> (at least one) from
    /// <paramref name="min"/>, the readout applies <paramref name="format"/> to the whole number ("0" by default) and
    /// the arrow keys move by the step during a keyboard edit. Returns true on every frame the value changes.
    /// </summary>
    public static bool Slider(ref int value, int min, int max, ImU8String label = default, int step = 1, ReadOnlySpan<char> format = default)
    {
        var floating = (float)value;
        var changed = Slider(ref floating, min, max, label, ControlsMath.WholeStep(step), format);
        value = (int)MathF.Round(floating);
        return changed;
    }

    /// <summary>
    /// A split capsule (with the Look's <see cref="Look.ControlRadius"/> when it has one) whose minus and plus halves
    /// step <paramref name="value"/> by <paramref name="step"/> within <paramref name="min"/> to <paramref name="max"/>,
    /// once on press and then at ImGui's key repeat delay and rate while held, with the label to the right outside the
    /// hit area. A half that cannot move dims. The stepper is two large control heights wide unless the caller set an
    /// item width. Returns true on every frame the value changes;
    /// <see cref="Committed"/> is true on the frame the press ends.
    /// </summary>
    public static bool Stepper(ref int value, int min, int max, int step = 1, ImU8String label = default)
    {
        var look = Frame.Look;
        Span<char> stack = stackalloc char[ControlsText.StackChars];
        var text = ControlsText.Visible(label.Span, stack, out var rented);
        var size = new Vector2(ItemWidth(Px(look.ControlHeightLarge) * 2f), Px(look.ControlHeight));
        var gap = Px(look.SpaceSmall);
        var labelWidth = LabelWidth(text);
        var anonymous = PushAnonymousId(label);
        var item = ReserveTrailing(IdFor(label, "##gw.stepper"u8), size, labelWidth > 0f ? gap + labelWidth : 0f);
        PopAnonymousId(anonymous);
        var io = ImGui.GetIO();
        var half = 0;
        var changed = false;
        if (MouseHeld(in item) && item.Hovered)
        {
            half = ControlsMath.StepperHalf(io.MousePos.X, item.Rect.Center.X);
            var pulses = ControlsMath.RepeatCount(io.MouseDownDurationPrev[0], io.MouseDownDuration[0], io.KeyRepeatDelay, io.KeyRepeatRate);
            changed = Commit(ref value, ControlsMath.StepperApply(value, half * step * pulses, min, max), item.Id);
        }

        Edited();
        ref var motion = ref MotionFor(item.Id);
        var rect = item.Rect.Scaled(Lift(ref motion, in item, look.PressScaleControl));
        var radius = PillCorners(rect);
        var drawList = ImGui.GetWindowDrawList();
        Paint.Fill(drawList, rect, radius, look.CornerStyle, Dimmed(Accessible.Fill(look), item.Disabled));
        DrawStepperHalf(drawList, rect, radius, half);
        ContrastBorder(drawList, rect, radius, look.CornerStyle, item.Disabled);
        var hairline = Hairline();
        var divider = ControlsLayout.CrispLine(rect.Center.X, hairline);
        var insetY = Px(look.SpaceSmall);
        Paint.Hairline(drawList, new Vector2(divider, rect.Y + insetY), new Vector2(divider, rect.Max.Y - insetY), Dimmed(Accessible.Separator(look), item.Disabled), hairline);
        var reach = Px(look.SpaceMedium) * 0.5f;
        var minusInk = Dimmed(ControlsMath.CanDecrease(value, min, max) ? look.Label : look.TertiaryLabel, item.Disabled);
        var plusInk = Dimmed(ControlsMath.CanIncrease(value, min, max) ? look.Label : look.TertiaryLabel, item.Disabled);
        DrawGlyphBars(drawList, new Vector2(rect.X + rect.Width * 0.25f, rect.Center.Y), reach, false, minusInk);
        DrawGlyphBars(drawList, new Vector2(rect.X + rect.Width * 0.75f, rect.Center.Y), reach, true, plusInk);
        DrawTrailingLabel(drawList, TrailingBox(in item, gap, labelWidth), text, item.Disabled);
        FocusRing(drawList, in item, radius, look.CornerStyle);
        ControlsText.Release(rented);
        return changed;
    }

    /// <summary>
    /// Equal cells on one track with a pill that springs to the selected cell on the Look's spring; the label the pill
    /// covers reads in full label ink and semibold, the others in secondary ink. The control takes
    /// <c>ImGui.CalcItemWidth</c> and is identified by its first label inside its own id scope. A click selects the cell
    /// under the pointer and a keyboard activation selects the next one. Returns true on the frame the selection changes.
    /// </summary>
    public static bool Segmented(ref int selected, ReadOnlySpan<string> labels)
    {
        if (labels.IsEmpty)
        {
            return false;
        }

        var look = Frame.Look;
        var count = labels.Length;
        ImGui.PushID("gw.segmented"u8);
        var item = Reserve(labels[0], new Vector2(MathF.Max(ImGui.CalcItemWidth(), 1f), Px(look.ControlHeight)));
        ImGui.PopID();
        var current = Math.Clamp(selected, 0, count - 1);
        var changed = selected != current;
        selected = current;
        var keyboard = KeyboardActivated(in item);
        if (keyboard || item.Clicked)
        {
            var target = ControlsMath.SegmentActivated(current, count, keyboard, ImGui.GetIO().MousePos.X, item.Rect.X, item.Rect.Width / count);
            changed |= Commit(ref selected, target, item.Id);
        }

        Edited();
        ref var motion = ref ValueMotionFor(item.Id, selected);
        Drive(ref motion.Value, selected, look.Spring);
        var rect = item.Rect.Scaled(Lift(ref motion, in item, look.PressScaleControl));
        var radius = PillCorners(rect);
        var drawList = ImGui.GetWindowDrawList();
        DrawControlSurface(drawList, rect, radius, Accessible.SecondaryFill(look), item.Disabled);
        var cellWidth = rect.Width / count;
        var inset = Px(look.SwitchKnobInset);
        var pillLeft = rect.X + inset + motion.Value.Current * cellWidth;
        var pill = new Rect(new Vector2(pillLeft, rect.Y + inset), new Vector2(pillLeft + cellWidth - inset * 2f, rect.Max.Y - inset));
        DrawPill(drawList, pill, InnerCorners(pill, radius, inset), item.Disabled);
        for (var index = 0; index < count; index++)
        {
            var cellLeft = rect.X + index * cellWidth;
            var coverage = ControlsMath.SegmentCoverage(pillLeft, pill.Width, cellLeft, cellWidth);
            var ink = Dimmed(Color.Lerp(look.SecondaryLabel, look.Label, coverage), item.Disabled);
            var style = index == selected ? new TextStyle(TextRole.Subheadline, FontWeight.Semibold) : TextRole.Subheadline;
            var box = new Rect(new Vector2(cellLeft + inset, rect.Y), new Vector2(cellLeft + cellWidth - inset, rect.Max.Y));
            TextPaint.DrawInBox(drawList, box, labels[index].AsSpan(), style, ink, look, Frame.Scale, TextAlign.Center);
        }

        FocusRing(drawList, in item, radius, look.CornerStyle);
        return changed;
    }

    /// <summary>
    /// A thin capsule track (with the Look's <see cref="Look.ControlRadius"/> when it has one, never past half its
    /// height) filled to <paramref name="fraction"/> in the accent or <paramref name="color"/>. A positive
    /// <paramref name="width"/> in logical units sets the width; otherwise the bar takes <c>ImGui.CalcItemWidth</c>. The
    /// bar is stateless: animate the fraction yourself if it should glide.
    /// </summary>
    public static void ProgressBar(float fraction, float width = 0f, Color? color = null)
    {
        var look = Frame.Look;
        var barWidth = MathF.Max(width > 0f ? Px(width) : ImGui.CalcItemWidth(), 1f);
        var rect = Display(new Vector2(barWidth, Px(look.SliderTrackHeight)), out var disabled);
        var radius = PillCorners(rect);
        var drawList = ImGui.GetWindowDrawList();
        Paint.Fill(drawList, rect, radius, look.CornerStyle, Dimmed(Accessible.SecondaryFill(look), disabled));
        var filled = new Rect(rect.Min, new Vector2(rect.X + rect.Width * Math.Clamp(fraction, 0f, 1f), rect.Max.Y));
        Paint.Fill(drawList, filled, radius, look.CornerStyle, Dimmed(color ?? look.Accent, disabled));
    }

    /// <summary>
    /// A ring of <paramref name="size"/> logical units across with an arc from the top sweeping clockwise to
    /// <paramref name="fraction"/>, stroked <paramref name="thickness"/> wide with round caps (the slider track height
    /// when zero) in the accent or <paramref name="color"/> over a quiet full ring. Stateless, like the bar.
    /// </summary>
    public static void ProgressRing(float fraction, float size, float thickness = 0f, Color? color = null)
    {
        var look = Frame.Look;
        var diameter = Px(size > 0f ? size : look.ControlHeight);
        var stroke = MathF.Min(Px(thickness > 0f ? thickness : look.SliderTrackHeight), diameter * 0.5f);
        var rect = Display(new Vector2(diameter, diameter), out var disabled);
        var drawList = ImGui.GetWindowDrawList();
        var center = rect.Center;
        var outer = diameter * 0.5f;
        Paint.CircleStroke(drawList, center, outer, Dimmed(Accessible.SecondaryFill(look), disabled), stroke);
        var sweep = ControlsMath.ArcSweep(fraction);
        if (sweep <= 0f)
        {
            return;
        }

        var ink = Dimmed(color ?? look.Accent, disabled);
        var radius = outer - stroke * 0.5f;
        drawList.PathArcTo(center, radius, ControlsMath.ArcStart, ControlsMath.ArcStart + sweep);
        drawList.PathStroke(ink.ToAbgr(), ImDrawFlags.None, stroke);
        if (sweep >= ControlsMath.FullTurn)
        {
            return;
        }

        var cap = stroke * 0.5f;
        Paint.Circle(drawList, ControlsMath.PointOnCircle(center, radius, ControlsMath.ArcStart), cap, ink);
        Paint.Circle(drawList, ControlsMath.PointOnCircle(center, radius, ControlsMath.ArcStart + sweep), cap, ink);
    }

    /// <summary>A capsule badge (with the Look's <see cref="Look.ControlRadius"/> when it has one) in the accent or <paramref name="color"/> with <paramref name="text"/> in the caption role, in whichever ink reads against the fill; a one-character capsule badge is a circle.</summary>
    public static void Badge(ImU8String text, Color? color = null)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        Span<char> stack = stackalloc char[ControlsText.StackChars];
        var chars = ControlsText.Decode(text.Span, stack, out var rented);
        text.Recycle();
        var style = new TextStyle(TextRole.Caption, FontWeight.Semibold);
        var height = TextPaint.LineHeight(style, look, scale) + Px(look.SpaceExtraSmall) * 2f;
        var textWidth = chars.IsEmpty ? 0f : TextPaint.Measure(chars, style, look, scale).X;
        var rect = Display(new Vector2(MathF.Max(height, textWidth + Px(look.SpaceSmall) * 2f), height), out var disabled);
        var fill = color ?? look.Accent;
        var radius = PillCorners(rect);
        var drawList = ImGui.GetWindowDrawList();
        Paint.Fill(drawList, rect, radius, look.CornerStyle, Dimmed(fill, disabled));
        ContrastBorder(drawList, rect, radius, look.CornerStyle, disabled);
        TextPaint.DrawInBox(drawList, rect, chars, style, Dimmed(InkOver(fill, look), disabled), look, scale, TextAlign.Center, TextTruncation.None);
        ControlsText.Release(rented);
    }

    /// <summary>A separator hairline across the content width, centred in a small-space-tall item so rows on either side keep their breathing room.</summary>
    public static void Divider()
    {
        var look = Frame.Look;
        var width = MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var rect = Display(new Vector2(width, Px(look.SpaceSmall)), out var disabled);
        var thickness = Hairline();
        var y = ControlsLayout.CrispLine(rect.Center.Y, thickness);
        Paint.Hairline(ImGui.GetWindowDrawList(), new Vector2(rect.X, y), new Vector2(rect.Max.X, y), Dimmed(Accessible.Separator(look), disabled), thickness);
    }

    /// <summary>
    /// A tooltip for the last item: once the pointer has rested on it for the Look's tooltip delay, a small card on the
    /// panel material with <paramref name="text"/> in the footnote role, wrapped at the Look's tooltip width. Works after
    /// any item, disabled ones included. The delay follows the item's id, or its rect for an item without one, so an
    /// item that moves under a resting pointer keeps counting.
    /// </summary>
    public static void Tooltip(ImU8String text)
    {
        if (text.IsEmpty)
        {
            text.Recycle();
            return;
        }

        var hovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled);
        ShowTooltip(hovered, TooltipLastItemKey(), text);
    }

    /// <summary>
    /// The same tooltip card for an area the caller hit-tests itself (a custom-drawn region that is not the last ImGui
    /// item): it shows after the Look's tooltip delay while <paramref name="hovered"/> stays true. Each call is timed on
    /// its own, keyed by the current ImGui id stack and its order among the calls in that scope this frame, so two of
    /// them in one window never share a delay; keep the calls in a stable order from frame to frame.
    /// </summary>
    public static void TooltipFor(bool hovered, ImU8String text)
    {
        var key = TooltipForKey();
        if (text.IsEmpty)
        {
            text.Recycle();
            return;
        }

        ShowTooltip(hovered, key, text);
    }

    private static void ShowTooltip(bool hovered, uint key, ImU8String text)
    {
        var look = Frame.Look;
        if (!TooltipDue(hovered, key))
        {
            text.Recycle();
            return;
        }

        var scale = Frame.Scale;
        Span<char> stack = stackalloc char[ControlsText.StackChars];
        var chars = ControlsText.Decode(text.Span, stack, out var rented);
        text.Recycle();
        TextStyle style = TextRole.Footnote;
        var wrapWidth = MathF.Max(1f, Px(look.TooltipMaxWidth));
        var textSize = TextPaint.MeasureWrapped(chars, style, look, scale, wrapWidth, 0);
        var lastItem = BeginTooltipCard(new Vector2(Px(look.SpaceMedium), Px(look.SpaceSmall)));
        var origin = ImGui.GetCursorScreenPos();
        ImGui.Dummy(textSize);
        TextPaint.DrawWrapped(ImGui.GetWindowDrawList(), Rect.FromSize(origin, new Vector2(wrapWidth, textSize.Y)), chars, style, look.Label, look, scale);
        EndTooltipCard(in lastItem);
        ControlsText.Release(rented);
    }

    private static uint TooltipForKey()
    {
        var scope = ImGui.GetID("##gw.tooltip"u8);
        return (uint)HashCode.Combine(scope, TooltipOrdinals.Next(Frame.FrameIndex, scope));
    }

    private static uint TooltipLastItemKey()
    {
        var itemId = ImGuiP.GetItemID();
        return itemId != 0 ? itemId : ControlsHoverTimer.Key(ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
    }

    private static bool TooltipDue(bool hovered, uint key) =>
        tooltipTimer.Advance(hovered, key, ImGui.GetFrameCount(), ImGui.GetIO().DeltaTime) >= Frame.Look.TooltipDelay;

    private static ImGuiLastItemData BeginTooltipCard(Vector2 padding)
    {
        var lastItem = ImGui.GetCurrentContext().LastItemData;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, padding);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Color.Transparent.ToAbgr());
        ImGui.BeginTooltip();
        DrawTooltipCard(ImGui.GetWindowDrawList(), Rect.FromSize(ImGui.GetWindowPos(), ImGui.GetWindowSize()));
        return lastItem;
    }

    private static void EndTooltipCard(in ImGuiLastItemData lastItem)
    {
        ImGui.EndTooltip();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar(2);
        ImGuiP.SetLastItemData(lastItem.ID, lastItem.InFlags, lastItem.StatusFlags, lastItem.Rect);
    }

    private static Item ReserveTrailing(ImU8String id, Vector2 controlSize, float trailingWidth)
    {
        SweepOncePerFrame();
        var hitSize = new Vector2(MathF.Max(controlSize.X, 1f), MathF.Max(controlSize.Y, Px(Frame.Look.MinHit)));
        var totalSize = new Vector2(hitSize.X + MathF.Max(trailingWidth, 0f), hitSize.Y);
        var origin = ImGui.GetCursorScreenPos();
        var disabled = IsDisabled();
        var itemId = ImGui.GetID(id);
        var hitBounds = new ImRect(origin, origin + hitSize);
        ImGuiP.ItemSize(totalSize);
        var hovered = false;
        var held = false;
        var clicked = false;
        if (ImGuiP.ItemAdd(new ImRect(origin, origin + totalSize), itemId, ref hitBounds))
        {
            clicked = ImGuiP.ButtonBehavior(hitBounds, itemId, ref hovered, ref held);
        }

        var keyboardFocused = ImGui.IsItemFocused() && ImGui.GetIO().NavVisible;
        var hitRect = Rect.FromSize(origin, hitSize);
        return new Item(Rect.FromCenter(hitRect.Center, controlSize), hitRect, itemId, hovered, held, clicked, keyboardFocused, disabled);
    }

    private static Rect Display(Vector2 size, out bool disabled, [CallerMemberName] string kind = "")
    {
        var origin = ImGui.GetCursorScreenPos();
        disabled = IsDisabled();
        ImGui.Dummy(size);
        Inspected(kind);
        return Rect.FromSize(origin, size);
    }

    private static bool BoolItem(ref bool value, ImU8String label, ReadOnlySpan<byte> fallbackId, Vector2 controlSize, float labelWidth, out Item item)
    {
        var width = controlSize.X + (labelWidth > 0f ? Px(Frame.Look.SpaceSmall) + labelWidth : 0f);
        var anonymous = PushAnonymousId(label);
        item = Reserve(IdFor(label, fallbackId), new Vector2(width, controlSize.Y));
        PopAnonymousId(anonymous);
        var changed = Activated(in item);
        if (changed)
        {
            value = !value;
            ImGuiP.MarkItemEdited(item.Id);
        }

        Edited();
        return changed;
    }

    private static ImU8String IdFor(ImU8String label, ReadOnlySpan<byte> fallback) => label.IsEmpty ? fallback : label;

    private static ref WidgetMotion ValueMotionFor(uint id, float restingValue)
    {
        var fresh = !Motion.Contains(id);
        ref var motion = ref MotionFor(id);
        if (fresh)
        {
            motion.Value.Snap(restingValue);
        }

        return ref motion;
    }

    private static float Lift(ref WidgetMotion motion, in Item item, float pressedScale) =>
        PressScale(ref motion, item.Held, pressedScale) * (1f + Frame.Look.HoverLift * HoverAmount(ref motion, item.Hovered));

    private static bool Activated(in Item item) => item.Clicked || KeyboardActivated(in item);

    private static bool KeyboardActivated(in Item item) =>
        item.KeyboardFocused && item.Id != 0 && ImGui.GetCurrentContext().NavActivateId == item.Id;

    private static bool MouseHeld(in Item item) =>
        item.Held && ImGui.GetCurrentContext().ActiveIdSource == ImGuiInputSource.Mouse;

    private static bool TrackKeyboardSlider(in Item item, out bool ended)
    {
        ended = false;
        if (keyboardSlider == item.Id)
        {
            if (KeyboardSliderContinues(in item))
            {
                HoldKeyboardSlider(item.Id);
                return true;
            }

            keyboardSlider = 0;
            ended = true;
            return false;
        }

        if (item.Disabled || !KeyboardEditRequested(in item))
        {
            return false;
        }

        keyboardSlider = item.Id;
        keyboardSliderEdited = false;
        HoldKeyboardSlider(item.Id);
        return true;
    }

    private static bool KeyboardEditRequested(in Item item) =>
        KeyboardActivated(in item) ||
        (item.KeyboardFocused && item.Id != 0 && ImGui.GetCurrentContext().NavActivateInputId == item.Id);

    private static bool KeyboardSliderContinues(in Item item)
    {
        if (item.Disabled || !item.KeyboardFocused || ImGui.GetCurrentContext().ActiveId != item.Id)
        {
            return false;
        }

        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) || ImGui.IsMouseClicked(ImGuiMouseButton.Right) || ImGui.IsMouseClicked(ImGuiMouseButton.Middle))
        {
            return false;
        }

        return !ImGui.IsKeyPressed(ImGuiKey.Escape, false) && !ImGui.IsKeyPressed(ImGuiKey.Space, false) &&
               !ImGui.IsKeyPressed(ImGuiKey.Enter, false) && !ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false);
    }

    // ImGui's button behaviour keeps an item active only while its nav activation lasts, so the activation is queued
    // again every frame of the edit; the mask keeps nav from moving the focus with the arrows the slider reads.
    private static void HoldKeyboardSlider(uint id)
    {
        ImGuiP.ActivateItem(id);
        ImGui.GetCurrentContext().ActiveIdUsingNavDirMask |= ArrowKeysMask;
    }

    private static void EndKeyboardSlider(in Item item)
    {
        MarkCommitted(keyboardSliderEdited);
        keyboardSliderEdited = false;
        var context = ImGui.GetCurrentContext();
        if (context.ActiveId == item.Id)
        {
            // The edit was just reported; without this ImGui would report it a second time when the item deactivates next frame.
            context.ActiveIdHasBeenEditedBefore = false;
        }
    }

    private static int ArrowDirection()
    {
        var direction = 0;
        if (ImGui.IsKeyPressed(ImGuiKey.LeftArrow, true))
        {
            direction--;
        }

        if (ImGui.IsKeyPressed(ImGuiKey.RightArrow, true))
        {
            direction++;
        }

        return direction;
    }

    private static bool Commit(ref float value, float next, uint id)
    {
        if (next == value)
        {
            return false;
        }

        value = next;
        ImGuiP.MarkItemEdited(id);
        return true;
    }

    private static bool Commit(ref int value, int next, uint id)
    {
        if (next == value)
        {
            return false;
        }

        value = next;
        ImGuiP.MarkItemEdited(id);
        return true;
    }

    private static void Edited() => MarkCommitted(ImGui.IsItemDeactivatedAfterEdit());

    /// <summary>Records whether the value control just drawn finished an edit, so <see cref="Committed"/> reports it this frame.</summary>
    internal static void MarkCommitted(bool committedNow)
    {
        committed = committedNow;
        committedFrame = ImGui.GetFrameCount();
    }

    private static Corners Capsule(Rect rect) => Corners.All(MathF.Min(rect.Width, rect.Height) * 0.5f);

    /// <summary>A control body's corners: half its height when the Look asks for capsule controls, else <paramref name="token"/>, never past half the height.</summary>
    internal static Corners ControlCorners(Rect rect, Corners token) =>
        ControlsLayout.ControlCorners(Frame.Look.CapsuleControls, rect.Height, token);

    /// <summary>
    /// The corners of a control shaped like a button (a button, a switch track, a stepper, a segmented track, a badge, a
    /// slider or progress track): the Look's <see cref="Look.ControlRadius"/>, never past half the height, or a capsule
    /// when the Look gives none or asks for capsule controls.
    /// </summary>
    internal static Corners PillCorners(Rect rect)
    {
        var look = Frame.Look;
        return ControlsLayout.PillCorners(look.CapsuleControls, look.ControlRadius is { } radius ? Px(radius) : null, rect.Size);
    }

    private static bool PillShaped()
    {
        var look = Frame.Look;
        return ControlsLayout.PillShaped(look.CapsuleControls, look.ControlRadius);
    }

    private static Corners InnerCorners(Rect inner, Corners outer, float inset) =>
        PillShaped() ? Capsule(inner) : ControlsLayout.Concentric(outer, inset, inner.Size);

    private static float Hairline() => MathF.Max(1f, MathF.Round(Px(HairlineThickness)));

    private static float IconSize(Look look) => look.Type.ScaledSize(TextRole.Icon) * Frame.Scale;

    private static float LabelWidth(ReadOnlySpan<char> text) =>
        text.IsEmpty ? 0f : TextPaint.Measure(text, TextRole.Body, Frame.Look, Frame.Scale).X;

    private static Rect RowLabelBox(in Item item, float controlWidth) =>
        new(new Vector2(item.Rect.X + controlWidth + Px(Frame.Look.SpaceSmall), item.Rect.Y), item.Rect.Max);

    private static Rect TrailingBox(in Item item, float offset, float width)
    {
        var left = item.HitRect.Max.X + offset;
        return new Rect(new Vector2(left, item.Rect.Y), new Vector2(left + width, item.Rect.Max.Y));
    }

    private static float ReadoutColumn(ReadOnlySpan<char> shown, float min, float max, float step, ReadOnlySpan<char> format)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        Span<char> bound = stackalloc char[ControlsText.ReadoutChars];
        var width = TextPaint.Measure(shown, TextRole.Mono, look, scale).X;
        var low = bound[..ControlsText.FormatReadout(min, step, format, bound)];
        width = MathF.Max(width, TextPaint.Measure(low, TextRole.Mono, look, scale).X);
        var high = bound[..ControlsText.FormatReadout(max, step, format, bound)];
        return MathF.Max(width, TextPaint.Measure(high, TextRole.Mono, look, scale).X);
    }

    /// <summary>The ink that reads on a fill under a given Look: dark ink over light fills, light ink over dark ones, whatever the fill's opacity.</summary>
    internal static Color InkOver(Color fill, Look look) =>
        fill.Luminance > InkFlipLuminance ? look.InkOverLight : look.InkOverDark;

    private static Color ButtonInk(ButtonStyle style, Color accent, bool tinted)
    {
        var look = Frame.Look;
        return style switch
        {
            ButtonStyle.Prominent => tinted ? InkOver(accent, look) : look.OnAccent,
            ButtonStyle.Destructive => InkOver(look.Destructive, look),
            ButtonStyle.Tinted or ButtonStyle.Plain => accent,
            _ => look.Label,
        };
    }

    private static void DrawButtonBackground(ImDrawListPtr drawList, Rect rect, Corners radius, ButtonStyle style, Color accent, float hover, in Item item)
    {
        var look = Frame.Look;
        switch (style)
        {
            case ButtonStyle.Prominent:
                DrawFilledBody(drawList, rect, radius, accent, item.Disabled);
                return;
            case ButtonStyle.Tinted:
                DrawFilledBody(drawList, rect, radius, accent.WithAlpha(look.SecondaryFill.A), item.Disabled);
                return;
            case ButtonStyle.Plain:
                Paint.Fill(drawList, rect, radius, look.CornerStyle, look.SecondaryFill.MultiplyAlpha(hover));
                return;
            case ButtonStyle.Destructive:
                DrawFilledBody(drawList, rect, radius, look.Destructive, item.Disabled);
                return;
            default:
                DrawControlSurface(drawList, rect, radius, Accessible.Fill(look), item.Disabled);
                return;
        }
    }

    private static void DrawFilledBody(ImDrawListPtr drawList, Rect rect, Corners radius, Color fill, bool disabled)
    {
        var look = Frame.Look;
        Paint.Fill(drawList, rect, radius, look.CornerStyle, Dimmed(fill, disabled));
        ContrastBorder(drawList, rect, radius, look.CornerStyle, disabled);
    }

    private static void DrawControlSurface(ImDrawListPtr drawList, Rect rect, Corners radius, Color solidFill, bool disabled)
    {
        var look = Frame.Look;
        if (look.ControlMaterial.IsGlass)
        {
            Paint.Material(drawList, rect, radius, look.CornerStyle, in look.ControlMaterial, look, Frame.Glass, Frame.Scale, disabled ? DisabledAlpha : 1f);
            return;
        }

        DrawFilledBody(drawList, rect, radius, solidFill, disabled);
    }

    private static void DrawButtonContent(ImDrawListPtr drawList, Rect rect, ReadOnlySpan<char> icon, float iconWidth, ReadOnlySpan<char> text, float labelWidth, float gap, TextStyle style, Color ink)
    {
        var look = Frame.Look;
        var left = rect.Center.X - ControlsLayout.ContentWidth(iconWidth, gap, labelWidth) * 0.5f;
        if (iconWidth > 0f)
        {
            TextPaint.Icon(drawList, new Vector2(left + iconWidth * 0.5f, rect.Center.Y), icon, IconSize(look), ink, look);
            left += iconWidth + (labelWidth > 0f ? gap : 0f);
        }

        if (labelWidth <= 0f)
        {
            return;
        }

        var box = new Rect(new Vector2(left, rect.Y), new Vector2(left + labelWidth, rect.Max.Y));
        TextPaint.DrawInBox(drawList, box, text, style, ink, look, Frame.Scale, TextAlign.Center);
    }

    private static void DrawTrailingLabel(ImDrawListPtr drawList, Rect box, ReadOnlySpan<char> text, bool disabled)
    {
        if (text.IsEmpty || box.IsEmpty)
        {
            return;
        }

        var look = Frame.Look;
        TextPaint.DrawInBox(drawList, box, text, TextRole.Body, Dimmed(look.Label, disabled), look, Frame.Scale);
    }

    private static void DrawKnob(ImDrawListPtr drawList, Vector2 center, float radius, bool disabled)
    {
        var look = Frame.Look;
        var bounds = Rect.FromCenter(center, new Vector2(radius * 2f, radius * 2f));
        var drop = Px(look.SwitchKnobInset);
        Paint.Shadow(drawList, bounds, radius, CornerStyle.Circular, Dimmed(look.ShadowColor, disabled), Px(look.SpaceExtraSmall), new Vector2(0f, drop));
        if (look.KnobMaterial.IsGlass && Frame.Glass is { Ready: true })
        {
            Paint.Material(drawList, bounds, radius, CornerStyle.Circular, in look.KnobMaterial, look, Frame.Glass, Frame.Scale, disabled ? DisabledAlpha : 1f);
            return;
        }

        Paint.Circle(drawList, center, radius, Dimmed(look.OnAccent, disabled));
        ContrastBorder(drawList, bounds, radius, CornerStyle.Circular, disabled);
    }

    private static void DrawKnob(ImDrawListPtr drawList, Rect bounds, Corners corners, bool disabled)
    {
        var look = Frame.Look;
        var drop = Px(look.SwitchKnobInset);
        Paint.Shadow(drawList, bounds, corners, look.CornerStyle, Dimmed(look.ShadowColor, disabled), Px(look.SpaceExtraSmall), new Vector2(0f, drop));
        if (look.KnobMaterial.IsGlass && Frame.Glass is { Ready: true })
        {
            Paint.Material(drawList, bounds, corners, look.CornerStyle, in look.KnobMaterial, look, Frame.Glass, Frame.Scale, disabled ? DisabledAlpha : 1f);
            return;
        }

        Paint.Fill(drawList, bounds, corners, look.CornerStyle, Dimmed(look.OnAccent, disabled));
        ContrastBorder(drawList, bounds, corners, look.CornerStyle, disabled);
    }

    private static void DrawCheckmark(ImDrawListPtr drawList, Rect box, Color color)
    {
        if (!color.IsVisible)
        {
            return;
        }

        Span<Vector2> points = stackalloc Vector2[ControlsLayout.CheckmarkPoints];
        ControlsLayout.Checkmark(box, points);
        drawList.AddPolyline(ref points[0], points.Length, color.ToAbgr(), ImDrawFlags.None, Px(StrokeThickness));
    }

    private static void DrawStepperHalf(ImDrawListPtr drawList, Rect rect, Corners radius, int half)
    {
        if (half == 0)
        {
            return;
        }

        var look = Frame.Look;
        var pressed = half < 0
            ? new Rect(rect.Min, new Vector2(rect.Center.X, rect.Max.Y))
            : new Rect(new Vector2(rect.Center.X, rect.Y), rect.Max);
        var corners = half < 0 ? Corners.Left(radius.TopLeft) : Corners.Right(radius.TopRight);
        Paint.Fill(drawList, pressed, corners, look.CornerStyle, look.SecondaryFill);
    }

    private static void DrawGlyphBars(ImDrawListPtr drawList, Vector2 center, float reach, bool vertical, Color color)
    {
        var thickness = Px(StrokeThickness);
        Paint.Hairline(drawList, new Vector2(center.X - reach, center.Y), new Vector2(center.X + reach, center.Y), color, thickness);
        if (vertical)
        {
            Paint.Hairline(drawList, new Vector2(center.X, center.Y - reach), new Vector2(center.X, center.Y + reach), color, thickness);
        }
    }

    private static void DrawPill(ImDrawListPtr drawList, Rect pill, Corners radius, bool disabled)
    {
        var look = Frame.Look;
        Paint.Shadow(drawList, pill, radius, look.CornerStyle, Dimmed(look.ShadowColor, disabled), Px(look.SpaceExtraSmall), new Vector2(0f, Px(look.SwitchKnobInset)));
        DrawControlSurface(drawList, pill, radius, Accessible.Fill(look), disabled);
    }

    private static void DrawTooltipCard(ImDrawListPtr drawList, Rect card)
    {
        var look = Frame.Look;
        var radius = Corners.All(Px(look.RadiusMedium));
        var blur = Px(look.SpaceSmall);
        drawList.PushClipRect(card.Min - new Vector2(blur, blur), card.Max + new Vector2(blur, blur * 2f), false);
        Paint.Shadow(drawList, card, radius, look.CornerStyle, look.ShadowColor, blur, new Vector2(0f, Px(look.SpaceExtraSmall)));
        drawList.PopClipRect();
        Paint.Material(drawList, card, radius, look.CornerStyle, in look.PanelMaterial, look, Frame.Glass, Frame.Scale);
        Paint.Stroke(drawList, card, radius, look.CornerStyle, look.PanelBorder, Px(look.PanelBorderWidth));
    }
}
