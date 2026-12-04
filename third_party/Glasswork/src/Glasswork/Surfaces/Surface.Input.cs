using System;
using System.Numerics;
using Glasswork.Layout;

namespace Glasswork.Surfaces;

public sealed partial class Surface
{
    private const float FocusRingGap = 2f;

    private PointerPhase phase;
    private ulong pressedKey;
    private ulong dragScrollKeyX;
    private ulong dragScrollKeyY;
    private ulong dragScrollKey;
    private Vector2 pressOrigin;
    private Vector2 lastPointer;
    private bool slopExceeded;
    private bool previousPrimaryDown;
    private ulong focusedKey;
    private bool focusChanged;
    private bool keyboardFocus;

    /// <summary>Gives keyboard focus to the node with this key (see <see cref="KeyOf"/>); it scrolls into view at <see cref="End"/>. Focus given while keyboard navigation is not visible is not cleared by Back, which then goes to <see cref="BackRequested"/>.</summary>
    public void Focus(ulong key) => SetFocus(key, input.NavVisible);

    /// <summary>Drops keyboard focus.</summary>
    public void ClearFocus()
    {
        focusedKey = 0;
        focusChanged = false;
        keyboardFocus = false;
    }

    private void SetFocus(ulong key, bool fromKeyboard)
    {
        keyboardFocus = fromKeyboard;
        if (key == focusedKey)
        {
            return;
        }

        focusedKey = key;
        focusChanged = true;
    }

    private void ResolveInput()
    {
        UpdateScrollBounds();
        ClearFrameFlags();
        var pointer = input.Pointer;
        var inside = input.PointerInside;
        var down = input.PrimaryDown;
        var wentDown = down && !previousPrimaryDown && inside;
        var released = !down && previousPrimaryDown;
        previousPrimaryDown = down;
        var hit = inside || phase != PointerPhase.Idle ? HitTest(pointer) : -1;
        var hovered = -1;
        switch (phase)
        {
            case PointerPhase.Idle:
                hovered = inside ? NearestOfKind(hit, NodeKind.Pressable) : -1;
                if (wentDown)
                {
                    BeginPress(hit, hovered, pointer);
                }

                break;
            case PointerPhase.Pressing:
                hovered = ContinuePress(hit, pointer, released);
                break;
            case PointerPhase.Dragging:
                ContinueDrag(pointer, released);
                break;
        }

        lastPointer = pointer;
        if (hovered >= 0)
        {
            ref var hoveredState = ref slots[nodeSlots[hovered]];
            hoveredState.Flags |= SlotFlags.Hovered;
            if (input.SecondaryReleased && phase == PointerPhase.Idle)
            {
                hoveredState.Flags |= SlotFlags.SecondaryClicked;
            }
        }

        RouteWheel(hit, hovered);
        HandleKeys();
        AdvanceScrolling();
        AdvanceFeedback();
        ScrollFocusIntoView();
        WantsPointer = phase != PointerPhase.Idle || (inside && (hovered >= 0 || NearestOfKind(hit, NodeKind.Scroll) >= 0));
        ResolveResizeCursor(hovered);
    }

    private void AbandonPointer(bool primaryDown)
    {
        previousPrimaryDown = primaryDown;
        if (phase == PointerPhase.Dragging)
        {
            var slot = ScrollSlot(dragScrollKey);
            if (slot >= 0)
            {
                ref var state = ref slots[slot];
                state.ScrollSpeed = 0f;
                ReleaseDrag(ref state);
            }
        }

        phase = PointerPhase.Idle;
        pressedKey = 0;
        dragScrollKey = 0;
    }

    private void ClearFrameFlags()
    {
        for (var node = 0; node < nodeCount; node++)
        {
            ref var state = ref slots[nodeSlots[node]];
            state.Flags &= ~SlotState.FrameFlags;
            state.DragDelta = Vector2.Zero;
            state.Wheel = Vector2.Zero;
        }
    }

    private void BeginPress(int hit, int hovered, Vector2 pointer)
    {
        phase = PointerPhase.Pressing;
        pressOrigin = pointer;
        slopExceeded = false;
        pressedKey = hovered >= 0 ? nodeKeys[hovered] : 0;
        var scrollX = NearestScroll(hit, Axis.Horizontal);
        var scrollY = NearestScroll(hit, Axis.Vertical);
        dragScrollKeyX = scrollX >= 0 ? nodeKeys[scrollX] : 0;
        dragScrollKeyY = scrollY >= 0 ? nodeKeys[scrollY] : 0;
        StopCoasting(scrollX);
        StopCoasting(scrollY);
        if (hovered < 0)
        {
            return;
        }

        slots[nodeSlots[hovered]].Flags |= SlotFlags.Pressed;
        if (styles[hovered].Focusable)
        {
            focusedKey = pressedKey;
            keyboardFocus = input.NavVisible;
        }
    }

