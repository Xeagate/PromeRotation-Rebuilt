using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

/// <summary>
/// Drop-in widgets for existing ImGui windows: the same cursor flow, items and return values as the ImGui calls they
/// replace, drawn with the active Look's tokens, springs and materials. Call them between <c>ImGui.Begin</c> and
/// <c>ImGui.End</c> after the host has opened the <see cref="Frame"/>.
/// </summary>
public static partial class Gw
{
    private const float DisabledAlpha = 0.45f;
    private const float FocusRingInset = 2f;
    private const float InkFlipLuminance = 0.55f;

    private static readonly WidgetStore Motion = new();
    private static readonly AnonymousOrdinals Ordinals = new();
    private static int sweptFrame = -1;

    /// <summary>What one reserved item knows about itself this frame.</summary>
    internal readonly struct Item
    {
        /// <summary>The rect the control draws in, centred in the hit rect.</summary>
        public readonly Rect Rect;

        /// <summary>The rect ImGui tests the pointer against: as wide as the control and at least the Look's minimum hit size tall.</summary>
        public readonly Rect HitRect;

        /// <summary>The ImGui id of the item, the key of its motion state.</summary>
        public readonly uint Id;

        /// <summary>The pointer is over the hit rect and nothing covers it.</summary>
        public readonly bool Hovered;

        /// <summary>The primary button is held after a press on the item.</summary>
        public readonly bool Held;

        /// <summary>Released inside after a press inside, this frame: the ImGui button contract.</summary>
        public readonly bool Clicked;

        /// <summary>The item has focus and the user is navigating with the keyboard, so a focus ring should show.</summary>
        public readonly bool KeyboardFocused;

        /// <summary>Inside an <c>ImGui.BeginDisabled</c> scope.</summary>
        public readonly bool Disabled;

        /// <summary>Describes a reserved item.</summary>
        public Item(Rect rect, Rect hitRect, uint id, bool hovered, bool held, bool clicked, bool keyboardFocused, bool disabled)
        {
            Rect = rect;
            HitRect = hitRect;
            Id = id;
            Hovered = hovered;
            Held = held;
            Clicked = clicked;
            KeyboardFocused = keyboardFocused;
            Disabled = disabled;
        }
    }

    /// <summary>Logical units to pixels at the frame's scale.</summary>
    internal static float Px(float logical) => logical * Frame.Scale;

    /// <summary>
    /// Reserves one ImGui item at the cursor for a control drawn at <paramref name="drawnSize"/> pixels. The item is as wide
    /// as the control and at least the Look's minimum hit size tall, so a small control still hits big; the drawn rect
    /// sits centred inside it. Advances the cursor like <c>ImGui.Dummy</c>, so <c>ImGui.IsItemHovered</c> and friends
    /// describe this control afterwards.
    /// </summary>
    internal static Item Reserve(ImU8String id, Vector2 drawnSize)
    {
        SweepOncePerFrame();
        var minHit = Px(Frame.Look.MinHit);
        var hitSize = new Vector2(MathF.Max(drawnSize.X, 1f), MathF.Max(drawnSize.Y, minHit));
        var origin = ImGui.GetCursorScreenPos();
        var disabled = IsDisabled();
        var clicked = ImGui.InvisibleButton(id, hitSize);
        var itemId = ImGuiP.GetItemID();
        var hovered = ImGui.IsItemHovered();
        var held = ImGui.IsItemActive();
        var keyboardFocused = ImGui.IsItemFocused() && ImGui.GetIO().NavVisible;
        var hitRect = Rect.FromSize(origin, hitSize);
        var drawn = Rect.FromCenter(hitRect.Center, drawnSize);
        return new Item(drawn, hitRect, itemId, hovered, held, clicked, keyboardFocused, disabled);
    }

    /// <summary>
    /// True when the caller sized the next item with <c>ImGui.SetNextItemWidth</c> (the next item data carries the
    /// width flag) or <c>ImGui.PushItemWidth</c> (the window's item width stack is not empty); a control then takes
    /// <c>ImGui.CalcItemWidth</c> instead of its own width.
    /// </summary>
    internal static bool HasItemWidth()
    {
        if ((ImGui.GetCurrentContext().NextItemData.Flags & ImGuiNextItemDataFlags.HasWidth) != 0)
        {
            return true;
        }

        return ImGuiP.GetCurrentWindowRead().DC.ItemWidthStack.Size > 0;
    }

    /// <summary>
    /// The width a control takes: <c>ImGui.CalcItemWidth</c> when the caller set one, else <paramref name="fallback"/>
    /// (the available width for a control that fills, the natural width for a compact one), never under one pixel.
    /// Call it with the cursor at the control's left edge, because a negative item width measures from the cursor.
    /// </summary>
    internal static float ItemWidth(float fallback) => ControlsLayout.ItemWidth(HasItemWidth(), ImGui.CalcItemWidth(), fallback);

    /// <summary>
    /// The next ordinal for a widget without a label in the current window this frame, pushed as its id scope. Each
    /// window counts on its own, so closing one window never renumbers another's anonymous widgets mid-edit.
    /// </summary>
    internal static int NextAnonymousOrdinal() => Ordinals.Next(Frame.FrameIndex, ImGuiP.GetCurrentWindowRead().ID);

