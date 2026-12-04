using System;

namespace Glasswork;

/// <summary>Timing curves for progress-driven motion such as transitions and reveals; every curve clamps its input to 0 to 1.</summary>
public static class Easing
{
    // Penner's back easing overshoot: the curve peaks a tenth past the target.
    private const float BackOvershoot = 1.70158f;

    /// <summary>Progress unchanged.</summary>
    public static float Linear(float progress) => Clamp01(progress);

    /// <summary>The cubic Hermite blend 3t^2 - 2t^3: eases both ends with a flat start and finish.</summary>
    public static float SmoothStep(float progress)
    {
        var time = Clamp01(progress);
        return time * time * (3f - 2f * time);
    }

    /// <summary>Perlin's quintic blend 6t^5 - 15t^4 + 10t^3: flat at both ends with no kink in the curvature either.</summary>
    public static float SmootherStep(float progress)
    {
        var time = Clamp01(progress);
        return time * time * time * (time * (6f * time - 15f) + 10f);
    }

    /// <summary>Starts slowly and accelerates as a cube.</summary>
    public static float EaseInCubic(float progress)
    {
        var time = Clamp01(progress);
        return time * time * time;
    }

    /// <summary>Starts fast and decelerates as a cube.</summary>
    public static float EaseOutCubic(float progress)
    {
        var remaining = 1f - Clamp01(progress);
        return 1f - remaining * remaining * remaining;
    }

    /// <summary>Accelerates as a cube into the middle and decelerates out of it.</summary>
    public static float EaseInOutCubic(float progress)
    {
        var time = Clamp01(progress);
        if (time < 0.5f)
        {
            return 4f * time * time * time;
        }

        var remaining = 2f - 2f * time;
        return 1f - remaining * remaining * remaining * 0.5f;
    }

    /// <summary>Starts fast and decelerates as a fifth power, lingering near the end longer than the cubic.</summary>
    public static float EaseOutQuint(float progress)
    {
        var remaining = 1f - Clamp01(progress);
        var squared = remaining * remaining;
        return 1f - squared * squared * remaining;
    }

    /// <summary>Overshoots the target by about a tenth and comes back: the one bouncy curve, for games and playful reveals.</summary>
    public static float EaseOutBack(float progress)
    {
        var overshoot = Clamp01(progress) - 1f;
        return 1f + overshoot * overshoot * ((BackOvershoot + 1f) * overshoot + BackOvershoot);
    }

    /// <summary>The value a fraction of the way from <paramref name="from"/> to <paramref name="to"/>, unclamped.</summary>
    public static float Lerp(float from, float to, float amount) => from + (to - from) * amount;

    /// <summary>The value limited to 0 to 1.</summary>
    public static float Clamp01(float value) => Math.Clamp(value, 0f, 1f);

    /// <summary>The progress through the span from <paramref name="start"/> to <paramref name="end"/> at <paramref name="progress"/>: 0 before the span, 1 after it, for staggering one motion inside another.</summary>
    public static float Segment(float progress, float start, float end)
    {
        if (end <= start)
        {
            return progress >= end ? 1f : 0f;
        }

        return Clamp01((progress - start) / (end - start));
    }
}
