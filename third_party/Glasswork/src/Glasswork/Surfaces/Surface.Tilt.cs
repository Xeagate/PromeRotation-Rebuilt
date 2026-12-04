using System.Numerics;
using Glasswork.Effects;

namespace Glasswork.Surfaces;

public sealed partial class Surface
{
    private const int UnresolvedHit = -2;

    private int emitTiltDepth;
    private float emitDepth;

    // A tilted node is hovered while the pointer is over it or over anything inside it, whatever covers that inside the
    // node, so a card full of buttons keeps turning while the pointer crosses them; something drawn over the node from
    // outside it takes the hover away, as it would from a pressable.
    private void ResolveTilts()
    {
        emitTiltDepth = 0;
        emitDepth = 0f;
        var hit = UnresolvedHit;
        var reduceMotion = Look.ReduceMotion;
        for (var node = 1; node < nodeCount; node++)
        {
            if (styles[node].Tilt is not { } tilt)
            {
                continue;
            }

            ref var state = ref slots[nodeSlots[node]];
            if (reduceMotion)
            {
                state.TiltPitch.Snap(0f);
                state.TiltYaw.Snap(0f);
                state.TiltHover.Snap(0f);
                continue;
            }

            if (hit == UnresolvedHit)
            {
                hit = input.PointerInside || phase != PointerPhase.Idle ? HitTest(input.Pointer) : -1;
            }

            var hovered = hit >= 0 && IsAncestorOrSelf(node, hit);
            var target = hovered ? TiltMath.Angles(finalRects[node], input.Pointer, tilt.WithDefaults().MaxDegrees) : Vector2.Zero;
            SpringToward(ref state.TiltPitch, target.X);
            SpringToward(ref state.TiltYaw, target.Y);
            SpringToward(ref state.TiltHover, hovered ? 1f : 0f);
        }
    }

    private void SpringToward(ref SpringValue spring, float target)
    {
        spring.Retarget(target, Look.Spring);
        spring.Advance(DeltaSeconds);
    }

    // Before a node's ops: it records the corners it paints with, for a matched transition that starts from it. Inside
    // a tilt, a node adds its own depth to its parent's; the outermost tilted node opens the tilt at depth 0 and a tilt
    // inside it is left flat. The saved depth comes back when the node's ops are done.
    private TiltEmission EnterNode(int node, Rect rect, Corners radius, CornerStyle cornerStyle, float opacity)
    {
        slots[nodeSlots[node]].LastRadius = radius;
        var saved = emitDepth;
        ref var style = ref styles[node];
        if (emitTiltDepth > 0)
        {
            emitDepth = saved + style.Depth;
            return new TiltEmission(false, saved);
        }

        if (style.Tilt is not { } tilt || Look.ReduceMotion)
        {
            return new TiltEmission(false, saved);
        }

        var spec = tilt.WithDefaults();
        ref var state = ref slots[nodeSlots[node]];
        var angles = new Vector2(state.TiltPitch.Current, state.TiltYaw.Current);
        var hover = state.TiltHover.Current;
        var sheen = spec.Sheen > 0f && !Look.IncreaseContrast ? spec.Sheen * hover * opacity : 0f;
        emitDepth = 0f;
        var open = Shape(DrawOpKind.BeginTilt, rect, radius, cornerStyle, Color.White.WithAlpha(sheen));
        open.StartAngle = angles.X;
        open.EndAngle = angles.Y;
        open.Scale = 1f + (spec.Lift - 1f) * hover;
        open.Thickness = spec.Parallax * Scale;
        open.Offset = TiltMath.Focus(rect, angles, spec.MaxDegrees) - rect.Center;
        Append(in open);
        emitTiltDepth++;
        return new TiltEmission(true, saved);
    }

    private void LeaveNode(in TiltEmission emission)
    {
        if (emission.Opened)
        {
            var close = default(DrawOp);
            close.Kind = DrawOpKind.EndTilt;
            Append(in close);
            emitTiltDepth--;
        }

        emitDepth = emission.SavedDepth;
    }

    private readonly record struct TiltEmission(bool Opened, float SavedDepth);
}
