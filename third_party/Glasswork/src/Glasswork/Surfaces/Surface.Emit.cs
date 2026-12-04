using System;
using System.Numerics;
using Glasswork.Layout;

namespace Glasswork.Surfaces;

public sealed partial class Surface
{
    private const float IndicatorThickness = 3f;
    private const float IndicatorInset = 2f;
    private const float IndicatorAlpha = 0.5f;
    private const float IndicatorVisible = 0.01f;
    private const int InitialGhostCapacity = 16;
    private const int LostAnchor = -1;
    private const int CarriedAnchor = -2;

    private PaintRecord[] paintRecords = [];
    private GhostPlacement[] ghosts = new GhostPlacement[InitialGhostCapacity];
    private int ghostCount;

    private void Emit()
    {
        opCount = 0;
        PlaceGhosts();
        PushClip(Rect.FromSize(Vector2.Zero, Size), Corners.Zero, Look.CornerStyle);
        EmitNode(0, 0);
        EmitGhosts(LostAnchor, 0, int.MaxValue);
        EmitFlights();
        PopClip();
    }

    private void EmitNode(int node, int siblingIndex)
    {
        RecordPlace(node, siblingIndex);
        var start = opCount;
        var rect = finalRects[node];
        var opacity = transforms[node].Opacity;
        ref var style = ref styles[node];
        var radius = FlightRadius(node, style.Radius.Scaled(Scale)).Clamped(rect.Size);
        var cornerStyle = style.CornerStyle ?? Look.CornerStyle;
        var tilt = EnterNode(node, rect, radius, cornerStyle, opacity);
        EmitDecoration(rect, ref style, radius, cornerStyle, opacity);
        EmitLeaf(node, rect, radius, cornerStyle, opacity);
        var clipsChildren = ClipsChildren(node);
        if (clipsChildren)
        {
            PushClip(rect, radius, cornerStyle);
        }

        var fades = EmitFadeStart(node, rect);
        var childIndex = 0;
        var raised = false;
        for (var child = firstChildren[node]; child >= 0; child = nextSiblings[child])
        {
            EmitGhosts(node, childIndex, childIndex);
            if (IsRaised(child))
            {
                raised = true;
            }
            else
            {
                EmitChild(child, childIndex);
            }

            childIndex++;
        }

        EmitGhosts(node, childIndex, int.MaxValue);
        if (raised)
        {
            EmitRaised(node);
        }

        if (fades)
        {
            EmitFadeEnd();
        }

        if (kinds[node] == NodeKind.Scroll)
        {
            EmitIndicator(node, rect, opacity);
        }

        if (clipsChildren)
        {
            PopClip();
        }

        if (nodeKeys[node] == focusedKey && input.NavVisible)
        {
            EmitFocusRing(rect, radius, cornerStyle, opacity);
        }

        LeaveNode(in tilt);
        ref var state = ref slots[nodeSlots[node]];
        state.LastOpStart = start;
        state.LastOpCount = opCount - start;
        state.LastRect = rect;
        state.LastClip = clips[node];
    }

    private void EmitDecoration(Rect rect, ref BoxStyle style, Corners radius, CornerStyle cornerStyle, float opacity)
    {
        if (style.Shadow.IsVisible && (style.ShadowBlur > 0f || style.ShadowOffset != Vector2.Zero))
        {
            var shadow = Shape(DrawOpKind.Shadow, rect, radius, cornerStyle, style.Shadow.MultiplyAlpha(opacity));
            shadow.Thickness = style.ShadowBlur * Scale;
            shadow.Offset = style.ShadowOffset * Scale;
            Append(in shadow);
        }

        EmitAmbient(rect, ref style, radius, cornerStyle, opacity);
        if (style.Fill.IsVisible)
        {
            var fill = Shape(DrawOpKind.Fill, rect, radius, cornerStyle, style.Fill.MultiplyAlpha(opacity));
            Append(in fill);
        }

        if (style.Background.Kind != MaterialKind.None)
        {
            var material = Shape(DrawOpKind.Material, rect, radius, cornerStyle, Color.White.WithAlpha(opacity));
            material.Material = style.Background;
            Append(in material);
        }

        if (style.Border.IsVisible && style.BorderWidth > 0f)
        {
            var border = Shape(DrawOpKind.Border, rect, radius, cornerStyle, style.Border.MultiplyAlpha(opacity));
            border.Thickness = style.BorderWidth * Scale;
            Append(in border);
        }
    }

