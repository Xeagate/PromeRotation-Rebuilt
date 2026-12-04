using System;
using System.Numerics;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// A viewport that pans with a drag and zooms with the wheel about the pointer, for maps and pictures. The viewport is a
/// clipped pressable that fills its parent unless the style sizes it; the content goes in the returned scope's box, which
/// measures the content size times the zoom and sits at minus the offset times the zoom, so an image sized by the zoom
/// scales while text keeps its size by design. The content size and <see cref="PanZoomState.Offset"/> are logical content
/// units at zoom 1, and the surface scales them to pixels. The offset clamps so the content never leaves the viewport
/// showing empty space (smaller content centres); a drag past an edge follows a rubber band and springs back on release
/// on the Look's Spring. The viewport's size is read from last frame's rect, so the first frame declares the content
/// without clamping it.
/// </summary>
public static class PanZoom
{
    /// <summary>The zoom factor one wheel notch applies: a tenth in, or a tenth out for a notch the other way.</summary>
    public const float ZoomPerNotch = 1.1f;

    /// <summary>Declares the viewport and opens its content box; dispose the scope after declaring the content.</summary>
    public static PanZoomScope Begin(Surface surface, ref PanZoomState state, Vector2 contentSize, in BoxStyle style = default)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var viewportStyle = style;
        viewportStyle.Clip = true;
        if (viewportStyle.Width.Kind == DimensionKind.Auto)
        {
            viewportStyle.Width = Dimension.Fill();
        }

        if (viewportStyle.Height.Kind == DimensionKind.Auto)
        {
            viewportStyle.Height = Dimension.Fill();
        }

        var viewport = surface.Pressable(viewportStyle, out var input);
        var inner = viewportStyle.Padding.Scaled(surface.Scale).Inset(surface.LastRect(surface.KeyOf(viewport)));
        Update(surface, ref state, in input, contentSize, inner);
        var zoom = state.Zoom;
        var contentStyle = default(BoxStyle);
        contentStyle.Width = Dimension.Pixels(contentSize.X * zoom);
        contentStyle.Height = Dimension.Pixels(contentSize.Y * zoom);
        contentStyle.Offset = -state.Offset * zoom;
        return new PanZoomScope(viewport, surface.Box(contentStyle));
    }

    private static void Update(Surface surface, ref PanZoomState state, in NodeState input, Vector2 contentSize, Rect inner)
    {
        var scale = surface.Scale;
        var known = inner.Width > 0f && inner.Height > 0f;
        var visible = inner.Size / scale;
        state.Zoom = ClampZoom(state.Zoom, in state);
        if (input.Wheel.Y != 0f)
        {
            Zoom(ref state, input.Wheel.Y, known ? (surface.Pointer - inner.Min) / scale : Vector2.Zero);
        }

        var zoom = state.Zoom;
        if (input.Pressed)
        {
            state.RawOffset -= input.DragDelta / (scale * zoom);
            state.Velocity = Vector2.Zero;
            state.Offset = known ? Band(state.RawOffset, contentSize, visible / zoom) : state.RawOffset;
            return;
        }

        if (known)
        {
            Settle(ref state, Clamp(state.Offset, contentSize, visible / zoom), surface.Look, surface.DeltaSeconds);
        }

        state.RawOffset = state.Offset;
    }

    private static void Zoom(ref PanZoomState state, float notches, Vector2 pivot)
    {
        var zoom = state.Zoom;
        var target = ClampZoom(zoom * MathF.Pow(ZoomPerNotch, notches), in state);
        if (target == zoom)
        {
            return;
        }

        var anchor = state.Offset + pivot / zoom;
        var offset = anchor - pivot / target;
        state.RawOffset += offset - state.Offset;
        state.Offset = offset;
        state.Zoom = target;
    }

    private static void Settle(ref PanZoomState state, Vector2 target, Look look, float deltaSeconds)
    {
        if (look.ReduceMotion)
        {
            state.Offset = target;
            state.Velocity = Vector2.Zero;
            return;
        }

        state.Offset.X = Step(state.Offset.X, target.X, ref state.Velocity.X, look.Spring, deltaSeconds);
        state.Offset.Y = Step(state.Offset.Y, target.Y, ref state.Velocity.Y, look.Spring, deltaSeconds);
    }

    private static float Step(float current, float target, ref float velocity, SpringSpec spring, float deltaSeconds)
    {
        var (next, nextVelocity) = spring.Sample(deltaSeconds, current, target, velocity);
        if (MathF.Abs(next - target) < Motion.RestDistance && MathF.Abs(nextVelocity) < Motion.RestDistance * spring.NaturalFrequency)
        {
            velocity = 0f;
            return target;
        }

        velocity = nextVelocity;
        return next;
    }

    private static float ClampZoom(float zoom, in PanZoomState state)
    {
        var low = state.MinZoom;
        var high = MathF.Max(low, state.MaxZoom);
        return MathF.Min(MathF.Max(zoom, low), high);
    }

    private static Vector2 Clamp(Vector2 offset, Vector2 content, Vector2 visible) =>
        new(ClampAxis(offset.X, content.X, visible.X), ClampAxis(offset.Y, content.Y, visible.Y));

    private static Vector2 Band(Vector2 raw, Vector2 content, Vector2 visible) =>
        new(BandAxis(raw.X, content.X, visible.X), BandAxis(raw.Y, content.Y, visible.Y));

    private static float ClampAxis(float offset, float content, float visible)
    {
        if (content <= visible)
        {
            return (content - visible) * 0.5f;
        }

        return Math.Clamp(offset, 0f, content - visible);
    }

    private static float BandAxis(float raw, float content, float visible)
    {
        var clamped = ClampAxis(raw, content, visible);
        return clamped + ScrollPhysics.RubberBand(raw - clamped, visible);
    }
}
