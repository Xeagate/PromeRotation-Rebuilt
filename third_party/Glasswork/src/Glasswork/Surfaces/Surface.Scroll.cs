using System;
using System.Numerics;
using Glasswork.Layout;

namespace Glasswork.Surfaces;

public sealed partial class Surface
{
    /// <summary>How far one wheel notch scrolls, in logical pixels.</summary>
    public const float WheelStep = 60f;

    private const float VelocitySmoothing = 0.5f;
    private const float SettleDistance = 0.5f;

    /// <summary>The offset of the scroll container declared under this key this frame or last, in pixels.</summary>
    public Vector2 ScrollOffset(ulong key)
    {
        var slot = ScrollSlot(key);
        return slot < 0 ? Vector2.Zero : Along(slots[slot].ScrollAxis, slots[slot].ScrollApplied);
    }

    /// <summary>How fast that scroll container's offset is moving, in pixels per second.</summary>
    public Vector2 ScrollVelocity(ulong key)
    {
        var slot = ScrollSlot(key);
        return slot < 0 ? Vector2.Zero : Along(slots[slot].ScrollAxis, slots[slot].ScrollSpeed);
    }

    /// <summary>True while the pointer drags that scroll container.</summary>
    public bool IsScrollDragging(ulong key)
    {
        var slot = ScrollSlot(key);
        return slot >= 0 && slots[slot].ScrollMode == ScrollMode.Dragging;
    }

    /// <summary>Scrolls that container to an offset in pixels, clamped to its content, at once or on the Look's spring.</summary>
    public void ScrollTo(ulong key, Vector2 offset, bool animated)
    {
        var slot = ScrollSlot(key);
        if (slot < 0)
        {
            return;
        }

        ref var state = ref slots[slot];
        var target = Component(offset, state.ScrollAxis);
        if (state.ScrollContent > 0f)
        {
            target = Math.Clamp(target, 0f, state.ScrollMax);
        }

        if (animated)
        {
            StartSpring(ref state, target, Look.Spring);
            return;
        }

        state.ScrollRaw = target;
        state.ScrollApplied = target;
        state.ScrollSpeed = 0f;
        state.ScrollMode = ScrollMode.Idle;
    }

    private int ScrollSlot(ulong key)
    {
        if (key == 0)
        {
            return -1;
        }

        var slot = slots.Find(key);
        return slot >= 0 && slots[slot].Kind == NodeKind.Scroll ? slot : -1;
    }

    private void PrepareScrollOffsets()
    {
        for (var node = 0; node < nodeCount; node++)
        {
            if (kinds[node] != NodeKind.Scroll)
            {
                continue;
            }

            ref var state = ref slots[nodeSlots[node]];
            scrollOffsets[node] = Along(state.ScrollAxis, state.ScrollApplied);
        }
    }

    private void UpdateScrollBounds()
    {
        for (var node = 0; node < nodeCount; node++)
        {
            if (kinds[node] != NodeKind.Scroll)
            {
                continue;
            }

            ref var state = ref slots[nodeSlots[node]];
            state.ScrollContent = Component(contentSizes[node], state.ScrollAxis);
            state.ScrollViewport = Component(rects[node].Size, state.ScrollAxis);
        }
    }

    private void AdvanceScrolling()
    {
        var reduceMotion = Look.ReduceMotion;
        for (var node = 0; node < nodeCount; node++)
        {
            if (kinds[node] != NodeKind.Scroll)
            {
                continue;
            }

            ref var state = ref slots[nodeSlots[node]];
            var max = state.ScrollMax;
            switch (state.ScrollMode)
            {
                case ScrollMode.Coasting:
                    Coast(ref state, max);
                    break;
                case ScrollMode.Springing:
                    state.ScrollSpring.Advance(DeltaSeconds);
                    state.ScrollRaw = state.ScrollSpring.Current;
                    state.ScrollSpeed = state.ScrollSpring.Velocity;
                    if (state.ScrollSpring.IsSettled)
                    {
                        state.ScrollRaw = state.ScrollSpring.Target;
                        state.ScrollSpeed = 0f;
                        state.ScrollMode = ScrollMode.Idle;
                    }

                    break;
                case ScrollMode.Idle:
                    SettleIdle(ref state, max);
                    break;
            }

            state.ScrollApplied = ScrollMath.RubberBanded(state.ScrollRaw, max, state.ScrollViewport);
            var indicatorTarget = state.ScrollMode == ScrollMode.Idle ? 0f : 1f;
            if (reduceMotion)
            {
                state.Indicator.Snap(indicatorTarget);
                continue;
            }

            state.Indicator.Retarget(indicatorTarget, Look.Spring);
            state.Indicator.Advance(DeltaSeconds);
        }
    }