    private void EmitLeaf(int node, Rect rect, Corners radius, CornerStyle cornerStyle, float opacity)
    {
        ref var leaf = ref leaves[node];
        switch (kinds[node])
        {
            case NodeKind.Text:
            case NodeKind.Icon:
                var text = Shape(kinds[node] == NodeKind.Text ? DrawOpKind.Text : DrawOpKind.Icon, rect, Corners.Zero, cornerStyle, leaf.Color.MultiplyAlpha(opacity));
                text.TextStart = leaf.Info.TextStart;
                text.TextLength = leaf.Info.TextLength;
                text.Style = leaf.Info.Style;
                text.Align = leaf.Info.Align;
                text.MaxLines = leaf.Info.MaxLines;
                text.Truncation = leaf.Info.Truncation;
                text.Thickness = leaf.Info.IconSize * Scale;
                text.Scale = ContentScale(node, rect);
                Append(in text);
                break;
            case NodeKind.Image:
                var image = Shape(DrawOpKind.Image, rect, radius, cornerStyle, leaf.Color.MultiplyAlpha(opacity));
                image.Texture = leaf.Texture;
                image.Uv = leaf.Uv;
                Append(in image);
                break;
            case NodeKind.Arc:
                var arc = Shape(DrawOpKind.Arc, rect, Corners.Zero, cornerStyle, leaf.Color.MultiplyAlpha(opacity));
                arc.Thickness = leaf.Thickness * Scale;
                arc.StartAngle = leaf.StartAngle;
                arc.EndAngle = leaf.EndAngle;
                Append(in arc);
                break;
            case NodeKind.Embed:
                var slot = Shape(DrawOpKind.EmbedSlot, rect, Corners.Zero, cornerStyle, Color.Transparent);
                slot.Clip = clips[node];
                Append(in slot);
                break;
            case NodeKind.Skeleton:
                var skeleton = Shape(DrawOpKind.Shimmer, rect, radius, cornerStyle, Color.White.WithAlpha(opacity));
                skeleton.SweepArea = Rect.FromSize(Vector2.Zero, Size);
                skeleton.SweepTime = Time;
                Append(in skeleton);
                break;
        }
    }

    // Snapping a scaled rect's edges to whole pixels takes up to a pixel off its width, so the scale is read back from
    // the rect: its width over the laid-out width, which makes Rect.Width / Scale exactly the width the text measured.
    private float ContentScale(int node, Rect rect)
    {
        var scale = transforms[node].Scale;
        if (scale >= 1f)
        {
            return 1f;
        }

        var laidOut = animatedRects[node].Width;
        return laidOut > 0f ? rect.Width / laidOut : scale;
    }

    private void EmitIndicator(int node, Rect rect, float opacity)
    {
        ref var state = ref slots[nodeSlots[node]];
        var fade = state.Indicator.Current;
        if (fade <= IndicatorVisible)
        {
            return;
        }

        var thickness = IndicatorThickness * Scale;
        var thumb = ScrollMath.Indicator(rect, state.ScrollAxis, state.ScrollContent, state.ScrollApplied, thickness, IndicatorInset * Scale);
        if (thumb.IsEmpty)
        {
            return;
        }

        var color = Look.SecondaryLabel.MultiplyAlpha(IndicatorAlpha * fade * opacity);
        var op = Shape(DrawOpKind.Fill, thumb, Corners.All(thickness * 0.5f), CornerStyle.Circular, color);
        Append(in op);
    }

