using System;

namespace Glasswork.Effects;

/// <summary>
/// The timing and the shape of a shimmer's highlight band, pure so it is tested without ImGui. In each period the band
/// sweeps for the first three quarters, eased in and out, from fully before the span to fully past it, then waits out
/// the last quarter past the span's far edge, so it never pops in or out over the content and every sweep starts from
/// rest. Skeleton placeholders and shimmering text read it on the frame clock.
/// </summary>
public static class ShimmerMath
{
    /// <summary>The seconds one sweep and the pause after it take together.</summary>
    public const float PeriodSeconds = 1.6f;

    private const float SweepFraction = 0.75f;

    /// <summary>
    /// Where the band's centre sits across a span of <paramref name="span"/> units at <paramref name="time"/> seconds:
    /// half a band before the span's start when a period begins, half a band past its end once the sweep is done, and
    /// there until the next period. A period that is not a positive number holds the band before the start, so the
    /// span shows no highlight.
    /// </summary>
    public static float BandCenter(double time, float span, float bandWidth, float periodSeconds = PeriodSeconds)
    {
        var half = bandWidth > 0f ? bandWidth * 0.5f : 0f;
        var length = span > 0f ? span : 0f;
        if (!(periodSeconds > 0f) || !float.IsFinite(periodSeconds) || !double.IsFinite(time))
        {
            return -half;
        }

        var phase = time % periodSeconds;
        if (phase < 0d)
        {
            phase += periodSeconds;
        }

        var progress = (float)(phase / (periodSeconds * SweepFraction));
        if (progress >= 1f)
        {
            return length + half;
        }

        return -half + (length + half * 2f) * Easing.SmoothStep(progress);
    }

    /// <summary>
    /// How bright the band is <paramref name="distance"/> units from its centre: 1 at the centre, falling on a
    /// smoothstep to 0 at half of <paramref name="bandWidth"/> either side, and 0 beyond it or for a band without width.
    /// </summary>
    public static float Intensity(float distance, float bandWidth)
    {
        var half = bandWidth * 0.5f;
        if (!(half > 0f))
        {
            return 0f;
        }

        var remaining = 1f - MathF.Abs(distance) / half;
        if (!(remaining > 0f))
        {
            return 0f;
        }

        return remaining * remaining * (3f - 2f * remaining);
    }
}
