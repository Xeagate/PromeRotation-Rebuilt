using System;
using System.Numerics;

namespace Glasswork.Surfaces;

public sealed partial class Surface
{
    private void ResolveMotion()
    {
        var reduceMotion = Look.ReduceMotion;
        var slideDistance = SlideDistance * Scale;
        animatedRects[0] = rects[0];
        transforms[0] = NodeTransform.Identity;
        finalRects[0] = Snap(rects[0]);
        clips[0] = Rect.FromSize(Vector2.Zero, Size);
        for (var node = 1; node < nodeCount; node++)
        {
            var parentNode = parents[node];
            ref var state = ref slots[nodeSlots[node]];
            ref var style = ref styles[node];
            var scrollShift = layoutStyles[node].Absolute ? Vector2.Zero : scrollOffsets[parentNode];
            AnimateRect(ref state, style.Animate, rects[node].Min - rects[parentNode].Min + scrollShift, rects[node].Size, reduceMotion);
            var animated = Rect.FromSize(animatedRects[parentNode].Min + new Vector2(state.X.Current, state.Y.Current) - scrollShift, new Vector2(state.Width.Current, state.Height.Current));
            animatedRects[node] = animated;
            var parentTransform = transforms[parentNode];
            var center = parentTransform.Apply(animated).Center;
            var scaleFactor = 1f;
            var opacityFactor = 1f;
            var offset = Vector2.Zero;
            if (state.Has(SlotFlags.Entering))
            {
                AdvanceEntering(ref state, animated.Size, slideDistance, reduceMotion, out scaleFactor, out offset, out opacityFactor);
            }

            state.BakedScale = scaleFactor;
            state.BakedOffset = offset;
            state.BakedOpacity = opacityFactor;
            state.BakedCenter = center;
            transforms[node] = parentTransform.Then(scaleFactor, center, offset, style.Opacity * opacityFactor);
            finalRects[node] = Snap(transforms[node].Apply(animated));
            ResolveMatch(node, parentNode, ref state);
            clips[node] = ClipsChildren(parentNode) ? clips[parentNode].Intersect(finalRects[parentNode]) : clips[parentNode];
        }

        ResolveTilts();
    }

    private void AnimateRect(ref SlotState state, SpringSpec? animate, Vector2 relative, Vector2 size, bool reduceMotion)
    {
        if (animate.HasValue && !reduceMotion && !state.Has(SlotFlags.Created))
        {
            var spec = animate.Value;
            state.X.Retarget(relative.X, spec);
            state.Y.Retarget(relative.Y, spec);
            state.Width.Retarget(size.X, spec);
            state.Height.Retarget(size.Y, spec);
            state.X.Advance(DeltaSeconds);
            state.Y.Advance(DeltaSeconds);
            state.Width.Advance(DeltaSeconds);
            state.Height.Advance(DeltaSeconds);
            return;
        }

        state.X.Snap(relative.X);
        state.Y.Snap(relative.Y);
        state.Width.Snap(size.X);
        state.Height.Snap(size.Y);
    }

    private void AdvanceEntering(ref SlotState state, Vector2 size, float slideDistance, bool reduceMotion, out float scaleFactor, out Vector2 offset, out float opacityFactor)
    {
        state.TransitionTime = state.TransitionSeconds > 0f && !reduceMotion ? MathF.Min(1f, state.TransitionTime + DeltaSeconds / state.TransitionSeconds) : 1f;
        var eased = TransitionMath.Progress(state.TransitionTime * state.TransitionSeconds, state.TransitionSeconds);
        scaleFactor = TransitionMath.Scale(state.Transition, eased, true);
        offset = TransitionMath.Offset(state.Transition, eased, true, size, slideDistance);
        opacityFactor = TransitionMath.Opacity(state.Transition, eased, true);
        if (state.TransitionTime >= 1f)
        {
            state.Flags &= ~SlotFlags.Entering;
        }
    }