    private bool EmitFadeStart(int node, Rect rect)
    {
        if (kinds[node] != NodeKind.Scroll || !(styles[node].EdgeFade > 0f))
        {
            return false;
        }

        ref var state = ref slots[nodeSlots[node]];
        var before = Component(scrollOffsets[node], state.ScrollAxis);
        var after = state.ScrollMax - before;
        var fade = Shape(DrawOpKind.BeginFade, rect, Corners.Zero, Look.CornerStyle, Color.Transparent);
        fade.Thickness = styles[node].EdgeFade * Scale;
        fade.FadeRoom = state.ScrollAxis == Axis.Horizontal ? new Insets(0f, after, 0f, before) : new Insets(before, 0f, after, 0f);
        Append(in fade);
        return true;
    }

    private void EmitFadeEnd()
    {
        var op = default(DrawOp);
        op.Kind = DrawOpKind.EndFade;
        Append(in op);
    }

    private void EmitFocusRing(Rect rect, Corners radius, CornerStyle cornerStyle, float opacity)
    {
        var gap = FocusRingGap * Scale;
        var ringRadius = new Corners(radius.TopLeft + gap, radius.TopRight + gap, radius.BottomRight + gap, radius.BottomLeft + gap);
        var ring = Shape(DrawOpKind.Border, rect.Inflate(gap), ringRadius, cornerStyle, Look.FocusRing.MultiplyAlpha(opacity));
        ring.Thickness = Look.FocusRingThickness * Scale;
        Append(in ring);
    }

    private void RecordPlace(int node, int siblingIndex)
    {
        var parent = parents[node];
        paintRecords[nodeSlots[node]] = parent < 0
            ? new PaintRecord(nodeKeys[node], 0UL, -1, 0, false)
            : new PaintRecord(nodeKeys[node], nodeKeys[parent], nodeSlots[parent], siblingIndex, false);
    }

    private void PlaceGhosts()
    {
        ghostCount = 0;
        if (paintRecords.Length < slots.Capacity)
        {
            Array.Resize(ref paintRecords, slots.Capacity);
        }

        if (exitingCount == 0)
        {
            return;
        }

        var highWater = slots.HighWater;
        for (var slot = 0; slot < highWater; slot++)
        {
            if (!slots.IsLive(slot))
            {
                continue;
            }

            ref var state = ref slots[slot];
            if (!state.Has(SlotFlags.Exiting) || state.FrozenOpCount == 0)
            {
                continue;
            }

            var anchor = AnchorOf(slot);
            if (anchor == CarriedAnchor)
            {
                continue;
            }

            if (ghostCount == ghosts.Length)
            {
                Array.Resize(ref ghosts, ghosts.Length * 2);
            }

            ghosts[ghostCount++] = new GhostPlacement(slot, anchor, paintRecords[slot].SiblingIndex);
        }
    }

    // A ghost paints among its parent's children, where it sat when it was last declared. A parent that went away with
    // no transition of its own leaves its record behind until its slot is declared again, so the ghost climbs to the
    // nearest node declared this frame and keeps that place from then on. A parent that is exiting holds the ghost in
    // its own frozen copy, so the ghost stops painting itself for good.
    private int AnchorOf(int slot)
    {
        ref var record = ref paintRecords[slot];
        if (record.Carried)
        {
            return CarriedAnchor;
        }

        var parentKey = record.ParentKey;
        var parentSlot = record.ParentSlot;
        var position = record.SiblingIndex;
        for (var step = 0; parentSlot >= 0 && step < paintRecords.Length; step++)
        {
            var anchor = NodeOf(parentKey);
            if (anchor >= 0)
            {
                record = new PaintRecord(record.Key, parentKey, parentSlot, position, false);
                return anchor;
            }

            if (slots.IsLive(parentSlot) && slots[parentSlot].Key == parentKey && slots[parentSlot].Has(SlotFlags.Exiting))
            {
                record = new PaintRecord(record.Key, parentKey, parentSlot, position, true);
                return CarriedAnchor;
            }

            ref readonly var parentRecord = ref paintRecords[parentSlot];
            if (parentRecord.Key != parentKey)
            {
                break;
            }

            parentKey = parentRecord.ParentKey;
            parentSlot = parentRecord.ParentSlot;
            position = parentRecord.SiblingIndex;
        }

        return LostAnchor;
    }

