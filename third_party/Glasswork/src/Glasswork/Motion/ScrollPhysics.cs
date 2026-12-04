using System;

namespace Glasswork;

/// <summary>The feel of a scroll container between frames: momentum that decays per millisecond, a rubber band past the edges, the in-bounds range and the rest threshold. Pure functions; the surface keeps the offset and the velocity.</summary>
public static class ScrollPhysics
{
    /// <summary>The fraction of its velocity a fling keeps after one millisecond: 0.998, the normal deceleration rate of the scroll views people are used to.</summary>
    public const float DecelerationRate = 0.998f;

    /// <summary>How stiff the rubber band is: the slope of the compression right at the edge, before it flattens toward the dimension.</summary>
    public const float RubberBandCoefficient = 0.55f;

    /// <summary>The speed in pixels per second under which a scroll counts as stopped.</summary>
    public const float RestingVelocity = 2f;

    private const float MillisecondsPerSecond = 1000f;

    /// <summary>The velocity left after <paramref name="deltaSeconds"/> of coasting: the velocity times <paramref name="rate"/> to the power of the elapsed milliseconds, so a frame of any length lands on the same curve. A step of zero or less leaves the velocity alone; a rate of zero or less stops it.</summary>
    public static float Decelerate(float velocity, float deltaSeconds, float rate = DecelerationRate)
    {
        if (deltaSeconds <= 0f)
        {
            return velocity;
        }

        if (rate <= 0f)
        {
            return 0f;
        }

        return velocity * MathF.Pow(rate, deltaSeconds * MillisecondsPerSecond);
    }

    /// <summary>How far content shows past an edge for an <paramref name="overshoot"/> dragged beyond it: the well-known (1 - 1 / (c * x / d + 1)) * d, which starts at slope <paramref name="coefficient"/> and never reaches <paramref name="dimension"/>, the viewport length on that axis. The sign of the overshoot is kept; a dimension or coefficient of zero or less gives no travel.</summary>
    public static float RubberBand(float overshoot, float dimension, float coefficient = RubberBandCoefficient)
    {
        if (dimension <= 0f || coefficient <= 0f)
        {
            return 0f;
        }

        var distance = MathF.Abs(overshoot);
        var compressed = (1f - 1f / (coefficient * distance / dimension + 1f)) * dimension;
        return overshoot < 0f ? -compressed : compressed;
    }

    /// <summary>The offset kept within [0, content - viewport]; the range is never negative, so content shorter than its viewport rests at zero.</summary>
    public static float Clamp(float offset, float contentLength, float viewportLength) =>
        Math.Clamp(offset, 0f, MathF.Max(0f, contentLength - viewportLength));

    /// <summary>True when the speed is under <see cref="RestingVelocity"/>, so the momentum can stop and the offset snap.</summary>
    public static bool IsResting(float velocity) => MathF.Abs(velocity) < RestingVelocity;
}