    private void SweepSlots()
    {
        PairMatches();
        var reduceMotion = Look.ReduceMotion;
        var highWater = slots.HighWater;
        for (var slot = 0; slot < highWater; slot++)
        {
            if (!slots.IsLive(slot))
            {
                continue;
            }

            ref var state = ref slots[slot];
            if (state.DeclaredFrame == stamp || state.Has(SlotFlags.Exiting))
            {
                continue;
            }

            if (reduceMotion || state.Transition == TransitionKind.None || state.LastOpCount == 0 || state.Has(SlotFlags.Matched) || CoveredByVanishedAncestor(state.Parent))
            {
                continue;
            }

            StartExit(ref state);
        }

        for (var slot = 0; slot < highWater; slot++)
        {
            if (!slots.IsLive(slot))
            {
                continue;
            }

            ref var state = ref slots[slot];
            if (state.DeclaredFrame != stamp && !state.Has(SlotFlags.Exiting))
            {
                slots.Release(slot);
            }
        }

        exitingCount = 0;
        for (var slot = 0; slot < highWater; slot++)
        {
            if (!slots.IsLive(slot))
            {
                continue;
            }

            ref var state = ref slots[slot];
            if (!state.Has(SlotFlags.Exiting))
            {
                continue;
            }

            state.TransitionTime = state.TransitionSeconds > 0f && !reduceMotion ? state.TransitionTime + DeltaSeconds / state.TransitionSeconds : 1f;
            if (state.TransitionTime >= 1f)
            {
                ReleaseFrozen(slot);
                slots.Release(slot);
                continue;
            }

            exitingCount++;
        }

        AdvanceFlights();
    }

    private bool CoveredByVanishedAncestor(int ancestor)
    {
        while (ancestor >= 0 && slots.IsLive(ancestor))
        {
            ref var state = ref slots[ancestor];
            if (state.DeclaredFrame == stamp)
            {
                return false;
            }

            if (state.Has(SlotFlags.Exiting) || state.Has(SlotFlags.Matched) || (state.Transition != TransitionKind.None && state.LastOpCount > 0))
            {
                return true;
            }

            ancestor = state.Parent;
        }

        return false;
    }

    private void StartExit(ref SlotState state)
    {
        frozen.Freeze(new ReadOnlySpan<DrawOp>(ops, state.LastOpStart, state.LastOpCount), new ReadOnlySpan<char>(previousChars, 0, previousCharCount),
            out state.FrozenOpStart, out state.FrozenCharStart);
        state.FrozenOpCount = state.LastOpCount;
        state.FrozenCharCount = frozen.CharCount - state.FrozenCharStart;
        HideMatchedInside(in state);
        state.FrozenRect = state.LastRect;
        state.TransitionTime = state.Has(SlotFlags.Entering) ? 1f - state.TransitionTime : 0f;
        state.Flags = (state.Flags & ~SlotFlags.Entering) | SlotFlags.Exiting;
    }

    private void ReleaseFrozen(int slot)
    {
        ref var state = ref slots[slot];
        if (state.FrozenOpCount == 0)
        {
            return;
        }

        var opStart = state.FrozenOpStart;
        var opLength = state.FrozenOpCount;
        var charStart = state.FrozenCharStart;
        var charLength = state.FrozenCharCount;
        state.FrozenOpCount = 0;
        state.FrozenCharCount = 0;
        ReleaseArena(opStart, opLength, charStart, charLength);
    }

    private bool ClipsChildren(int node) => node != 0 && (styles[node].Clip || kinds[node] == NodeKind.Scroll);

    private static Rect Snap(Rect rect) => new(Round(rect.Min), Round(rect.Max));

    // Half up, as FlexLayout snaps, so an animated rect that has settled lands on the solver's own pixels.
    private static Vector2 Round(Vector2 value) => new(MathF.Floor(value.X + 0.5f), MathF.Floor(value.Y + 0.5f));
}
