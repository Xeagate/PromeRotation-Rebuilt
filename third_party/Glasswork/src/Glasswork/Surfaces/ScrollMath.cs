using System;
using System.Numerics;
using Glasswork.Layout;

namespace Glasswork.Surfaces;

internal static class ScrollMath
{
    private const float MillisecondsPerSecond = 1000f;
    private const float MinimumThumbLengths = 3f;

    // Touchpads report a notch in fractions whose float sum falls a few ulps short of the whole.
    private const float NotchTolerance = 0.001f;

    // A fling at v pixels per second decaying by rate^ms travels v / (-1000 ln rate) pixels in all.
    public static readonly float ProjectionSeconds = -1f / (MillisecondsPerSecond * MathF.Log(ScrollPhysics.DecelerationRate));

    public static float Projected(float offset, float velocity) => offset + velocity * ProjectionSeconds;

    public static float SnapTarget(float projected, float snap, float maxOffset)
    {
        var clamped = Math.Clamp(projected, 0f, maxOffset);
        if (snap <= 0f)
        {
            return clamped;
        }

        return Math.Clamp(MathF.Round(clamped / snap) * snap, 0f, maxOffset);
    }

    public static float WholeNotches(ref float accumulated, float notches)
    {
        if (MathF.Sign(notches) != MathF.Sign(accumulated))
        {
            accumulated = 0f;
        }

        accumulated += notches;
        var whole = MathF.Truncate(accumulated + MathF.CopySign(NotchTolerance, accumulated));
        accumulated -= whole;
        return whole;
    }

    public static float RubberBanded(float raw, float maxOffset, float viewport)
    {
        if (raw < 0f)
        {
            return -ScrollPhysics.RubberBand(-raw, viewport);
        }

        if (raw > maxOffset)
        {
            return maxOffset + ScrollPhysics.RubberBand(raw - maxOffset, viewport);
        }

        return raw;
    }

    public static Rect Indicator(Rect viewport, Axis axis, float contentLength, float offset, float thickness, float inset)
    {
        var viewportLength = axis == Axis.Horizontal ? viewport.Width : viewport.Height;
        if (contentLength <= viewportLength || viewportLength <= 0f)
        {
            return Rect.Empty;
        }

        var trackLength = viewportLength - 2f * inset;
        var thumbLength = Math.Clamp(trackLength * viewportLength / contentLength, MathF.Min(trackLength, thickness * MinimumThumbLengths), trackLength);
        var fraction = Math.Clamp(offset / (contentLength - viewportLength), 0f, 1f);
        var thumbStart = inset + (trackLength - thumbLength) * fraction;
        if (axis == Axis.Horizontal)
        {
            var top = viewport.Max.Y - inset - thickness;
            return new Rect(new Vector2(viewport.Min.X + thumbStart, top), new Vector2(viewport.Min.X + thumbStart + thumbLength, top + thickness));
        }

        var left = viewport.Max.X - inset - thickness;
        return new Rect(new Vector2(left, viewport.Min.Y + thumbStart), new Vector2(left + thickness, viewport.Min.Y + thumbStart + thumbLength));
    }
}