    private int ContinuePress(int hit, Vector2 pointer, bool released)
    {
        var pressedNode = NodeOf(pressedKey);
        var holdsDrag = HoldsDrag(pressedNode);
        var crossed = false;
        if (!slopExceeded)
        {
            var travel = pointer - pressOrigin;
            var slop = DragSlop * Scale;
            slopExceeded = travel.LengthSquared() > slop * slop;
            crossed = slopExceeded;
            var scrollKey = slopExceeded && !holdsDrag ? DragScrollFor(travel) : 0;
            if (scrollKey != 0)
            {
                TransferToScroll(scrollKey);
                return -1;
            }
        }

        var hovered = input.PointerInside && pressedNode >= 0 && hit >= 0 && IsAncestorOrSelf(pressedNode, hit) ? pressedNode : -1;
        if (pressedNode >= 0)
        {
            ref var state = ref slots[nodeSlots[pressedNode]];
            state.Flags |= SlotFlags.Pressed;
            if (slopExceeded)
            {
                state.DragDelta = crossed && holdsDrag ? pointer - pressOrigin : pointer - lastPointer;
            }

            if (released)
            {
                state.Flags &= ~SlotFlags.Pressed;
                if (hovered == pressedNode && !slopExceeded)
                {
                    state.Flags |= SlotFlags.Clicked;
                }
            }
        }

        if (released)
        {
            phase = PointerPhase.Idle;
            pressedKey = 0;
        }

        return hovered;
    }

    private ulong DragScrollFor(Vector2 travel)
    {
        var horizontal = MathF.Abs(travel.X) > MathF.Abs(travel.Y);
        var dominant = horizontal ? dragScrollKeyX : dragScrollKeyY;
        return dominant != 0 ? dominant : horizontal ? dragScrollKeyY : dragScrollKeyX;
    }

    private void TransferToScroll(ulong key)
    {
        pressedKey = 0;
        dragScrollKey = key;
        phase = PointerPhase.Dragging;
        var node = NodeOf(key);
        if (node < 0)
        {
            return;
        }

        ref var state = ref slots[nodeSlots[node]];
        state.ScrollMode = ScrollMode.Dragging;
        state.ScrollSpeed = 0f;
    }

    private void ContinueDrag(Vector2 pointer, bool released)
    {
        var node = NodeOf(dragScrollKey);
        if (node < 0)
        {
            phase = PointerPhase.Idle;
            return;
        }

        ref var state = ref slots[nodeSlots[node]];
        DragScroll(ref state, Component(pointer - lastPointer, state.ScrollAxis));
        if (!released)
        {
            return;
        }

        ReleaseDrag(ref state);
        phase = PointerPhase.Idle;
    }

    private void RouteWheel(int hit, int hovered)
    {
        if (!input.PointerInside || phase == PointerPhase.Dragging)
        {
            return;
        }

        var wheel = input.Wheel;
        if (wheel.Y != 0f)
        {
            RouteWheelAxis(hit, hovered, Axis.Vertical, wheel.Y);
        }

        if (wheel.X != 0f)
        {
            RouteWheelAxis(hit, hovered, Axis.Horizontal, wheel.X);
        }
    }

    private void RouteWheelAxis(int hit, int hovered, Axis axis, float notches)
    {
        for (var node = hit; node >= 0; node = parents[node])
        {
            if (kinds[node] != NodeKind.Scroll || layoutStyles[node].ScrollAxis != axis)
            {
                continue;
            }

            ref var state = ref slots[nodeSlots[node]];
            if (!CanWheel(in state, notches))
            {
                continue;
            }

            ApplyWheel(ref state, notches);
            return;
        }

        if (hovered < 0)
        {
            return;
        }

        ref var hoveredState = ref slots[nodeSlots[hovered]];
        if (axis == Axis.Vertical)
        {
            hoveredState.Wheel.Y = notches;
        }
        else
        {
            hoveredState.Wheel.X = notches;
        }
    }

    private void HandleKeys()
    {
        var keys = input.Pressed;
        if (keys == NavKeys.None)
        {
            return;
        }

        if ((keys & (NavKeys.Next | NavKeys.Down | NavKeys.Right)) != 0)
        {
            MoveFocus(1);
        }

        if ((keys & (NavKeys.Previous | NavKeys.Up | NavKeys.Left)) != 0)
        {
            MoveFocus(-1);
        }

        if ((keys & NavKeys.Activate) != 0)
        {
            var node = NodeOf(focusedKey);
            if (node >= 0 && kinds[node] == NodeKind.Pressable && InFocusScope(node))
            {
                slots[nodeSlots[node]].Flags |= SlotFlags.Clicked;
            }
        }

        if ((keys & NavKeys.Back) == 0)
        {
            return;
        }

        var focused = NodeOf(focusedKey);
        if (keyboardFocus && focused >= 0 && InFocusScope(focused))
        {
            ClearFocus();
            return;
        }

        if (!keyboardFocus)
        {
            ClearFocus();
        }

        BackRequested = true;
    }