    private void EmitGhosts(int anchor, int firstPosition, int lastPosition)
    {
        for (var index = 0; index < ghostCount; index++)
        {
            ref readonly var ghost = ref ghosts[index];
            if (ghost.Anchor == anchor && ghost.Position >= firstPosition && ghost.Position <= lastPosition)
            {
                EmitGhost(ghost.Slot);
            }
        }
    }

    private void EmitGhost(int slot)
    {
        ref var state = ref slots[slot];
        var eased = TransitionMath.Progress(state.TransitionTime * state.TransitionSeconds, state.TransitionSeconds);
        var exitScale = TransitionMath.Scale(state.Transition, eased, false);
        var exitOffset = TransitionMath.Offset(state.Transition, eased, false, state.FrozenRect.Size, SlideDistance * Scale);
        var exitOpacity = TransitionMath.Opacity(state.Transition, eased, false);
        var alphaFactor = state.BakedOpacity > 0f ? exitOpacity / state.BakedOpacity : 0f;
        PushClip(state.LastClip, Corners.Zero, Look.CornerStyle);
        var source = frozen.Ops(state.FrozenOpStart, state.FrozenOpCount);
        for (var index = 0; index < source.Length; index++)
        {
            var op = source[index];
            if (op.Kind == DrawOpKind.EmbedSlot)
            {
                continue;
            }

            op.Rect = new Rect(Retransform(op.Rect.Min, in state, exitScale, exitOffset), Retransform(op.Rect.Max, in state, exitScale, exitOffset));
            op.Color = op.Color.MultiplyAlpha(alphaFactor);
            if (op.Kind is DrawOpKind.Text or DrawOpKind.Icon)
            {
                op.TextStart = AppendChars(frozen.Chars(op.TextStart, op.TextLength));
                op.Scale = (op.Scale > 0f ? op.Scale : 1f) * exitScale / state.BakedScale;
            }

            Append(in op);
        }

        PopClip();
    }

    private static Vector2 Retransform(Vector2 point, in SlotState state, float exitScale, Vector2 exitOffset)
    {
        var center = state.BakedCenter;
        var unbaked = (point - state.BakedOffset - center) / state.BakedScale + center;
        return (unbaked - center) * exitScale + center + exitOffset;
    }

    private void PushClip(Rect rect, Corners radius, CornerStyle cornerStyle)
    {
        var op = Shape(DrawOpKind.PushClip, rect, radius, cornerStyle, Color.Transparent);
        Append(in op);
    }

    private void PopClip()
    {
        var op = default(DrawOp);
        op.Kind = DrawOpKind.PopClip;
        Append(in op);
    }

    private void Append(in DrawOp op)
    {
        if (opCount == ops.Length)
        {
            Array.Resize(ref ops, ops.Length * 2);
        }

        ops[opCount] = op;
        ops[opCount++].Depth = emitDepth;
    }

    private static DrawOp Shape(DrawOpKind kind, Rect rect, Corners radius, CornerStyle cornerStyle, Color color)
    {
        var op = default(DrawOp);
        op.Kind = kind;
        op.Rect = rect;
        op.Radius = radius;
        op.CornerStyle = cornerStyle;
        op.Color = color;
        return op;
    }

    private readonly record struct PaintRecord(ulong Key, ulong ParentKey, int ParentSlot, int SiblingIndex, bool Carried);

    private readonly record struct GhostPlacement(int Slot, int Anchor, int Position);
}