    private void Coast(ref SlotState state, float max)
    {
        state.ScrollRaw += state.ScrollSpeed * DeltaSeconds;
        state.ScrollSpeed = ScrollPhysics.Decelerate(state.ScrollSpeed, DeltaSeconds);
        if (state.ScrollRaw < 0f || state.ScrollRaw > max)
        {
            StartSpring(ref state, Math.Clamp(state.ScrollRaw, 0f, max), Look.Spring);
            return;
        }

        if (!ScrollPhysics.IsResting(state.ScrollSpeed))
        {
            return;
        }

        state.ScrollSpeed = 0f;
        state.ScrollMode = ScrollMode.Idle;
    }

    private void SettleIdle(ref SlotState state, float max)
    {
        if (state.ScrollRaw >= 0f && state.ScrollRaw <= max)
        {
            return;
        }

        var clamped = Math.Clamp(state.ScrollRaw, 0f, max);
        if (MathF.Abs(state.ScrollRaw - clamped) > SettleDistance)
        {
            StartSpring(ref state, clamped, Look.Spring);
            return;
        }

        state.ScrollRaw = clamped;
    }

    private void StartSpring(ref SlotState state, float target, SpringSpec spec)
    {
        if (Look.ReduceMotion)
        {
            state.ScrollRaw = target;
            state.ScrollSpeed = 0f;
            state.ScrollMode = ScrollMode.Idle;
            return;
        }

        state.ScrollSpring.Start(state.ScrollRaw, state.ScrollSpeed, target, spec);
        state.ScrollMode = ScrollMode.Springing;
    }

    private void DragScroll(ref SlotState state, float movement)
    {
        state.ScrollRaw -= movement;
        if (DeltaSeconds > 0f)
        {
            var instant = -movement / DeltaSeconds;
            state.ScrollSpeed += (instant - state.ScrollSpeed) * VelocitySmoothing;
        }

        state.ScrollMode = ScrollMode.Dragging;
    }

    private void ReleaseDrag(ref SlotState state)
    {
        var max = state.ScrollMax;
        if (state.ScrollSnap > 0f)
        {
            StartSpring(ref state, ScrollMath.SnapTarget(ScrollMath.Projected(state.ScrollRaw, state.ScrollSpeed), state.ScrollSnap, max), Look.Spring);
            return;
        }

        if (state.ScrollRaw < 0f || state.ScrollRaw > max)
        {
            StartSpring(ref state, Math.Clamp(state.ScrollRaw, 0f, max), Look.Spring);
            return;
        }

        if (ScrollPhysics.IsResting(state.ScrollSpeed))
        {
            state.ScrollSpeed = 0f;
            state.ScrollMode = ScrollMode.Idle;
            return;
        }

        state.ScrollMode = ScrollMode.Coasting;
    }

    private static bool CanWheel(in SlotState state, float notches)
    {
        var basis = TargetOffset(in state);
        return notches > 0f ? basis > SettleDistance : basis < state.ScrollMax - SettleDistance;
    }

    private static float TargetOffset(in SlotState state) => state.ScrollMode == ScrollMode.Springing ? state.ScrollSpring.Target : state.ScrollRaw;

    private void ApplyWheel(ref SlotState state, float notches)
    {
        var max = state.ScrollMax;
        var basis = TargetOffset(in state);
        if (state.ScrollSnap <= 0f)
        {
            StartSpring(ref state, Math.Clamp(basis - notches * WheelStep * Scale, 0f, max), Look.FastSpring);
            return;
        }

        var pages = ScrollMath.WholeNotches(ref state.WheelNotches, notches);
        if (pages == 0f)
        {
            return;
        }

        StartSpring(ref state, Math.Clamp(ScrollMath.SnapTarget(basis, state.ScrollSnap, max) - pages * state.ScrollSnap, 0f, max), Look.FastSpring);
    }

    private void ScrollBy(ref SlotState state, float shift)
    {
        StartSpring(ref state, Math.Clamp(TargetOffset(in state) + shift, 0f, state.ScrollMax), Look.Spring);
    }

    private void StopCoasting(int node)
    {
        if (node < 0)
        {
            return;
        }

        ref var state = ref slots[nodeSlots[node]];
        if (state.ScrollMode != ScrollMode.Coasting)
        {
            return;
        }

        state.ScrollSpeed = 0f;
        state.ScrollMode = ScrollMode.Idle;
    }

    private static float Component(Vector2 value, Axis axis) => axis == Axis.Horizontal ? value.X : value.Y;

    private static Vector2 Along(Axis axis, float value) => axis == Axis.Horizontal ? new Vector2(value, 0f) : new Vector2(0f, value);
}