    private void MoveFocus(int direction)
    {
        var current = FocusableIndexOf(focusedKey);
        var next = current < 0 ? FirstInFocusScope(direction) : NextInFocusScope(current, direction);
        if (next < 0)
        {
            return;
        }

        SetFocus(nodeKeys[focusables[next]], true);
    }

    private int FocusableIndexOf(ulong key)
    {
        for (var index = 0; index < focusableCount; index++)
        {
            var node = focusables[index];
            if (nodeKeys[node] == key && InFocusScope(node))
            {
                return index;
            }
        }

        return -1;
    }

    private int FirstInFocusScope(int direction)
    {
        for (var step = 0; step < focusableCount; step++)
        {
            var index = direction > 0 ? step : focusableCount - 1 - step;
            if (InFocusScope(focusables[index]))
            {
                return index;
            }
        }

        return -1;
    }

    private int NextInFocusScope(int current, int direction)
    {
        for (var index = current + direction; index >= 0 && index < focusableCount; index += direction)
        {
            if (InFocusScope(focusables[index]))
            {
                return index;
            }
        }

        return current;
    }

    private bool InFocusScope(int node) => focusScopeNode < 0 || IsAncestorOrSelf(focusScopeNode, node);

    private void ScrollFocusIntoView()
    {
        if (!focusChanged)
        {
            return;
        }

        focusChanged = false;
        var node = NodeOf(focusedKey);
        if (node < 0)
        {
            return;
        }

        var target = finalRects[node].Inflate((FocusRingGap + Look.FocusRingThickness) * Scale);
        for (var ancestor = parents[node]; ancestor >= 0; ancestor = parents[ancestor])
        {
            if (kinds[ancestor] != NodeKind.Scroll)
            {
                continue;
            }

            ref var state = ref slots[nodeSlots[ancestor]];
            var axis = state.ScrollAxis;
            var viewport = finalRects[ancestor];
            var lead = Component(target.Min, axis) - Component(viewport.Min, axis);
            var trail = Component(target.Max, axis) - Component(viewport.Max, axis);
            var shift = lead < 0f ? lead : MathF.Min(MathF.Max(trail, 0f), lead);
            if (shift == 0f)
            {
                continue;
            }

            ScrollBy(ref state, shift);
            target = target.Translate(Along(axis, -shift));
        }
    }

    private void AdvanceFeedback()
    {
        var reduceMotion = Look.ReduceMotion;
        for (var node = 0; node < nodeCount; node++)
        {
            ref var state = ref slots[nodeSlots[node]];
            var hovered = state.Has(SlotFlags.Hovered);
            var pressTarget = hovered && state.Has(SlotFlags.Pressed) ? 1f : 0f;
            var hoverTarget = hovered ? 1f : 0f;
            if (reduceMotion)
            {
                state.Press.Snap(pressTarget);
                state.Hover.Snap(hoverTarget);
                continue;
            }

            state.Press.Retarget(pressTarget, Look.FastSpring);
            state.Press.Advance(DeltaSeconds);
            state.Hover.Retarget(hoverTarget, Look.Spring);
            state.Hover.Advance(DeltaSeconds);
        }
    }

    private void MarkCoveredEmbeds()
    {
        if (EmbedCount == 0)
        {
            return;
        }

        var pointer = input.Pointer;
        var hit = HitTest(pointer);
        for (var node = 0; node < nodeCount; node++)
        {
            if (kinds[node] != NodeKind.Embed)
            {
                continue;
            }

            ref var state = ref slots[nodeSlots[node]];
            var covered = node != hit && clips[node].Contains(pointer) && finalRects[node].Contains(pointer);
            state.Flags = covered ? state.Flags | SlotFlags.PointerCovered : state.Flags & ~SlotFlags.PointerCovered;
        }
    }

    private int HitTest(Vector2 point)
    {
        for (var node = nodeCount - 1; node >= 0; node--)
        {
            if (!styles[node].PassesPointer && clips[node].Contains(point) && finalRects[node].Contains(point))
            {
                return node;
            }
        }

        return -1;
    }

    private int NearestOfKind(int node, NodeKind kind)
    {
        while (node >= 0)
        {
            if (kinds[node] == kind)
            {
                return node;
            }

            node = parents[node];
        }

        return -1;
    }

    private int NearestScroll(int node, Axis axis)
    {
        while (node >= 0)
        {
            if (kinds[node] == NodeKind.Scroll && layoutStyles[node].ScrollAxis == axis)
            {
                return node;
            }

            node = parents[node];
        }

        return -1;
    }

    private bool IsAncestorOrSelf(int ancestor, int node)
    {
        while (node >= 0)
        {
            if (node == ancestor)
            {
                return true;
            }

            node = parents[node];
        }

        return false;
    }

    private int NodeOf(ulong key)
    {
        if (key == 0)
        {
            return -1;
        }

        var slot = slots.Find(key);
        if (slot < 0)
        {
            return -1;
        }

        ref var state = ref slots[slot];
        return state.DeclaredFrame == stamp ? state.Node : -1;
    }
}