    /// <summary>
    /// Pushes the next anonymous ordinal as an id scope when a control has no label, so two unlabeled controls in one
    /// window keep separate state; returns whether it pushed, for <see cref="PopAnonymousId"/>.
    /// </summary>
    internal static bool PushAnonymousId(ImU8String label)
    {
        if (!label.IsEmpty)
        {
            return false;
        }

        ImGui.PushID((nint)NextAnonymousOrdinal());
        return true;
    }

    /// <summary>Pops the scope <see cref="PushAnonymousId"/> pushed, if it did.</summary>
    internal static void PopAnonymousId(bool pushed)
    {
        if (pushed)
        {
            ImGui.PopID();
        }
    }

    /// <summary>The retained motion for an item: press, hover and a free spring, kept while the item keeps being drawn.</summary>
    internal static ref WidgetMotion MotionFor(uint id) => ref MotionFor(id, out _);

    /// <summary>The retained motion for an item, saying whether it was just created, so a control can snap a spring to its current state the first time it is drawn.</summary>
    internal static ref WidgetMotion MotionFor(uint id, out bool created)
    {
        ref var motion = ref Motion.Get(id, out created);
        motion.LastFrame = Frame.FrameIndex;
        return ref motion;
    }

    /// <summary>Advances the press spring toward held or released and returns the scale the control draws at.</summary>
    internal static float PressScale(ref WidgetMotion motion, bool held, float pressedScale)
    {
        Drive(ref motion.Press, held ? 1f : 0f, Frame.Look.FastSpring);
        return 1f + (pressedScale - 1f) * motion.Press.Current;
    }

    /// <summary>Advances the hover spring and returns how lifted the control is, 0 to 1.</summary>
    internal static float HoverAmount(ref WidgetMotion motion, bool hovered)
    {
        Drive(ref motion.Hover, hovered ? 1f : 0f, Frame.Look.Spring);
        return motion.Hover.Current;
    }

    /// <summary>Moves a spring toward a target this frame, snapping when the Look asks for reduced motion.</summary>
    internal static void Drive(ref SpringValue spring, float target, SpringSpec spec) =>
        Drive(ref spring, target, spec, Frame.DeltaSeconds, Frame.Look.ReduceMotion);

    /// <summary>
    /// The one step every widget spring takes: a retarget to <paramref name="target"/> on <paramref name="spec"/> and
    /// an advance by <paramref name="deltaSeconds"/>, or a snap to the target when <paramref name="reduceMotion"/> is
    /// on, so nothing animates under reduced motion.
    /// </summary>
    internal static void Drive(ref SpringValue spring, float target, SpringSpec spec, float deltaSeconds, bool reduceMotion)
    {
        if (reduceMotion)
        {
            spring.Snap(target);
            return;
        }

        spring.Retarget(target, spec);
        spring.Advance(deltaSeconds);
    }

    /// <summary>
    /// The keyboard focus ring around an item, drawn only when focus came from the keyboard, as thick as the Look says.
    /// Every control calls it last, so it is also where the item records itself for the <see cref="Inspector"/> while
    /// one is recording: the last ImGui item, named after the calling widget, with the colours painted inside it.
    /// </summary>
    internal static void FocusRing(ImDrawListPtr drawList, in Item item, Corners radius, CornerStyle style, [CallerMemberName] string kind = "")
    {
        DrawFocusRing(drawList, in item, radius, style);
        Inspected(kind, item.Id);
    }

    /// <summary>Records the last ImGui item for the <see cref="Inspector"/> as a <paramref name="kind"/>, when one is recording; nothing otherwise.</summary>
    internal static void Inspected(string kind, uint id = 0)
    {
        if (Inspector.Recording)
        {
            InspectorRecorder.Item(kind, id);
        }
    }

    private static void DrawFocusRing(ImDrawListPtr drawList, in Item item, Corners radius, CornerStyle style)
    {
        if (!item.KeyboardFocused)
        {
            return;
        }

        var look = Frame.Look;
        var inset = Px(FocusRingInset);
        var ring = item.Rect.Inflate(inset);
        var ringRadius = new Corners(radius.TopLeft + inset, radius.TopRight + inset, radius.BottomRight + inset,
            radius.BottomLeft + inset);
        Paint.Stroke(drawList, ring, ringRadius, style, look.FocusRing, Px(look.FocusRingThickness));
    }

    /// <summary>The border every filled control gains under increased contrast, stroked inside <paramref name="rect"/>; nothing without the switch.</summary>
    internal static void ContrastBorder(ImDrawListPtr drawList, Rect rect, Corners radius, CornerStyle style, bool disabled)
    {
        var look = Frame.Look;
        var thickness = Accessible.BorderThickness(look);
        if (thickness <= 0f)
        {
            return;
        }

        Paint.Stroke(drawList, rect, radius, style, Dimmed(Accessible.Border(look), disabled), Px(thickness));
    }

    /// <summary>A colour dimmed for a disabled control.</summary>
    internal static Color Dimmed(Color color, bool disabled) => disabled ? color.MultiplyAlpha(DisabledAlpha) : color;

    /// <summary>The ink that reads on a fill: the Look's dark ink over light fills, light ink over dark ones.</summary>
    internal static Color InkOver(Color fill) =>
        fill.Luminance > InkFlipLuminance ? Frame.Look.InkOverLight : Frame.Look.InkOverDark;

    private static void SweepOncePerFrame()
    {
        var frame = Frame.FrameIndex;
        if (frame == sweptFrame)
        {
            return;
        }

        sweptFrame = frame;
        Motion.CurrentFrame = frame;
        Motion.Sweep(frame);
    }
}
