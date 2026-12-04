using System;

namespace Glasswork.Effects;

/// <summary>
/// The alpha an edge fade multiplies into content near the edges of a span, pure so it is tested without ImGui. Each
/// edge ramps on a smoothstep rather than a straight line, so the fade has no visible edge of its own.
/// </summary>
public static class EdgeFadeMath
{
    /// <summary>
    /// The multiplier for something at <paramref name="position"/> in the span from <paramref name="start"/> to
    /// <paramref name="end"/>, faded over <paramref name="fadeStart"/> units inside the start and <paramref name="fadeEnd"/>
    /// units inside the end: 0 at a faded edge and beyond it, 1 in the middle, the two ramps multiplied where they meet.
    /// A fade of zero or less leaves its edge sharp, and a span without length (or a position that is not a number)
    /// is left as it is, at 1.
    /// </summary>
    public static float Alpha(float position, float start, float end, float fadeStart, float fadeEnd)
    {
        if (!(end > start) || float.IsNaN(position))
        {
            return 1f;
        }

        return Ramp(position - start, fadeStart) * Ramp(end - position, fadeEnd);
    }

    private static float Ramp(float distance, float fade)
    {
        if (!(fade > 0f))
        {
            return 1f;
        }

        return Easing.SmoothStep(distance / fade);
    }
}
